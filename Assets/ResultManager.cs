using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ResultManager : MonoBehaviour
{
    private TMP_Text resultText;
    private TMP_Text roundText;
    private TMP_Text scoreText;
    private TMP_Text statusText;
    private bool clickArmed;
    private bool readyClicked;
    private bool returningToLobby;
    private float nextReady;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Canvas canvas = MatchScreenUI.CreateCanvas(transform, "Match result", 100);
        MatchScreenUI.Panel(canvas.transform, new Color(0.045f, 0.06f, 0.09f, 1f));
        MatchScreenUI.Text(canvas.transform, "FIRST TO 2 WINS", 350, 28);
        roundText = MatchScreenUI.Text(canvas.transform, "ROUND RESULT", 230, 40);
        resultText = MatchScreenUI.Text(canvas.transform, "", 90, 88);
        scoreText = MatchScreenUI.Text(canvas.transform, "", -80, 70);
        statusText = MatchScreenUI.Text(canvas.transform, "", -260, 30);
        RefreshResult();
    }

    void Update()
    {
        if (returningToLobby) return;
        RefreshResult();
        UdpNetworkClient network = UdpNetworkClient.Instance;
        if (network == null) return;

        // Require a fresh press after releasing the last shot in the field.
        if (!clickArmed)
        {
            clickArmed = !FpsInput.ContinueHeld;
            return;
        }
        if (FpsInput.ContinuePressed)
        {
            if (network.MatchFinished)
            {
                returningToLobby = true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                network.PrepareForLobby();
                SceneManager.LoadScene("Lobby");
                return;
            }
            readyClicked = true;
        }

        // Retry UDP readiness only after this player has explicitly clicked.
        if (readyClicked && !network.MatchFinished && Time.unscaledTime >= nextReady)
        {
            network.SendRoundReady();
            nextReady = Time.unscaledTime + 1f;
        }
    }

    void RefreshResult()
    {
        UdpNetworkClient network = UdpNetworkClient.Instance;
        if (network == null)
        {
            statusText.text = "NO MATCH DATA";
            return;
        }
        bool final = network.MatchFinished;
        roundText.text = final ? "MATCH RESULT" : $"ROUND {network.CurrentRound} RESULT";
        scoreText.text = $"PLAYER 1   {network.Player1Wins}  -  {network.Player2Wins}   PLAYER 2";
        int winner = final ? network.MatchWinnerId : network.RoundWinnerId;
        resultText.text = winner == 0 ? "DRAW" : winner == network.PlayerId
            ? (final ? "VICTORY" : "WIN") : (final ? "DEFEAT" : "LOSE");
        resultText.color = winner == 0 ? Color.white : winner == network.PlayerId
            ? new Color(0.3f, 0.85f, 0.75f) : new Color(1f, 0.45f, 0.4f);
        statusText.text = final ? "CLICK / CROSS TO RETURN TO LOBBY"
            : readyClicked ? "WAITING FOR OPPONENT..."
            : winner == 0 ? "DRAW - CLICK / CROSS TO REMATCH" : "CLICK / CROSS TO CONTINUE";
    }
}
