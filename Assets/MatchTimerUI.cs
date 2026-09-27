using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MatchTimerUI : MonoBehaviour
{
    public TMP_Text timerText; // Keep the existing scene reference and font.
    GameObject hud;
    TMP_Text clock, heading, hint;
    Image accent, progress;
    readonly Color normal = new Color(.45f, .84f, 1f);
    readonly Color flagActive = new Color(1f, .78f, .25f);
    readonly Color urgent = new Color(1f, .34f, .32f);

    void Start()
    {
        if (timerText != null) timerText.enabled = false;
        // The free-camera spectator view owns its separate HUD.
        if (UdpNetworkClient.Instance != null && UdpNetworkClient.Instance.IsSpectating)
        { enabled = false; return; }
        hud = new GameObject("Match Timer HUD", typeof(Canvas), typeof(CanvasScaler));
        var canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var card = MakeRect("Timer card", hud.transform, new Vector2(356, 158), new Vector2(0, -96));
        card.anchorMin = card.anchorMax = new Vector2(.5f, 1);
        var background = card.gameObject.AddComponent<Image>();
        background.color = new Color(.025f, .04f, .065f, .94f);
        background.raycastTarget = false;
        var shadow = card.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, .35f);
        shadow.effectDistance = new Vector2(0, -4);
        accent = MakeImage("Accent", card, new Vector2(356, 3), Vector2.zero, normal);
        heading = MakeText("Round", card, new Vector2(320, 24), -10, 17);
        heading.characterSpacing = 2;
        heading.color = new Color(.7f, .77f, .84f);
        clock = MakeText("Time", card, new Vector2(320, 78), -35, 70);
        clock.fontStyle = FontStyles.Bold;
        hint = MakeText("Objective", card, new Vector2(332, 25), -116, 19);
        MakeImage("Time track", card, new Vector2(308, 4), new Vector2(0, -144), new Color(.15f, .2f, .26f));
        progress = MakeImage("Time remaining", card, new Vector2(308, 4), new Vector2(-154, -144), normal);
        progress.rectTransform.pivot = new Vector2(0, 1);
        Update();
    }

    void Update()
    {
        if (clock == null) return;
        var network = UdpNetworkClient.Instance;
        if (network == null) { clock.text = "--:--"; heading.text = "WAITING FOR CONNECTION"; hint.text = ""; return; }
        bool practice = network.IsOfflineTest;
        bool waiting = !practice && !network.BattleStarted && !network.MatchFinished;
        float remaining = Mathf.Max(0, network.RemainingTime);
        bool flag = !practice && network.BattleStarted && (network.FlagsActive || remaining <= 60);
        bool lastSeconds = !practice && network.BattleStarted && remaining <= 10;
        Color color = lastSeconds ? urgent : flag ? flagActive : normal;
        int total = Mathf.CeilToInt(remaining);
        clock.text = practice ? "FREE PLAY" : waiting ? "--:--" : $"<mspace=0.62em>{total / 60:00}:{total % 60:00}</mspace>";
        clock.fontSizeMax = practice ? 42 : 70;
        clock.color = color;
        heading.text = practice ? "PRACTICE" : $"ROUND {Mathf.Max(1, network.CurrentRound)}  /  TIME LEFT";
        hint.text = practice ? "NO TIME LIMIT" : waiting ? "WAITING FOR BATTLE START"
            : network.MatchFinished ? "MATCH FINISHED" : lastSeconds ? "FINAL 10 SECONDS - HOLD FLAG 3s"
            : flag ? "CENTRAL FLAG ACTIVE - HOLD 3s" : $"CENTRAL FLAG IN {Mathf.CeilToInt(Mathf.Max(0, remaining - 60))}s";
        hint.color = color;
        accent.color = color;
        progress.color = color;
        progress.rectTransform.sizeDelta = new Vector2(308 * (practice || waiting ? 1 : Mathf.Clamp01(remaining / 180f)), 4);
    }

    RectTransform MakeRect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
        rect.pivot = new Vector2(.5f, 1);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    Image MakeImage(string name, Transform parent, Vector2 size, Vector2 position, Color color)
    {
        var image = MakeRect(name, parent, size, position).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    TMP_Text MakeText(string name, Transform parent, Vector2 size, float y, float fontSize)
    {
        var text = MakeRect(name, parent, size, new Vector2(0, y)).gameObject.AddComponent<TextMeshProUGUI>();
        if (timerText != null && timerText.font != null) text.font = timerText.font;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.enableAutoSizing = true;
        text.fontSizeMin = fontSize * .75f;
        text.fontSizeMax = fontSize;
        text.raycastTarget = false;
        return text;
    }

    void OnEnable() { if (hud != null) hud.SetActive(true); }
    void OnDisable() { if (hud != null) hud.SetActive(false); }
    void OnDestroy() { if (hud != null) Destroy(hud); }
}


