using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyWeaponSelector : MonoBehaviour
{
    private Button m4;
    private Button smg;
    private Button sniper;
    private Button test;
    private Button spectate;
    private Button twoPlayers;
    private Button fourPlayers;
    private TMP_Text details;
    private Button teamAuto, teamBlue, teamRed;

    void Start()
    {
        Canvas canvas = MatchScreenUI.CreateCanvas(transform, "Loadout selection", 10);
        Image panel = MatchScreenUI.Panel(canvas.transform, new Color(.04f, .06f, .09f, .95f));
        var rect = panel.rectTransform;
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(460, 800);
        rect.anchoredPosition = new Vector2(-30, -30);
        Label(panel.transform, "MAIN WEAPON  [1]", 320, 28);
        m4 = MakeButton(panel.transform, "M4", -140);
        smg = MakeButton(panel.transform, "SMG", 0);
        sniper = MakeButton(panel.transform, "SNIPER", 140);
        foreach (var button in new[] { m4, smg, sniper })
        {
            button.GetComponent<RectTransform>().sizeDelta = new Vector2(125, 55);
            var title = button.GetComponentInChildren<TMP_Text>();
            title.rectTransform.sizeDelta = new Vector2(120, 50);
            title.fontSize = 23;
        }
        test = MakeButton(panel.transform, "TEST MODE", 0);
        test.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -295);
        test.GetComponent<RectTransform>().sizeDelta = new Vector2(300, 55);
        test.image.color = new Color(.18f, .2f, .25f);
        test.onClick.RemoveAllListeners();
        test.onClick.AddListener(() => UdpNetworkClient.Instance?.StartOfflineTest());
        spectate = MakeButton(panel.transform, "SPECTATE", 0);
        spectate.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -360);
        spectate.GetComponent<RectTransform>().sizeDelta = new Vector2(300, 55);
        var blackColors = spectate.colors;
        blackColors.normalColor = Color.black;
        blackColors.highlightedColor = new Color(.12f, .12f, .12f);
        blackColors.selectedColor = new Color(.16f, .16f, .16f);
        blackColors.pressedColor = new Color(.04f, .04f, .04f);
        blackColors.disabledColor = new Color(.05f, .05f, .05f);
        spectate.colors = blackColors;
        spectate.onClick.RemoveAllListeners();
        spectate.onClick.AddListener(() => {
            var net = UdpNetworkClient.Instance;
            if (net == null) return;
            if (net.IsSpectating) net.LeaveSpectating(); else net.StartSpectating();
        });
        Label(panel.transform, "MATCH SIZE", 65, 26);
        twoPlayers = ModeButton(panel.transform, "2 PLAYERS", -105, 2);
        fourPlayers = ModeButton(panel.transform, "4 PLAYERS", 105, 4);
        Label(panel.transform, "1 vs 1                 2 vs 2", -55, 21);
        details = Label(panel.transform, "", 160, 22);
        Label(panel.transform, "PREFERRED TEAM", -120, 26);
        teamAuto = TeamButton(panel.transform, "AUTO", -140, 0);
        teamBlue = TeamButton(panel.transform, "BLUE", 0, 1);
        teamRed = TeamButton(panel.transform, "RED", 140, 2);
        Label(panel.transform, "Preference only - teams stay balanced", -235, 18);
        MatchScreenUI.Text(canvas.transform, "CONTROLLER: Left stick / D-pad = Select    CROSS = Confirm", -490, 22);
    }

    void Update()
    {
        var network = UdpNetworkClient.Instance;
        if (network == null || m4 == null) return;
        spectate.interactable = !network.IsMatching || network.IsSpectating;
        spectate.GetComponentInChildren<TMP_Text>().text = network.IsSpectating ? "CANCEL SPECTATING" : "SPECTATE";
        teamAuto.interactable = teamBlue.interactable = teamRed.interactable = !network.IsMatching && !network.IsSpectating;
        teamAuto.image.color = network.PreferredTeam == 0 ? new Color(.35f, .4f, .48f) : new Color(.12f, .14f, .18f);
        teamBlue.image.color = network.PreferredTeam == 1 ? new Color(.1f, .42f, .85f) : new Color(.08f, .16f, .28f);
        teamRed.image.color = network.PreferredTeam == 2 ? new Color(.8f, .16f, .18f) : new Color(.27f, .09f, .1f);
        teamAuto.GetComponentInChildren<TMP_Text>().text = network.PreferredTeam == 0 ? "[AUTO]" : "AUTO";
        teamBlue.GetComponentInChildren<TMP_Text>().text = network.PreferredTeam == 1 ? "[BLUE]" : "BLUE";
        teamRed.GetComponentInChildren<TMP_Text>().text = network.PreferredTeam == 2 ? "[RED]" : "RED";
        bool selectedM4 = network.SelectedPrimary == "M4";
        twoPlayers.interactable = fourPlayers.interactable = test.interactable = m4.interactable = smg.interactable = sniper.interactable = !network.IsMatching;
        m4.image.color = selectedM4 ? new Color(.15f, .55f, .7f) : new Color(.18f, .2f, .25f);
        smg.image.color = network.SelectedPrimary == "SMG" ? new Color(.15f, .55f, .7f) : new Color(.18f, .2f, .25f);
        sniper.image.color = network.SelectedPrimary == "SNIPER" ? new Color(.15f, .55f, .7f) : new Color(.18f, .2f, .25f);
        twoPlayers.image.color = network.SelectedPlayerCount == 2 ? new Color(.15f, .55f, .7f) : new Color(.18f, .2f, .25f);
        fourPlayers.image.color = network.SelectedPlayerCount == 4 ? new Color(.15f, .55f, .7f) : new Color(.18f, .2f, .25f);
        if (network.IsSpectating)
        {
            details.text = network.SpectatorStatus;
            if (FpsInput.LeaveTestPressed) network.LeaveSpectating();
            return;
        }
        var weapon = WeaponDefinitions.Get(network.SelectedPrimary);
        details.text = $"{WeaponDefinitions.DisplayName(weapon.Code)}: {weapon.Capacity} rounds x {weapon.Magazines} magazines"
            + "\n[2] PISTOL: 8 x 2   [3] KNIFE"
            + $"\nMOVE SLOW: {weapon.MovementSlowPercent:0.#}%";
    }

    static Button TeamButton(Transform parent, string title, float x, int team)
    {
        var button = MakeButton(parent, title, x);
        var rect = button.GetComponent<RectTransform>();
        rect.anchoredPosition = new Vector2(x, -180);
        rect.sizeDelta = new Vector2(125, 55);
        button.GetComponentInChildren<TMP_Text>().rectTransform.sizeDelta = new Vector2(120, 50);
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => UdpNetworkClient.Instance?.SelectPreferredTeam(team));
        return button;
    }

    static Button ModeButton(Transform parent, string title, float x, int count)
    {
        var button = MakeButton(parent, title, x);
        button.GetComponent<RectTransform>().anchoredPosition = new Vector2(x, 5);
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => UdpNetworkClient.Instance?.SelectPlayerCount(count));
        return button;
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
        rect.anchoredPosition = new Vector2(x, 250);
        var button = go.GetComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.onClick.AddListener(() => UdpNetworkClient.Instance?.SelectPrimary(code));
        var label = Label(go.transform, WeaponDefinitions.DisplayName(code), 0, 26);
        label.rectTransform.sizeDelta = new Vector2(175, 50);
        return button;
    }
}
