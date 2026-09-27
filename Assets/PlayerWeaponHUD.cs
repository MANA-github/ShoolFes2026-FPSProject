using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PlayerWeaponHUD : MonoBehaviour
{
    GameObject hud;
    WeaponController weapon;
    WeaponSilhouette silhouette;
    TMP_Text title, ammo, detail;
    string displayedCode;
    int displayedAmmo = -1, displayedCapacity = -1, displayedReserve = -1;
    bool displayedReload;

    void Start()
    {
        weapon = GetComponentInChildren<WeaponController>();
        hud = new GameObject("Player Weapon HUD", typeof(Canvas), typeof(CanvasScaler));
        var canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var panel = Rect("Weapon frame", hud.transform, new Vector2(430, 148), new Vector2(-32, 32));
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1, 0);
        Image(panel, new Color(.42f, .46f, .5f));
        var inside = Rect("Grey background", panel, new Vector2(426, 144), new Vector2(2, 2));
        Image(inside, new Color(.12f, .14f, .17f, .97f));
        title = Text("Selected weapon", panel, new Vector2(390, 32), new Vector2(20, 105), 24, TextAlignmentOptions.MidlineLeft);
        var icon = Rect("Weapon silhouette", panel, new Vector2(194, 80), new Vector2(18, 23));
        silhouette = icon.gameObject.AddComponent<WeaponSilhouette>();
        silhouette.color = new Color(.88f, .91f, .94f);
        silhouette.raycastTarget = false;
        ammo = Text("Magazine ammo", panel, new Vector2(186, 68), new Vector2(224, 43), 54, TextAlignmentOptions.MidlineRight);
        detail = Text("Reload and reserve", panel, new Vector2(190, 24), new Vector2(220, 18), 17, TextAlignmentOptions.MidlineRight);
    }

    void LateUpdate()
    {
        if (ammo == null) return;
        var network = UdpNetworkClient.Instance;
        bool online = network != null && !network.IsOfflineTest;
        string code = online ? network.LocalWeapon : weapon != null ? weapon.TestWeapon : "M4";
        if (string.IsNullOrEmpty(code)) return;
        var definition = WeaponDefinitions.Get(code);
        int current = online ? network.LocalAmmo : weapon != null ? weapon.TestAmmo : definition.Capacity;
        int capacity = definition.Capacity;
        int reserve = weapon != null ? weapon.TestReserve : 0;
        bool reloading = !online && weapon != null && weapon.TestReloading;
        if (online)
        {
            reserve = 0;
            if (network.PlayerStates.TryGetValue(network.PlayerId, out var state))
            {
                capacity = state.Capacity;
                reserve = state.Reserve;
                reloading = state.Reloading;
            }
        }
        current = Mathf.Clamp(current, 0, Mathf.Max(0, capacity));
        if (displayedCode == code && displayedAmmo == current && displayedCapacity == capacity
            && displayedReserve == reserve && displayedReload == reloading) return;
        displayedCode = code;
        displayedAmmo = current;
        displayedCapacity = capacity;
        displayedReserve = reserve;
        displayedReload = reloading;
        title.text = WeaponDefinitions.DisplayName(code);
        silhouette.SetWeapon(code);
        bool knife = code == "KNIFE";
        ammo.text = knife ? "--" : $"{current}<size=60%><color=#B8C0CB> / {capacity}</color></size>";
        ammo.color = !knife && current == 0 ? new Color(1f, .35f, .32f) : Color.white;
        detail.text = knife ? "MELEE" : reloading ? "RELOADING..." : $"RESERVE  {Mathf.Max(0, reserve)}";
        detail.color = reloading ? new Color(1f, .8f, .25f) : new Color(.72f, .77f, .83f);
    }

    static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    static void Image(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    static TMP_Text Text(string name, Transform parent, Vector2 size, Vector2 position, float fontSize, TextAlignmentOptions alignment)
    {
        var text = Rect(name, parent, size, position).gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = alignment;
        text.color = Color.white;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        return text;
    }

    void OnEnable() { if (hud != null) hud.SetActive(true); }
    void OnDisable() { if (hud != null) hud.SetActive(false); }
    void OnDestroy() { if (hud != null) Destroy(hud); }
}
