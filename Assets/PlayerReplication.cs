using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class NetworkPlayerState
{
    public long Revision;
    public Vector3 Position;
    public float Yaw;
    public int Hp;
    public int Ammo;
    public bool Alive;
    public bool Reloading;
    public int Slot;
    public string Weapon;
    public int Capacity;
    public int Reserve;
}

// Attached to the local player by PlayerSpawner, after its spawn position is set.
public class PlayerReplication : MonoBehaviour
{
    private readonly Dictionary<int, RemotePlayerView> remotes = new Dictionary<int, RemotePlayerView>();
    private Camera view;
    private TMP_Text status;
    private float nextPosition;

    void Start()
    {
        view = GetComponentInChildren<Camera>();
        var canvas = MatchScreenUI.CreateCanvas(transform, "Combat HUD", 20);
        status = MatchScreenUI.Text(canvas.transform, "", -450, 28);
        MatchScreenUI.Text(canvas.transform, "+", 0, 28);
        // The local body can cover the first-person view. Its collider is kept.
        foreach (var renderer in GetComponents<Renderer>()) renderer.enabled = false;
        PublishPosition();
    }

    void LateUpdate()
    {
        var network = UdpNetworkClient.Instance;
        if (network == null) return;
        if (Time.unscaledTime >= nextPosition) PublishPosition();
        foreach (var pair in network.PlayerStates)
        {
            if (pair.Key == network.PlayerId) continue;
            if (!remotes.TryGetValue(pair.Key, out var remote))
            {
                remote = RemotePlayerView.Create(pair.Key, pair.Value, view);
                remotes.Add(pair.Key, remote);
            }
            remote.SetState(pair.Value);
        }
        bool reloading = network.PlayerStates.TryGetValue(network.PlayerId, out var own) && own.Reloading;
        string weapon = network.LocalWeapon;
        string ammo = own == null ? "" : own.Slot == 3 ? "MELEE"
            : $"{own.Ammo} / {own.Capacity}   RESERVE {own.Reserve}";
        status.text = $"HP {network.LocalHp} / 100     [{network.LocalSlot}] {weapon}     {ammo}"
            + (reloading ? "  RELOADING..." : "") + "\n[1] MAIN   [2] PISTOL   [3] KNIFE   [R] RELOAD";
    }

    public void PublishPosition()
    {
        if (view == null) view = GetComponentInChildren<Camera>();
        UdpNetworkClient.Instance?.SendPosition(transform, view);
        nextPosition = Time.unscaledTime + 0.05f;
    }

    void OnDestroy()
    {
        foreach (var remote in remotes.Values)
            if (remote != null) Destroy(remote.gameObject);
    }
}
