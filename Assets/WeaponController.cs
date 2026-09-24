using TMPro;
using UnityEngine;

public class WeaponController : MonoBehaviour
{
    public float range = 100f;
    public Camera playerCamera;
    public GameObject bulletHolePrefab;
    private float nextShot;
    private float nextSwitchRetry;
    private int desiredSlot = 1;
    private int offlineSlot = 1;
    private string offlinePrimary;
    private readonly int[] offlineAmmo = new int[4];
    private readonly int[] offlineReserve = new int[4];
    private float offlineReloadEnds;
    private TMP_Text swingText;
    private float swingUntil;

    void Start()
    {
        offlinePrimary = PlayerPrefs.GetString("PrimaryWeapon", "M4") == "SMG" ? "SMG" : "M4";
        for (int slot = 1; slot <= 3; slot++)
        {
            var spec = WeaponDefinitions.Get(OfflineCode(slot));
            offlineAmmo[slot] = spec.Capacity;
            offlineReserve[slot] = spec.Capacity * Mathf.Max(0, spec.Magazines - 1);
        }
        var canvas = MatchScreenUI.CreateCanvas(transform, "Weapon feedback", 25);
        swingText = MatchScreenUI.Text(canvas.transform, "", -30, 100);
    }

    private readonly System.Collections.Generic.Dictionary<string, float> testSpeeds = new System.Collections.Generic.Dictionary<string, float>();
    public string TestWeapon => OfflineCode(offlineSlot);
    public int TestAmmo => offlineAmmo[offlineSlot];
    public int TestReserve => offlineReserve[offlineSlot];
    public bool TestReloading => offlineReloadEnds > 0;
    public float TestBulletSpeed => testSpeeds.TryGetValue(TestWeapon, out float speed) ? speed : WeaponDefinitions.Get(TestWeapon).Speed;
    public void AdjustTestSpeed(float delta)
    {
        if (offlineSlot != 3) testSpeeds[TestWeapon] = Mathf.Clamp(TestBulletSpeed + delta, 1f, 500f);
    }
    public void RefillTestAmmo()
    {
        offlineReloadEnds = 0;
        for (int slot = 1; slot <= 3; slot++)
        {
            var spec = WeaponDefinitions.Get(OfflineCode(slot));
            offlineAmmo[slot] = spec.Capacity;
            offlineReserve[slot] = spec.Capacity * Mathf.Max(0, spec.Magazines - 1);
        }
    }

    string OfflineCode(int slot) => slot == 1 ? offlinePrimary : slot == 2 ? "PISTOL" : "KNIFE";

    public void ShowKnifeSwing() { swingUntil = Time.unscaledTime + .16f; }

    void Update()
    {
        if (swingText != null) swingText.text = Time.unscaledTime < swingUntil ? "/" : "";
        if (!BattleIntro.ControlsEnabled || playerCamera == null) return;
        var network = UdpNetworkClient.Instance;
        if (network != null && network.IsOfflineTest) network = null;
        if (network != null && (!network.BattleStarted || network.LocalHp <= 0)) return;
        if (Input.GetKeyDown(KeyCode.Alpha1)) desiredSlot = 1;
        if (Input.GetKeyDown(KeyCode.Alpha2)) desiredSlot = 2;
        if (Input.GetKeyDown(KeyCode.Alpha3)) desiredSlot = 3;
        if (network != null && network.LocalSlot != desiredSlot)
        {
            if (Time.unscaledTime >= nextSwitchRetry)
            {
                network.SendWeaponSwitch(desiredSlot);
                nextSwitchRetry = Time.unscaledTime + .25f;
            }
            return; // Do not accidentally fire the previous weapon before the switch is acknowledged.
        }
        if (network == null && offlineSlot != desiredSlot)
        {
            offlineReloadEnds = 0;
            offlineSlot = desiredSlot;
        }
        var spec = WeaponDefinitions.Get(network != null ? network.LocalWeapon : OfflineCode(offlineSlot));
        if (network == null && offlineReloadEnds > 0 && Time.unscaledTime >= offlineReloadEnds)
        {
            int transfer = Mathf.Min(spec.Capacity - offlineAmmo[offlineSlot], offlineReserve[offlineSlot]);
            offlineAmmo[offlineSlot] += transfer;
            offlineReserve[offlineSlot] -= transfer;
            offlineReloadEnds = 0;
        }
        if (Input.GetKeyDown(KeyCode.R) && !spec.Melee)
        {
            if (network != null) network.SendReload();
            else if (offlineReloadEnds == 0 && offlineAmmo[offlineSlot] < spec.Capacity && offlineReserve[offlineSlot] > 0)
                offlineReloadEnds = Time.unscaledTime + spec.ReloadSeconds;
        }
        bool trigger = spec.Automatic ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
        if (!trigger || Time.unscaledTime < nextShot) return;
        if (network != null)
        {
            if (network.PlayerStates.TryGetValue(network.PlayerId, out var own) && own.Reloading) return;
            if (!spec.Melee && network.LocalAmmo <= 0) return;
        }
        else
        {
            if (offlineReloadEnds > 0 || (!spec.Melee && offlineAmmo[offlineSlot] <= 0)) return;
            if (!spec.Melee) offlineAmmo[offlineSlot]--;
        }
        nextShot = Time.unscaledTime + spec.Interval + .01f;
        Shoot(spec);
    }

    void Shoot(WeaponDefinition spec)
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(.5f, .5f, 0));
        float worldDistance = Mathf.Min(range, spec.Range);
        RaycastHit? worldHit = null;
        foreach (var hit in Physics.RaycastAll(ray, worldDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(transform)
                || hit.collider.GetComponentInParent<RemotePlayerView>() != null) continue;
            if (hit.distance < worldDistance) { worldDistance = hit.distance; worldHit = hit; }
        }
        var network = UdpNetworkClient.Instance;
        if (network != null && network.IsOfflineTest) network = null;
        if (network != null)
        {
            GetComponent<PlayerReplication>()?.PublishPosition();
            network.SendShot(ray.direction, worldDistance);
        }
        else if (spec.Melee)
        {
            ShowKnifeSwing();
            if (worldHit.HasValue) worldHit.Value.collider.GetComponent<Health>()?.TakeDamage(spec.Damage);
        }
        else
        {
            ProjectileVisual.FireOffline(ray, Mathf.Min(range, spec.Range), transform, bulletHolePrefab, TestBulletSpeed, spec.Damage);
        }
    }
}
