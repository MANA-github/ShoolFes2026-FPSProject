using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class UdpNetworkClient : MonoBehaviour
{
    public static UdpNetworkClient Instance { get; private set; }

    private UdpClient client;

    private readonly ConcurrentQueue<string> receivedMessages
        = new ConcurrentQueue<string>();


    [Header("Server")]
    public string serverIp = "192.168.11.12";
    public int serverPort = 7777;


    [Header("Player")]
    [SerializeField]
    private int playerId = -1;

    public int PlayerId => playerId;


    [Header("Lobby UI")]
    public Button matchingButton;
    public Button exitButton;
    public TMP_Text statusText;
    public GameObject matchingOverlay;

    [Header("Match")]
    [SerializeField]
    private float remainingTime = 0f;

    public float RemainingTime => remainingTime;

    public bool MatchEnded { get; private set; } = false;


    private bool isMatching = false;
    private bool matchStartReceived = false;
    private bool gameStarted = false;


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


    void Start()
    {
        client = new UdpClient();

        _ = ReceiveLoop();

        if (matchingOverlay != null)
        {
            matchingOverlay.SetActive(false);
        }
    }


    void Update()
    {
        while (receivedMessages.TryDequeue(
            out string message))
        {
            HandleServerMessage(message);
        }


        if (!gameStarted &&
            playerId != -1 &&
            matchStartReceived)
        {
            StartGame();
        }

        if (gameStarted &&
            !MatchEnded &&
            remainingTime > 0f)
        {
            remainingTime -= Time.deltaTime;

            if (remainingTime < 0f)
            {
                remainingTime = 0f;
            }
        }
    }


    // MatchingButtonから呼び出す
    public void StartMatching()
    {
        if (isMatching)
        {
            return;
        }

        isMatching = true;


        if (matchingOverlay != null)
        {
            matchingOverlay.SetActive(true);
        }


        if (matchingButton != null)
        {
            matchingButton.interactable = false;
        }

        if (exitButton != null)
        {
            exitButton.interactable = false;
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
        while (isMatching && !gameStarted)
        {
            SendMessageToServer("CONNECT");

            yield return new WaitForSeconds(1.0f);
        }
    }


    async Task ReceiveLoop()
    {
        while (client != null)
        {
            try
            {
                UdpReceiveResult result =
                    await client.ReceiveAsync();

                string message =
                    Encoding.UTF8
                        .GetString(result.Buffer)
                        .Trim();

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
                Debug.LogError(
                    $"UDP受信エラー: {e.Message}"
                );

                break;
            }
        }
    }


    void HandleServerMessage(string message)
    {
        Debug.Log($"Server -> {message}");

        string[] parts = message.Split(',');


        switch (parts[0])
        {
            case "PLAYER_ID":

                if (parts.Length >= 2 &&
                    int.TryParse(parts[1], out int id))
                {
                    playerId = id;

                    Debug.Log(
                        $"Player{playerId}として登録されました"
                    );


                    if (statusText != null)
                    {
                        statusText.text =
                            $"Player {playerId}\nWaiting for opponent...";
                    }
                }

                break;


            case "MATCH_START":

                if (parts.Length >= 2 &&
                    float.TryParse(
                        parts[1],
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out float startTime))
                {
                    remainingTime = startTime;
                }

                matchStartReceived = true;

                Debug.Log(
                    $"MATCH_STARTを受信 残り:{remainingTime}"
                );

                break;


            case "SERVER_FULL":

                Debug.LogError(
                    "サーバーが満員です"
                );

                isMatching = false;

                if (statusText != null)
                {
                    statusText.text =
                        "Server is full.";
                }

                if (matchingButton != null)
                {
                    matchingButton.interactable = true;
                }

                break;


            case "MATCH_ALREADY_STARTED":

                Debug.LogError(
                    "すでに試合が開始されています"
                );

                isMatching = false;

                if (statusText != null)
                {
                    statusText.text =
                        "Match already started.";
                }

                if (matchingButton != null)
                {
                    matchingButton.interactable = true;
                }

                break;

            case "TIME":

                if (parts.Length >= 2 &&
                    float.TryParse(
                        parts[1],
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out float serverTime))
                {
                    remainingTime = serverTime;
                }

                break;

            case "MATCH_END":

                remainingTime = 0f;
                MatchEnded = true;

                Debug.Log("MATCH_ENDを受信");

                SceneManager.LoadScene("result");

                break;


            default:

                Debug.LogWarning(
                    $"不明なメッセージ: {message}"
                );

                break;
        }
    }


    void StartGame()
    {
        gameStarted = true;
        isMatching = false;

        Debug.Log(
            $"Player{playerId} GAME START!"
        );


        // Fieldへ移動
        SceneManager.LoadScene("testStage");
    }


    public void SendMessageToServer(string message)
    {
        if (client == null)
        {
            Debug.LogError(
                "UDP Clientが初期化されていません"
            );

            return;
        }


        try
        {
            byte[] data =
                Encoding.UTF8.GetBytes(message);

            client.Send(
                data,
                data.Length,
                serverIp,
                serverPort
            );

            Debug.Log(
                $"UDP送信: {message}"
            );
        }
        catch (Exception e)
        {
            Debug.LogError(
                $"UDP送信エラー: {e.Message}"
            );
        }
    }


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