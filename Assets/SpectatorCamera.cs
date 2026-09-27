using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Camera only: no renderer, collider, rigidbody, Health or network player identity.
public sealed class SpectatorCamera : MonoBehaviour
{
    public float flySpeed = 10f;
    public float fastMultiplier = 3f;
    public float mouseSensitivity = 2f;
    public float controllerSensitivity = 120f;
    readonly Dictionary<int, RemotePlayerView> views = new Dictionary<int, RemotePlayerView>();
    readonly List<int> removed = new List<int>();
    Camera view;
    TMP_Text status;
    float pitch = 25, yaw;
    int token = -1;

    public static void Create()
    {
        foreach (var player in FindObjectsOfType<PlayerController>(true)) player.gameObject.SetActive(false);
        foreach (var camera in FindObjectsOfType<Camera>()) camera.enabled = false;
        foreach (var listener in FindObjectsOfType<AudioListener>()) listener.enabled = false;
        foreach (var canvas in FindObjectsOfType<Canvas>()) canvas.enabled = false;
        var go = new GameObject("Spectator Camera", typeof(Camera), typeof(AudioListener), typeof(SpectatorCamera));
        go.tag = "MainCamera";
        go.transform.SetPositionAndRotation(new Vector3(0, 15, -20), Quaternion.Euler(25, 0, 0));
    }

    void Start()
    {
        view = GetComponent<Camera>();
        view.nearClipPlane = .03f;
        view.farClipPlane = 1500;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        var canvas = MatchScreenUI.CreateCanvas(transform, "Spectator HUD", 250);
        status = MatchScreenUI.Text(canvas.transform, "SPECTATOR", 440, 24);
        status.rectTransform.sizeDelta = new Vector2(1700, 150);
        var help = MatchScreenUI.Text(canvas.transform,
            "WASD / Left stick: Fly   Mouse / Right stick: Look\nSpace / R1: Up   Ctrl / L1: Down   Shift / L3: Faster   Esc / Options: Lobby", -450, 22);
        help.rectTransform.sizeDelta = new Vector2(1700, 100);
    }

    void Update()
    {
        var net = UdpNetworkClient.Instance;
        if (net == null || !net.IsSpectating) return;
        if (Application.isFocused)
        {
            if (FpsInput.LeaveTestPressed) { net.LeaveSpectating(); return; }
            var pad = FpsInput.Pad;
            float dt = Time.unscaledDeltaTime;
            Vector2 look = FpsInput.Look * controllerSensitivity * dt;
            yaw += Input.GetAxisRaw("Mouse X") * mouseSensitivity + look.x;
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * mouseSensitivity - look.y, -89, 89);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            float vertical = (Input.GetKey(KeyCode.Space) || (pad?.rightShoulder.isPressed ?? false) ? 1 : 0)
                - (Input.GetKey(KeyCode.LeftControl) || (pad?.leftShoulder.isPressed ?? false) ? 1 : 0);
            Vector2 move = FpsInput.Move;
            Vector3 direction = transform.forward * move.y + transform.right * move.x + Vector3.up * vertical;
            float speed = flySpeed * (FpsInput.SprintHeld ? fastMultiplier : 1);
            transform.position += Vector3.ClampMagnitude(direction, 1) * speed * dt;
        }
        if (token != net.RoundToken)
        {
            foreach (var remote in views.Values) if (remote != null) Destroy(remote.gameObject);
            views.Clear();
            token = net.RoundToken;
        }
        removed.Clear();
        foreach (var pair in views) if (!net.PlayerStates.ContainsKey(pair.Key)) removed.Add(pair.Key);
        foreach (int id in removed) { if (views[id] != null) Destroy(views[id].gameObject); views.Remove(id); }
        foreach (var pair in net.PlayerStates)
        {
            if (!views.TryGetValue(pair.Key, out var remote))
            {
                remote = RemotePlayerView.Create(pair.Key, pair.Value, view);
                // Even the locally rendered players cannot collide with the spectator camera.
                foreach (var collider in remote.GetComponentsInChildren<Collider>()) collider.enabled = false;
                views.Add(pair.Key, remote);
            }
            remote.SetState(pair.Value);
        }
        status.text = $"SPECTATOR  |  {(net.MatchPlayerCount == 4 ? "2 vs 2" : "1 vs 1")}  |  ROUND {net.CurrentRound}"
            + $"  |  BLUE {net.Player1Wins} - {net.Player2Wins} RED  |  {Mathf.CeilToInt(net.RemainingTime)}s\n{net.SpectatorStatus}";
    }

    void OnDestroy()
    {
        foreach (var remote in views.Values) if (remote != null) Destroy(remote.gameObject);
    }
}
