using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UdpNetworkClient : MonoBehaviour
{
    public static UdpNetworkClient Instance { get; private set; }
    private UdpClient client;
    private readonly ConcurrentQueue<string> receivedMessages = new ConcurrentQueue<string>();

    // Server
    [Header("Server")]
    public string serverIp = "192.168.0.10";
    public int serverPort = 7777;

    // Player
    [Header("Player")]
    [SerializeField]
    private int playerId = -1;
    public int PlayerId => playerId;

    // Lobby UI
    [Header("Lobby UI")]
    public Button matchingButton;
    public TMP_Text statusText;
    public GameObject matchingOverlay;

    // Match情報
    public int CurrentRound { get; private set; }
    public int RoundWinnerId { get; private set; } = -1;
    public int Player1Wins { get; private set; }
    public int Player2Wins { get; private set; }
    public bool MatchFinished { get; private set; }
    public int MatchWinnerId { get; private set; } = -1;
    [SerializeField]
    private float remainingTime;
    public float RemainingTime => remainingTime;

    // 内部状態
    private bool isMatching;
    private bool roundPlaying;

    // Awake
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // Start
    void Start()
    {
        client = new UdpClient();
        _ = ReceiveLoop();
        if (matchingOverlay != null)
        {
            matchingOverlay.SetActive(false);
        }
    }

    // Update
    void Update()
    {
        // UDP受信メッセージを
        // Unityメインスレッドで処理
        while (receivedMessages.TryDequeue(out string message))
        {
            HandleServerMessage(message);
        }
        // UI表示用ローカルタイマー
        if (roundPlaying && !MatchFinished && remainingTime > 0f)
        {
            remainingTime = Mathf.Max(0f, remainingTime - Time.deltaTime);
        }
    }

    // Matching開始
    public void StartMatching()
    {
        if (isMatching)
        {
            return;
        }
        ResetMatchData();
        isMatching = true;
        if (matchingOverlay != null)
        {
            matchingOverlay.SetActive(true);
        }
        if (matchingButton != null)
        {
            matchingButton.interactable = false;
        }
        if (statusText != null)
        {
            statusText.text = "Waiting for player...";
        }
        Debug.Log("マッチング開始");
        StartCoroutine(ConnectRetryLoop());
    }

    IEnumerator ConnectRetryLoop()
    {
        while (isMatching)
        {
            SendMessageToServer("CONNECT");
            yield return new WaitForSeconds(1.0f);
        }
    }

    // UDP受信
    async Task ReceiveLoop()
    {
        while (client != null)
        {
            try
            {
                UdpReceiveResult result = await client.ReceiveAsync();
                string message = Encoding.UTF8.GetString(result.Buffer).Trim();
                receivedMessages.Enqueue(message);
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException)
            {
                break;
            }
            catch (Exception e)
            {
                Debug.LogError($"UDP受信エラー: {e.Message}");
                break;
            }
        }
    }

    // サーバーメッセージ処理
    void HandleServerMessage(string message)
    {
        Debug.Log($"Server -> {message}");
        string[] parts = message.Split(',');
        switch (parts[0])
        {
            // PLAYER_ID
            case "PLAYER_ID":
                HandlePlayerId(parts);
                break;
            // 最初のラウンド
            // MATCH_START,1,180
            case "MATCH_START":
                HandleMatchStart(parts);
                break;
            // Round2以降
            // ROUND_START,2,180
            case "ROUND_START":
                HandleRoundStart(parts);
                break;
            // 時間
            case "TIME":
                HandleTime(parts);
                break;
            // ラウンド終了
            case "ROUND_END":
                HandleRoundEnd(parts);
                break;
            // READY確認
            case "ROUND_READY_ACK":
                Debug.Log("ROUND_READYをサーバーが受理");
                break;
            // BO3終了
            case "MATCH_END":
                HandleMatchEnd(parts);
                break;
            // Error系
            case "SERVER_FULL":
                HandleMatchingError("サーバーが満員です", "Server is full.");
                break;
            case "MATCH_ALREADY_STARTED":
                HandleMatchingError("すでに試合が開始されています", "Match already started.");
                break;
            default:
                Debug.LogWarning($"不明なメッセージ: {message}");
                break;
        }
    }

    // 接続エラー時のUI更新
    void HandleMatchingError(string error, string status)
    {
        Debug.LogError(error);
        isMatching = false;
        if (statusText != null)
        {
            statusText.text = status;
        }
        if (matchingButton != null)
        {
            matchingButton.interactable = true;
        }
    }

    void HandlePlayerId(string[] parts)
    {
        if (parts.Length < 2)
        {
            return;
        }
        if (int.TryParse(parts[1], out int id))
        {
            playerId = id;
            Debug.Log($"Player{playerId}として登録");
            if (statusText != null)
            {
                statusText.text = $"Player {playerId}\nWaiting for opponent...";
            }
        }
    }

    // MATCH_START
    void HandleMatchStart(string[] parts)
    {
        if (!TryReadRoundStart(parts, out int round, out float time))
        {
            return;
        }

        SetRoundState(round, time);
        MatchFinished = false;
        MatchWinnerId = -1;
        isMatching = false;

        Debug.Log($"MATCH START Round{CurrentRound}");
        LoadSceneIfNeeded("testStage");
    }

    // ROUND_START
    void HandleRoundStart(string[] parts)
    {
        if (!TryReadRoundStart(parts, out int round, out float time))
        {
            return;
        }

        SetRoundState(round, time);
        Debug.Log($"ROUND {CurrentRound} START");
        LoadSceneIfNeeded("testStage");
    }

    static bool TryReadRoundStart(string[] parts, out int round, out float time)
    {
        round = 0;
        time = 0f;
        if (parts.Length < 3)
        {
            Debug.LogError($"{parts[0]}の形式が不正です");
            return false;
        }

        return int.TryParse(parts[1], out round) && TryParseFloat(parts[2], out time);
    }

    void SetRoundState(int round, float time)
    {
        CurrentRound = round;
        remainingTime = time;
        RoundWinnerId = -1;
        roundPlaying = true;
    }

    // TIME
    void HandleTime(string[] parts)
    {
        if (parts.Length < 2)
        {
            return;
        }
        if (TryParseFloat(parts[1], out float serverTime))
        {
            /*
             * サーバーとの差が大きい場合のみ補正。
             *
             * 0.2秒程度の差なら
             * Unity側の表示をそのまま使う。
             */
            if (Mathf.Abs(remainingTime - serverTime) > 0.2f)
            {
                remainingTime = serverTime;
            }
        }
    }

    // ROUND_END,round,winner,p1Wins,p2Wins
    void HandleRoundEnd(string[] parts)
    {
        if (parts.Length < 5)
        {
            Debug.LogError("ROUND_ENDの形式が不正です");
            return;
        }
        int.TryParse(parts[1], out int round);
        int.TryParse(parts[2], out int winnerId);
        int.TryParse(parts[3], out int p1Wins);
        int.TryParse(parts[4], out int p2Wins);
        CurrentRound = round;
        RoundWinnerId = winnerId;
        Player1Wins = p1Wins;
        Player2Wins = p2Wins;
        remainingTime = 0f;
        roundPlaying = false;
        Debug.Log($"ROUND {CurrentRound} END Winner = Player{RoundWinnerId} Score = {Player1Wins}-{Player2Wins}");
        LoadSceneIfNeeded("Result");
    }

    // MATCH_END,winner,p1Wins,p2Wins
    void HandleMatchEnd(string[] parts)
    {
        if (parts.Length < 4)
        {
            Debug.LogError("MATCH_ENDの形式が不正です");
            return;
        }
        int.TryParse(parts[1], out int winnerId);
        int.TryParse(parts[2], out int p1Wins);
        int.TryParse(parts[3], out int p2Wins);
        MatchFinished = true;
        MatchWinnerId = winnerId;
        Player1Wins = p1Wins;
        Player2Wins = p2Wins;
        roundPlaying = false;
        remainingTime = 0f;
        Debug.Log($"MATCH END Winner = Player{MatchWinnerId}");
        // ROUND_ENDが届かなかった場合の保険
        LoadSceneIfNeeded("Result");
    }

    // Result → Server
    public void SendRoundReady()
    {
        Debug.Log("ROUND_READY送信");
        SendMessageToServer("ROUND_READY");
    }

    // Debug
    public void DebugWin()
    {
        SendMessageToServer("DEBUG_WIN");
    }

    // UDP送信
    public void SendMessageToServer(string message)
    {
        if (client == null)
        {
            Debug.LogError("UDP Clientがありません");
            return;
        }
        try
        {
            byte[] data = Encoding.UTF8.GetBytes(message);
            client.Send(data, data.Length, serverIp, serverPort);
            Debug.Log($"UDP送信: {message}");
        }
        catch (Exception e)
        {
            Debug.LogError($"UDP送信エラー: {e.Message}");
        }
    }

    // Scene
    void LoadSceneIfNeeded(string sceneName)
    {
        if (SceneManager.GetActiveScene().name == sceneName)
        {
            return;
        }
        SceneManager.LoadScene(sceneName);
    }

    // float解析
    static bool TryParseFloat(string value, out float result)
    {
        return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result);
    }

    // 新規Match用初期化
    void ResetMatchData()
    {
        playerId = -1;
        CurrentRound = 0;
        RoundWinnerId = -1;
        Player1Wins = 0;
        Player2Wins = 0;
        MatchFinished = false;
        MatchWinnerId = -1;
        remainingTime = 0f;
        roundPlaying = false;
    }

    // 終了
    void OnApplicationQuit()
    {
        client?.Close();
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            client?.Close();
            client = null;
            Instance = null;
        }
    }
}
