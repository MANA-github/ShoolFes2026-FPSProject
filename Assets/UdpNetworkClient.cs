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

public partial class UdpNetworkClient : MonoBehaviour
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
    public int PreferredTeam { get; private set; } // 0 = AUTO, 1 = BLUE, 2 = RED
    public int SelectedPlayerCount { get; private set; } = 2;
    public int MatchPlayerCount { get; private set; } = 2;
    public static int TeamForPlayer(int id) => id > 0 ? (id - 1) % 2 + 1 : 0;
    public int LocalTeam => TeamForPlayer(PlayerId);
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
        SelectedPrimary = WeaponDefinitions.NormalizePrimary(PlayerPrefs.GetString("PrimaryWeapon", "M4"));
        SelectedPlayerCount = PlayerPrefs.GetInt("MatchPlayerCount", 2) == 4 ? 4 : 2;
        PreferredTeam = Mathf.Clamp(PlayerPrefs.GetInt("PreferredTeam", 0), 0, 2);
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
        UpdateSpectatorConnection();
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
        if ((isMatching || roundPlaying) && receivedWeaponConfigs.Count < WeaponDefinitions.ConfigCount && Time.unscaledTime >= nextConfigRequest)
        {
            SendMessageToServer("WEAPON_CONFIG_REQUEST");
            nextConfigRequest = Time.unscaledTime + 0.5f;
        }
        if (!BattleStarted && BattleCountdown > 0f)
            BattleCountdown = Mathf.Max(0f, BattleCountdown - Time.unscaledDeltaTime);
        UpdateKillHistory();
        // UI表示用ローカルタイマー
        if (roundPlaying && BattleStarted && !MatchFinished && remainingTime > 0f)
        {
            remainingTime = Mathf.Max(0f, remainingTime - Time.deltaTime);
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
                if (!ReferenceEquals(socket, client)) continue;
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

    // UDP送信
    public void SendMessageToServer(string message)
    {
        if (IsOfflineTest) return;
        if (IsSpectating && !(message.StartsWith("SPECTATE,") || message == "UNSPECTATE"
            || message.StartsWith("PING,") || message == "WEAPON_CONFIG_REQUEST" || message.StartsWith("KILL_LOG_REQUEST,"))) return;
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
        ResetKillHistory();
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
