using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Sockets;
using System.Net;
using Stopwatch = System.Diagnostics.Stopwatch;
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
    private struct ReceivedPacket
    {
        public string Message;
        public long ReceivedAt;
    }
    private readonly ConcurrentQueue<ReceivedPacket> receivedMessages = new ConcurrentQueue<ReceivedPacket>();
    private IPEndPoint serverEndpoint;
    private volatile string receiveError;
    public bool verboseNetworkLogs;
    public float PingMilliseconds { get; private set; } = -1;
    public float ReceiveQueueMilliseconds { get; private set; }
    public int PendingPackets => receivedMessages.Count;
    private long pendingPing;
    private long lastReceivedAt;
    private float nextPing;
    private float queuePeak;
    private float nextQueueSample;
    private float lastPongTime;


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
    public int RoundToken { get; private set; }
    public readonly Dictionary<int, NetworkPlayerState> PlayerStates = new Dictionary<int, NetworkPlayerState>();
    private int positionSequence;
    private int actionSequence;
    public int LocalHp => PlayerStates.TryGetValue(PlayerId, out var state) ? state.Hp : 100;
    public string SelectedPrimary { get; private set; } = "M4";
    public bool IsMatching => isMatching;
    public bool FlagsActive { get; private set; }
    public bool IsOfflineTest { get; private set; }
    public int LocalSlot => PlayerStates.TryGetValue(PlayerId, out var local) ? local.Slot : 1;
    public string LocalWeapon => PlayerStates.TryGetValue(PlayerId, out var local) ? local.Weapon : SelectedPrimary;
    private readonly HashSet<string> receivedWeaponConfigs = new HashSet<string>();
    private float nextConfigRequest;
    public int LocalAmmo => PlayerStates.TryGetValue(PlayerId, out var state) ? state.Ammo : WeaponDefinitions.Get(SelectedPrimary).Capacity;
    private bool isMatching;
    private bool inLobby;
    private bool roundPlaying;
    public bool BattleStarted { get; private set; }
    public float BattleCountdown { get; private set; } = -1f;

    // Awake
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // The Lobby scene's serialized button targets this temporary instance.
            // Transfer the new UI to the persistent connection before destroying it.
            Instance.BindLobbyUI(matchingButton, statusText, matchingOverlay);
            Destroy(gameObject);
            return;
        }
        SelectedPrimary = PlayerPrefs.GetString("PrimaryWeapon", "M4") == "SMG" ? "SMG" : "M4";
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // Start
    void Start()
    {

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
        // All Unity objects remain main-thread-only. Socket reception is independent of FPS.
        int count = receivedMessages.Count;
        for (int i = 0; i < count && receivedMessages.TryDequeue(out var packet); i++)
        {
            lastReceivedAt = packet.ReceivedAt;
            queuePeak = Mathf.Max(queuePeak, (float)((Stopwatch.GetTimestamp() - packet.ReceivedAt) * 1000.0 / Stopwatch.Frequency));
            HandleServerMessage(packet.Message);
        }
        if (receiveError != null)
        {
            Debug.LogError($"UDP受信エラー: {receiveError}");
            receiveError = null;
        }
        if (Time.unscaledTime >= nextQueueSample)
        {
            ReceiveQueueMilliseconds = queuePeak;
            queuePeak = 0;
            nextQueueSample = Time.unscaledTime + 1;
        }
        if (!IsOfflineTest && (isMatching || roundPlaying) && Time.unscaledTime >= nextPing)
        {
            pendingPing = Stopwatch.GetTimestamp();
            SendMessageToServer($"PING,{pendingPing}");
            nextPing = Time.unscaledTime + 1;
        }
        if (Time.unscaledTime - lastPongTime > 3) PingMilliseconds = -1;
        if ((isMatching || roundPlaying) && receivedWeaponConfigs.Count < 4 && Time.unscaledTime >= nextConfigRequest)
        {
            SendMessageToServer("WEAPON_CONFIG_REQUEST");
            nextConfigRequest = Time.unscaledTime + 0.5f;
        }
        if (!BattleStarted && BattleCountdown > 0f)
            BattleCountdown = Mathf.Max(0f, BattleCountdown - Time.unscaledDeltaTime);
        // UI表示用ローカルタイマー
        if (roundPlaying && BattleStarted && !MatchFinished && remainingTime > 0f)
        {
            remainingTime = Mathf.Max(0f, remainingTime - Time.deltaTime);
        }
    }

    public void SelectPrimary(string code)
    {
        if (isMatching || roundPlaying || (code != "M4" && code != "SMG")) return;
        SelectedPrimary = code;
        PlayerPrefs.SetString("PrimaryWeapon", code);
        PlayerPrefs.Save();
    }

    public void StartOfflineTest()
    {
        if (isMatching || roundPlaying) return;
        PrepareForLobby();
        ResetMatchData();
        IsOfflineTest = true;
        LoadSceneIfNeeded("testStage");
    }

    public void PrepareForLobby()
    {
        ProjectileVisual.ClearAll();
        FlagView.ClearAll();
        FlagsActive = false;
        IsOfflineTest = false;
        inLobby = true;
        isMatching = false;
        roundPlaying = false;
        BattleStarted = false;
        StopAllCoroutines();
        while (receivedMessages.TryDequeue(out _)) { }
    }

    void BindLobbyUI(Button button, TMP_Text text, GameObject overlay)
    {
        if (button == null) return;
        if (matchingButton != null) matchingButton.onClick.RemoveListener(StartMatching);
        matchingButton = button;
        statusText = text;
        matchingOverlay = overlay;
        matchingButton.onClick.AddListener(StartMatching);
        matchingButton.interactable = true;
        if (matchingOverlay != null) matchingOverlay.SetActive(false);
        if (statusText != null) statusText.text = "Ready to match";
    }

    // Matching開始
    public void StartMatching()
    {
        if (isMatching)
        {
            return;
        }
        while (receivedMessages.TryDequeue(out _)) { }
        IsOfflineTest = false;
        // Resolve once per match, not on every position/shot send.
        try
        {
            var address = IPAddress.TryParse(serverIp, out var ip) ? ip : Dns.GetHostAddresses(serverIp)[0];
            serverEndpoint = new IPEndPoint(address, serverPort);
        }
        catch (Exception e) { Debug.LogError($"サーバーアドレスが不正です: {e.Message}"); return; }
        PingMilliseconds = -1;
        pendingPing = 0;
        nextPing = 0;
        if (client == null) { client = new UdpClient(); _ = ReceiveLoop(client); }
        receivedWeaponConfigs.Clear();
        ResetMatchData();
        inLobby = false;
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
            SendMessageToServer($"CONNECT,{SelectedPrimary}");
            yield return new WaitForSeconds(1.0f);
        }
    }

    // UDP受信
    async Task ReceiveLoop(UdpClient socket)
    {
        while (true)
        {
            try
            {
                // Never capture UnitySynchronizationContext: that can limit Mono to one packet per frame.
                UdpReceiveResult result = await socket.ReceiveAsync().ConfigureAwait(false);
                long receivedAt = Stopwatch.GetTimestamp();
                string message = Encoding.UTF8.GetString(result.Buffer).Trim();
                receivedMessages.Enqueue(new ReceivedPacket { Message = message, ReceivedAt = receivedAt });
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
                receiveError = e.Message;
                break;
            }
        }
    }

    // サーバーメッセージ処理
    void HandleServerMessage(string message)
    {
        if (inLobby || IsOfflineTest) return;
        if (verboseNetworkLogs && !message.StartsWith("PLAYER_STATE,") && !message.StartsWith("PROJECTILE,")) Debug.Log($"Server -> {message}");
        string[] parts = message.Split(',');
        switch (parts[0])
        {
            case "PONG":
                if (parts.Length == 2 && long.TryParse(parts[1], out long pong) && pong == pendingPing && pong > 0)
                {
                    // Timestamp at socket reception excludes main-thread queue delay (shown separately).
                    PingMilliseconds = (float)((lastReceivedAt - pong) * 1000.0 / Stopwatch.Frequency);
                    lastPongTime = Time.unscaledTime;
                    pendingPing = 0;
                }
                break;
            case "FLAG_STATE":
                if (roundPlaying && parts.Length == 6
                    && int.TryParse(parts[1], out int flagRound) && flagRound == RoundToken
                    && int.TryParse(parts[2], out int team) && (team == 1 || team == 2)
                    && TryParseFloat(parts[3], out float fx) && TryParseFloat(parts[4], out float fy)
                    && TryParseFloat(parts[5], out float fz))
                {
                    FlagsActive = true;
                    FlagView.Receive(team, new Vector3(fx, fy, fz));
                }
                break;
            case "WEAPON_CONFIG":
                if (WeaponDefinitions.Receive(parts)) receivedWeaponConfigs.Add(parts[1]);
                break;
            case "MELEE_SWING":
                if (parts.Length == 3 && int.TryParse(parts[1], out int meleeRound) && meleeRound == RoundToken
                    && int.TryParse(parts[2], out int attacker) && attacker == PlayerId)
                    FindObjectOfType<WeaponController>()?.ShowKnifeSwing();
                break;
            case "INVALID_LOADOUT":
                HandleMatchingError("武器選択が不正です", "Invalid loadout");
                break;
            case "PROJECTILE":
                if (roundPlaying) ProjectileVisual.ReceiveFlight(parts, RoundToken);
                break;
            case "PROJECTILE_IMPACT":
                if (roundPlaying) ProjectileVisual.ReceiveImpact(parts, RoundToken);
                break;
            case "PLAYER_STATE":
                HandlePlayerState(parts);
                break;
            case "BATTLE_COUNTDOWN":
                if (parts.Length >= 3 && int.TryParse(parts[1], out int preparingRound)
                    && preparingRound == RoundToken && roundPlaying && !BattleStarted
                    && TryParseFloat(parts[2], out float seconds))
                    BattleCountdown = seconds;
                break;
            case "BATTLE_START":
                if (parts.Length >= 2 && int.TryParse(parts[1], out int playingRound)
                    && playingRound == RoundToken && roundPlaying && !MatchFinished)
                    BattleStarted = true;
                break;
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
        // Keep retrying CONNECT if PLAYER_ID was lost before MATCH_START arrived.
        if (playerId < 1) return;
        if (!TryReadRoundStart(parts, out int round, out float time))
        {
            return;
        }

        if (parts.Length < 4 || !int.TryParse(parts[3], out int token)
            || token <= RoundToken || MatchFinished) return;
        RoundToken = token;
        PlayerStates.Clear();
        ProjectileVisual.ClearAll();
        FlagView.ClearAll();
        FlagsActive = false;
        positionSequence = actionSequence = 0;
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

        if (parts.Length < 4 || !int.TryParse(parts[3], out int token)
            || token <= RoundToken || MatchFinished) return;
        RoundToken = token;
        PlayerStates.Clear();
        ProjectileVisual.ClearAll();
        FlagView.ClearAll();
        FlagsActive = false;
        positionSequence = actionSequence = 0;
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
        BattleStarted = false;
        BattleCountdown = -1f;
    }

    // TIME
    void HandleTime(string[] parts)
    {
        if (parts.Length < 3 || !int.TryParse(parts[2], out int token) || token != RoundToken || !roundPlaying) return;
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
        if (parts.Length < 6 || !int.TryParse(parts[5], out int endToken) || endToken != RoundToken)
        {
            Debug.LogError("ROUND_ENDの形式が不正です");
            return;
        }
        int.TryParse(parts[1], out int round);
        int.TryParse(parts[2], out int winnerId);
        int.TryParse(parts[3], out int p1Wins);
        int.TryParse(parts[4], out int p2Wins);
        if (MatchFinished || round < CurrentRound) return;
        CurrentRound = round;
        RoundWinnerId = winnerId;
        Player1Wins = p1Wins;
        Player2Wins = p2Wins;
        if (p1Wins >= 2 || p2Wins >= 2)
        {
            MatchFinished = true;
            MatchWinnerId = p1Wins >= 2 ? 1 : 2;
        }
        remainingTime = 0f;
        roundPlaying = false;
        BattleStarted = false;
        Debug.Log($"ROUND {CurrentRound} END Winner = Player{RoundWinnerId} Score = {Player1Wins}-{Player2Wins}");
        ProjectileVisual.ClearAll();
        FlagView.ClearAll();
        FlagsActive = false;
        LoadSceneIfNeeded("result");
    }

    // MATCH_END,winner,p1Wins,p2Wins
    void HandleMatchEnd(string[] parts)
    {
        if (parts.Length < 5 || !int.TryParse(parts[4], out int endToken) || endToken != RoundToken)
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
        BattleStarted = false;
        remainingTime = 0f;
        Debug.Log($"MATCH END Winner = Player{MatchWinnerId}");
        // ROUND_ENDが届かなかった場合の保険
        ProjectileVisual.ClearAll();
        FlagView.ClearAll();
        FlagsActive = false;
        LoadSceneIfNeeded("result");
    }

    void HandlePlayerState(string[] p)
    {
        if (!roundPlaying || p.Length != 17
            || !int.TryParse(p[1], out int token) || token != RoundToken
            || !long.TryParse(p[2], out long revision)
            || !int.TryParse(p[3], out int id) || id < 1 || id > 2
            || !TryParseFloat(p[4], out float x) || !TryParseFloat(p[5], out float y)
            || !TryParseFloat(p[6], out float z) || !TryParseFloat(p[7], out float yaw)
            || !int.TryParse(p[8], out int hp) || !int.TryParse(p[9], out int ammo)
            || !int.TryParse(p[10], out int alive) || !int.TryParse(p[11], out int reloading)
            || !int.TryParse(p[12], out int slot) || slot < 1 || slot > 3
            || !int.TryParse(p[14], out int capacity) || !int.TryParse(p[15], out int reserve)) return;
        if (PlayerStates.TryGetValue(id, out var previous) && previous.Revision >= revision) return;
        PlayerStates[id] = new NetworkPlayerState {
            Revision = revision, Position = new Vector3(x, y, z), Yaw = yaw,
            Hp = hp, Ammo = ammo, Alive = alive != 0, Reloading = reloading != 0,
            Slot = slot, Weapon = p[13], Capacity = capacity, Reserve = reserve
        };
    }

    public void SendPosition(Transform player, Camera view)
    {
        if (!roundPlaying || PlayerId < 1 || player == null || view == null) return;
        Vector3 p = player.position;
        float eye = view.transform.position.y - p.y;
        SendMessageToServer(FormattableString.Invariant($"POS,{RoundToken},{++positionSequence},{p.x:R},{p.y:R},{p.z:R},{player.eulerAngles.y:R},{eye:R}"));
    }

    public void SendShot(Vector3 direction, float worldDistance)
    {
        if (!BattleStarted || LocalHp <= 0) return;
        string command = LocalSlot == 3 ? "MELEE" : "SHOOT";
        SendMessageToServer(FormattableString.Invariant($"{command},{RoundToken},{++actionSequence},{direction.x:R},{direction.y:R},{direction.z:R},{worldDistance:R},{LocalSlot}"));
    }

    public void SendWeaponSwitch(int slot)
    {
        if (BattleStarted && slot >= 1 && slot <= 3)
            SendMessageToServer($"SWITCH,{RoundToken},{++actionSequence},{slot}");
    }

    public void SendReload()
    {
        if (BattleStarted && LocalHp > 0) SendMessageToServer($"RELOAD,{RoundToken},{++actionSequence},{LocalSlot}");
    }

    // Result → Server
    public void SendRoundReady()
    {
        if (MatchFinished || roundPlaying) return;
        Debug.Log("ROUND_READY送信");
        SendMessageToServer($"ROUND_READY,{RoundToken}");
    }

    // Debug
    public void DebugWin()
    {
        if (BattleStarted && BattleIntro.ControlsEnabled) SendMessageToServer("DEBUG_WIN");
    }

    // UDP送信
    public void SendMessageToServer(string message)
    {
        if (IsOfflineTest) return;
        if (client == null)
        {
            Debug.LogError("UDP Clientがありません");
            return;
        }
        try
        {
            byte[] data = Encoding.UTF8.GetBytes(message);
            client.Send(data, data.Length, serverEndpoint);
            if (verboseNetworkLogs && !message.StartsWith("POS,")) Debug.Log($"UDP送信: {message}");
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
        RoundToken = 0;
        PlayerStates.Clear();
        ProjectileVisual.ClearAll();
        FlagView.ClearAll();
        FlagsActive = false;
        CurrentRound = 0;
        RoundWinnerId = -1;
        Player1Wins = 0;
        Player2Wins = 0;
        MatchFinished = false;
        MatchWinnerId = -1;
        remainingTime = 0f;
        roundPlaying = false;
        BattleStarted = false;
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
