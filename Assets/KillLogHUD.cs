using System.Text;
using TMPro;
using UnityEngine;

public sealed class KillLogHUD : MonoBehaviour
{
    TMP_Text label;
    void Start()
    {
        var canvas = MatchScreenUI.CreateCanvas(transform, "Kill log", 40);
        label = MatchScreenUI.Text(canvas.transform, "", 0, 24);
        var rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 1);
        rect.anchoredPosition = new Vector2(-32, -38);
        rect.sizeDelta = new Vector2(490, 190);
        label.alignment = TextAlignmentOptions.TopRight;
        label.fontStyle = FontStyles.Bold;
    }
    void Update()
    {
        var net = UdpNetworkClient.Instance;
        if (label == null || net == null) return;
        var text = new StringBuilder(); int shown = 0;
        for (int i = net.KillLog.Count - 1; i >= 0 && shown < 4; i--)
        {
            var entry = net.KillLog[i];
            if (entry.Token != net.RoundToken || Time.unscaledTime - entry.ReceivedAt > 8) continue;
            text.AppendLine(Colored(entry)); shown++;
        }
        label.text = text.ToString();
    }
    public static string User(int id) => $"<color=#{(UdpNetworkClient.TeamForPlayer(id) == 1 ? "55B8FF" : "FF7777")}>User{id}</color>";
    public static string Colored(KillLogEntry e) => e.Killer == 0 ? $"{User(e.Victim)}  (FALL)"
        : $"{User(e.Killer)}  ->  {User(e.Victim)}";
}
