using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BattleIntro : MonoBehaviour
{
    public static bool ControlsEnabled { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        ControlsEnabled = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        ControlsEnabled = false;
        bool field = (scene.name == "testStage" || scene.name == "Map_2v2_FPS_Greybox(ver1.1)");
        Cursor.lockState = field ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !field;
        if (field) new GameObject("Kill log HUD").AddComponent<KillLogHUD>();
        if (field && UdpNetworkClient.Instance != null && UdpNetworkClient.Instance.IsSpectating)
        {
            SpectatorCamera.Create();
            return;
        }
        if (field) new GameObject("BattleIntro").AddComponent<BattleIntro>();
        if (scene.name == "Lobby") new GameObject("LobbyWeaponSelector").AddComponent<LobbyWeaponSelector>();
    }

    IEnumerator Start()
    {
        Canvas canvas = MatchScreenUI.CreateCanvas(transform, "Battle intro", 200);
        Image shade = MatchScreenUI.Panel(canvas.transform, new Color(0.2f, 0.2f, 0.2f, 0.78f));
        TMP_Text label = MatchScreenUI.Text(canvas.transform, "WAITING FOR PLAYERS...", 0, 58);
        label.rectTransform.sizeDelta = new Vector2(1600, 340);
        TMP_Text heading = MatchScreenUI.Text(canvas.transform, "", 220, 42);
        TMP_Text hint = MatchScreenUI.Text(canvas.transform, "", -205, 32);
        // Let scene Start methods finish placing the player before reporting readiness.
        yield return null;
        UdpNetworkClient network = UdpNetworkClient.Instance;
        if (network != null && network.IsOfflineTest)
        {
            label.text = "TEST MODE";
            yield return null;
            shade.gameObject.SetActive(false);
            ControlsEnabled = true;
            yield return new WaitForSecondsRealtime(.6f);
            Destroy(canvas.gameObject);
            yield break;
        }
        if (network != null && network.CurrentRound > 0)
        {
            float nextReady = 0f;
            while (!network.BattleStarted)
            {
                if (Time.unscaledTime >= nextReady)
                {
                    network.SendMessageToServer($"FIELD_READY,{network.RoundToken}");
                    nextReady = Time.unscaledTime + 0.5f;
                }
                float countdown = network.BattleCountdown;
                bool teamMatch = network.MatchPlayerCount == 4;
                Color teamColor = network.LocalTeam == 1 ? new Color(.25f, .65f, 1f) : new Color(1f, .3f, .3f);
                string teamName = network.LocalTeam == 1 ? "BLUE TEAM" : "RED TEAM";
                bool revealTeam = teamMatch && (countdown < 0 || countdown > 6f);
                heading.text = revealTeam ? $"YOUR TEAM  |  YOU ARE User{network.PlayerId}" : $"ROUND {network.CurrentRound}  |  YOU ARE User{network.PlayerId}";
                label.fontSize = revealTeam ? 118 : countdown < 0 ? 58 : 160;
                label.color = revealTeam ? teamColor : Color.white;
                label.text = revealTeam ? teamName : countdown < 0 ? "WAITING FOR PLAYERS..."
                    : countdown > 0 ? Mathf.Clamp(Mathf.CeilToInt(countdown / 2f), 1, 3).ToString() : "READY";
                hint.text = countdown < 0 ? (teamMatch ? "WAITING FOR PLAYERS..." : "")
                    : revealTeam ? "2 vs 2" : teamMatch ? teamName : "";
                hint.color = teamMatch && !revealTeam ? teamColor : Color.white;
                shade.color = revealTeam ? new Color(teamColor.r * .18f, teamColor.g * .18f, teamColor.b * .18f, .92f)
                    : new Color(.08f, .09f, .12f, .7f);
                yield return null;
            }
        }
        else
        {
            // Also supports playing the field directly in the Unity editor.
            label.fontSize = 160;
            for (int count = 3; count >= 1; count--)
            {
                label.text = count.ToString();
                yield return new WaitForSecondsRealtime(2f);
            }
        }
        heading.text = hint.text = "";
        label.fontSize = 80;
        label.color = Color.white;
        label.text = "Battle start";
        // Ensure the start message has been rendered before enabling input.
        yield return null;
        shade.gameObject.SetActive(false);
        ControlsEnabled = true;
        yield return new WaitForSecondsRealtime(0.6f);
        Destroy(canvas.gameObject);
    }

    void OnDestroy() { ControlsEnabled = false; }
}

internal static class MatchScreenUI
{
    public static Canvas CreateCanvas(Transform parent, string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(parent, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        return canvas;
    }

    public static Image Panel(Transform parent, Color color)
    {
        var go = new GameObject("Background", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    public static TMP_Text Text(Transform parent, string value, float y, float size)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(1500, 140);
        rect.anchoredPosition = new Vector2(0, y);
        var text = go.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }
}
