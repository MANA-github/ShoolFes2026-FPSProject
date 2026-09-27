using TMPro;
using System.Text;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ResultManager : MonoBehaviour
{
    private TMP_Text resultText;
    private TMP_Text roundText;
    private TMP_Text scoreText;
    private TMP_Text statusText;
    private TMP_Text killHistoryText;
    private RectTransform historyViewport;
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
        PlaceLeft(MatchScreenUI.Text(canvas.transform, "FIRST TO 2 WINS", 350, 28));
        roundText = MatchScreenUI.Text(canvas.transform, "ROUND RESULT", 230, 40);
        resultText = MatchScreenUI.Text(canvas.transform, "", 90, 88);
        scoreText = MatchScreenUI.Text(canvas.transform, "", -80, 70);
        statusText = MatchScreenUI.Text(canvas.transform, "", -260, 30);
        foreach (var text in new[] { roundText, resultText, scoreText, statusText }) PlaceLeft(text);
        scoreText.fontSize = 46;
        var historyTitle = MatchScreenUI.Text(canvas.transform, "KILL HISTORY", 330, 36);
        historyTitle.rectTransform.anchoredPosition = new Vector2(470, 330);
        historyTitle.rectTransform.sizeDelta = new Vector2(780, 100);
        var viewport = new GameObject("History scroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        viewport.transform.SetParent(canvas.transform, false);
        var viewRect = viewport.GetComponent<RectTransform>();
        historyViewport = viewRect;
        viewRect.sizeDelta = new Vector2(780, 590);
        viewRect.anchoredPosition = new Vector2(470, -20);
        viewport.GetComponent<Image>().color = new Color(.08f, .1f, .14f, 1);
        killHistoryText = MatchScreenUI.Text(viewport.transform, "", 0, 28);
        killHistoryText.alignment = TextAlignmentOptions.TopLeft;
        var content = killHistoryText.rectTransform;
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, 1);
        content.anchoredPosition = new Vector2(0, -16);
        content.sizeDelta = new Vector2(730, 555);
        var scroll = viewport.GetComponent<ScrollRect>();
        scroll.viewport = viewRect; scroll.content = content; scroll.horizontal = false; scroll.vertical = true;
        scroll.scrollSensitivity = 35; scroll.movementType = ScrollRect.MovementType.Clamped;
        var help = MatchScreenUI.Text(canvas.transform, "SCROLL TO VIEW HISTORY", -355, 20);
        help.rectTransform.anchoredPosition = new Vector2(470, -355);
        help.rectTransform.sizeDelta = new Vector2(780, 60);
        RefreshResult();
    }

    static void PlaceLeft(TMP_Text text)
    {
        text.rectTransform.anchoredPosition = new Vector2(-470, text.rectTransform.anchoredPosition.y);
        text.rectTransform.sizeDelta = new Vector2(820, 140);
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
        if (FpsInput.ContinuePressed && !(Input.GetMouseButtonDown(0)
            && RectTransformUtility.RectangleContainsScreenPoint(historyViewport, Input.mousePosition)))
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
        var history = new StringBuilder();
        foreach (var entry in network.KillLog)
            if (final || entry.Token == network.RoundToken)
                history.AppendLine($"<color=#A0AABB>R{entry.Round}</color>   {KillLogHUD.Colored(entry)}");
        string rows = history.Length == 0 ? "NO ELIMINATIONS" : history.ToString();
        if (killHistoryText.text != rows)
        {
            killHistoryText.text = rows;
            killHistoryText.rectTransform.sizeDelta = new Vector2(730, Mathf.Max(555, killHistoryText.GetPreferredValues(rows, 730, 0).y + 30));
        }
        roundText.text = final ? "MATCH RESULT" : $"ROUND {network.CurrentRound} RESULT";
        scoreText.text = network.MatchPlayerCount == 4
            ? $"BLUE   {network.Player1Wins}  -  {network.Player2Wins}   RED"
            : $"PLAYER 1   {network.Player1Wins}  -  {network.Player2Wins}   PLAYER 2";
        int winner = final ? network.MatchWinnerId : network.RoundWinnerId;
        resultText.text = winner == 0 ? "DRAW" : winner == network.LocalTeam
            ? (final ? "VICTORY" : "WIN") : (final ? "DEFEAT" : "LOSE");
        resultText.color = winner == 0 ? Color.white : winner == network.LocalTeam
            ? new Color(0.3f, 0.85f, 0.75f) : new Color(1f, 0.45f, 0.4f);
        statusText.text = final ? "CLICK / CROSS TO RETURN TO LOBBY"
            : readyClicked ? "WAITING FOR PLAYERS..."
            : winner == 0 ? "DRAW - CLICK / CROSS TO REMATCH" : "CLICK / CROSS TO CONTINUE";
    }
}
