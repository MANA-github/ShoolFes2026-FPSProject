using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PlayerHealthBar : MonoBehaviour
{
    const int MaxHealth = 100;
    GameObject hud;
    RectTransform remainingFill;
    TMP_Text value;
    Health localHealth;
    int displayedHealth = -1;

    void Start()
    {
        localHealth = GetComponent<Health>();
        hud = new GameObject("Player HP HUD", typeof(Canvas), typeof(CanvasScaler));
        var canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        var panel = Rect("Health card", hud.transform);
        panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.zero;
        panel.anchoredPosition = new Vector2(32, 32);
        panel.sizeDelta = new Vector2(320, 92);
        AddImage(panel, new Color(.025f, .04f, .065f, .94f));

        var labelRect = Rect("HP value", panel);
        labelRect.anchorMin = new Vector2(0, 1);
        labelRect.anchorMax = Vector2.one;
        labelRect.pivot = new Vector2(.5f, 1);
        labelRect.offsetMin = new Vector2(16, -44);
        labelRect.offsetMax = new Vector2(-16, -10);
        value = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
        value.fontSize = 26;
        value.fontStyle = FontStyles.Bold;
        value.color = Color.white;
        value.alignment = TextAlignmentOptions.MidlineLeft;
        value.raycastTarget = false;

        var track = Rect("Missing HP - red", panel);
        track.anchorMin = track.anchorMax = track.pivot = Vector2.zero;
        track.anchoredPosition = new Vector2(16, 16);
        track.sizeDelta = new Vector2(288, 26);
        AddImage(track, new Color(.88f, .17f, .2f));

        remainingFill = Rect("Remaining HP - green", track);
        remainingFill.anchorMin = Vector2.zero;
        remainingFill.anchorMax = Vector2.one;
        remainingFill.offsetMin = remainingFill.offsetMax = Vector2.zero;
        AddImage(remainingFill, new Color(.18f, .8f, .35f));
        Update();
    }

    void Update()
    {
        if (remainingFill == null) return;
        var network = UdpNetworkClient.Instance;
        int hp = network != null && !network.IsOfflineTest ? network.LocalHp
            : localHealth != null ? localHealth.health : MaxHealth;
        hp = Mathf.Clamp(hp, 0, MaxHealth);
        if (hp == displayedHealth) return;
        displayedHealth = hp;
        remainingFill.anchorMax = new Vector2(hp / (float)MaxHealth, 1);
        value.text = $"HP  {hp} <size=65%><color=#AAB7C4>/ {MaxHealth}</color></size>";
    }

    static RectTransform Rect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    static void AddImage(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    void OnEnable() { if (hud != null) hud.SetActive(true); }
    void OnDisable() { if (hud != null) hud.SetActive(false); }
    void OnDestroy() { if (hud != null) Destroy(hud); }
}
