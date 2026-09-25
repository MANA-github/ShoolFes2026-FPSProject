using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyWeaponSelector : MonoBehaviour
{
    private Button m4;
    private Button smg;
    private Button test;
    private TMP_Text details;

    void Start()
    {
        Canvas canvas = MatchScreenUI.CreateCanvas(transform, "Loadout selection", 10);
        Image panel = MatchScreenUI.Panel(canvas.transform, new Color(.04f, .06f, .09f, .95f));
        var rect = panel.rectTransform;
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(460, 360);
        rect.anchoredPosition = new Vector2(-30, -30);
        Label(panel.transform, "MAIN WEAPON  [1]", 88, 28);
        m4 = MakeButton(panel.transform, "M4", -105);
        smg = MakeButton(panel.transform, "SMG", 105);
        test = MakeButton(panel.transform, "TEST MODE", 0);
        test.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -145);
        test.GetComponent<RectTransform>().sizeDelta = new Vector2(300, 55);
        test.onClick.RemoveAllListeners();
        test.onClick.AddListener(() => UdpNetworkClient.Instance?.StartOfflineTest());
        details = Label(panel.transform, "", -70, 22);
        MatchScreenUI.Text(canvas.transform, "CONTROLLER: Left stick / D-pad = Select    CROSS = Confirm", -490, 22);
    }

    void Update()
    {
        var network = UdpNetworkClient.Instance;
        if (network == null || m4 == null) return;
        bool selectedM4 = network.SelectedPrimary == "M4";
        test.interactable = m4.interactable = smg.interactable = !network.IsMatching;
        m4.image.color = selectedM4 ? new Color(.15f, .55f, .7f) : new Color(.18f, .2f, .25f);
        smg.image.color = !selectedM4 ? new Color(.15f, .55f, .7f) : new Color(.18f, .2f, .25f);
        var weapon = WeaponDefinitions.Get(network.SelectedPrimary);
        details.text = $"{weapon.Code}: {weapon.Capacity} rounds x {weapon.Magazines} magazines"
            + "\n[2] PISTOL: 8 x 2   [3] KNIFE";
    }

    static TMP_Text Label(Transform parent, string text, float y, float size)
    {
        var label = MatchScreenUI.Text(parent, text, y, size);
        label.rectTransform.sizeDelta = new Vector2(440, 90);
        return label;
    }

    static Button MakeButton(Transform parent, string code, float x)
    {
        var go = new GameObject(code, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(180, 55);
        rect.anchoredPosition = new Vector2(x, 18);
        var button = go.GetComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.onClick.AddListener(() => UdpNetworkClient.Instance?.SelectPrimary(code));
        var label = Label(go.transform, code, 0, 26);
        label.rectTransform.sizeDelta = new Vector2(175, 50);
        return button;
    }
}
