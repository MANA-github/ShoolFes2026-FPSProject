using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ResultManager : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text resultText;

    public TMP_Text roundText;

    public TMP_Text scoreText;

    public TMP_Text statusText;


    [Header("Timing")]
    public float resultDisplayTime = 3f;

    public float finalResultDisplayTime = 5f;


    private float elapsedTime = 0f;

    private bool readySent = false;

    private bool finalResultStarted = false;


    void Start()
    {
        RefreshResult();
    }


    void Update()
    {
        if (UdpNetworkClient.Instance == null)
        {
            return;
        }


        UdpNetworkClient network =
            UdpNetworkClient.Instance;


        /*
         * MATCH_ENDはROUND_ENDの直後に
         * 届く可能性がある。
         *
         * Resultシーン表示後に届いても
         * Updateで検知できるようにする。
         */
        if (network.MatchFinished)
        {
            if (!finalResultStarted)
            {
                finalResultStarted = true;

                ShowFinalResult();

                StartCoroutine(
                    ReturnLobby()
                );
            }

            return;
        }


        // --------------------------------------
        // 通常ラウンド結果
        // --------------------------------------

        elapsedTime +=
            Time.deltaTime;


        if (!readySent &&
            elapsedTime >= resultDisplayTime)
        {
            readySent = true;


            statusText.text =
                "Waiting for opponent...";


            network.SendRoundReady();
        }
    }


    // ==========================================
    // Round結果表示
    // ==========================================

    void RefreshResult()
    {
        UdpNetworkClient network =
            UdpNetworkClient.Instance;


        if (network == null)
        {
            Debug.LogError(
                "UdpNetworkClientがありません"
            );

            return;
        }


        roundText.text =
            $"ROUND {network.CurrentRound}";


        scoreText.text =
            $"{network.Player1Wins} - " +
            $"{network.Player2Wins}";


        // DRAW
        if (network.RoundWinnerId == 0)
        {
            resultText.text =
                "DRAW";

            statusText.text =
                "ROUND DRAW";

            return;
        }


        // 自分が勝者
        if (network.RoundWinnerId ==
            network.PlayerId)
        {
            resultText.text =
                "WIN";
        }
        else
        {
            resultText.text =
                "LOSE";
        }


        statusText.text =
            "NEXT ROUND...";
    }


    // ==========================================
    // 最終Result
    // ==========================================

    void ShowFinalResult()
    {
        UdpNetworkClient network =
            UdpNetworkClient.Instance;


        if (network == null)
        {
            return;
        }


        roundText.text =
            "MATCH RESULT";


        scoreText.text =
            $"{network.Player1Wins} - " +
            $"{network.Player2Wins}";


        if (network.MatchWinnerId ==
            network.PlayerId)
        {
            resultText.text =
                "VICTORY";
        }
        else
        {
            resultText.text =
                "DEFEAT";
        }


        statusText.text =
            "MATCH COMPLETE";
    }


    // ==========================================
    // Lobbyへ
    // ==========================================

    IEnumerator ReturnLobby()
    {
        yield return new WaitForSeconds(
            finalResultDisplayTime
        );


        SceneManager.LoadScene(
            "Lobby"
        );
    }
}