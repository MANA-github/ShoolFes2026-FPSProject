using UnityEngine.UI;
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
    private KnifeView knifeView;
    private GameObject feedback;
    private AudioSource shotAudio;
    private AudioClip pistolShot;
    private AudioClip sniperShot;
    private AudioClip arShot;
    private AudioClip knifeSwing;
    private AudioSource reloadAudio;
    private bool wasReloading;

    void Start()
    {
        pistolShot = Resources.Load<AudioClip>("Audio/Weapons/Pistol");
        sniperShot = Resources.Load<AudioClip>("Audio/Weapons/SR");
        arShot = Resources.Load<AudioClip>("Audio/Weapons/AR");
        knifeSwing = Resources.Load<AudioClip>("Audio/Weapons/Knife");
        reloadAudio = gameObject.AddComponent<AudioSource>();
        reloadAudio.playOnAwake = false;
        reloadAudio.loop = false;
        reloadAudio.spatialBlend = 0f;
        reloadAudio.volume = .8f;
        reloadAudio.clip = Resources.Load<AudioClip>("Audio/Weapons/Reload");
        shotAudio = gameObject.AddComponent<AudioSource>();
        shotAudio.playOnAwake = false;
        shotAudio.loop = false;
        shotAudio.spatialBlend = 0f;
        shotAudio.volume = .8f;
        offlinePrimary = WeaponDefinitions.NormalizePrimary(PlayerPrefs.GetString("PrimaryWeapon", "M4"));
        for (int slot = 1; slot <= 3; slot++)
        {
            var spec = WeaponDefinitions.Get(OfflineCode(slot));
            offlineAmmo[slot] = spec.Capacity;
            offlineReserve[slot] = spec.Capacity * Mathf.Max(0, spec.Magazines - 1);
        }
        var canvas = MatchScreenUI.CreateCanvas(transform, "Weapon feedback", 25);
        feedback = canvas.gameObject;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var rect = new GameObject("Knife and slash trail", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(1920, 1080);
        knifeView = rect.gameObject.AddComponent<KnifeView>();
        knifeView.raycastTarget = false;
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

    public void ShowKnifeSwing()
    {
        if (!CanShowKnife()) return;
        knifeView?.SetVisible(true);
        knifeView?.Swing();
        if (knifeSwing != null && shotAudio != null) shotAudio.PlayOneShot(knifeSwing);
        GetComponentInChildren<PlayerAvatarMotion>()?.PlayKnifeAttack();
    }

    bool CanShowKnife()
    {
        if (!isActiveAndEnabled || !BattleIntro.ControlsEnabled || playerCamera == null) return false;
        var network = UdpNetworkClient.Instance;
        if (network != null && !network.IsOfflineTest)
            return !network.IsSpectating && network.BattleStarted && network.LocalHp > 0 && network.LocalWeapon == "KNIFE";
        return TestWeapon == "KNIFE";
    }

    void LateUpdate()
    {
        knifeView?.SetVisible(CanShowKnife());
        var network = UdpNetworkClient.Instance;
        bool reloading = false;
        if (BattleIntro.ControlsEnabled && playerCamera != null)
        {
            if (network == null || network.IsOfflineTest)
                reloading = offlineReloadEnds > Time.unscaledTime;
            else if (!network.IsSpectating && network.BattleStarted && network.LocalHp > 0)
                reloading = network.PlayerStates.TryGetValue(network.PlayerId, out var own) && own.Reloading;
        }
        // Follow the confirmed reload state so repeated button presses do not restart the sound.
        if (reloading && !wasReloading && reloadAudio != null && reloadAudio.clip != null)
            reloadAudio.Play();
        if (!reloading && wasReloading && reloadAudio != null) reloadAudio.Stop();
        wasReloading = reloading;
    }
    void OnDisable()
    {
        knifeView?.SetVisible(false);
        if (shotAudio != null) shotAudio.Stop();
        if (reloadAudio != null) reloadAudio.Stop();
        wasReloading = false;
    }
    void OnDestroy() { if (feedback != null) Destroy(feedback); }

    void Update()
    {
        if (!BattleIntro.ControlsEnabled || playerCamera == null) return;
        var network = UdpNetworkClient.Instance;
        if (network != null && network.IsOfflineTest) network = null;
        if (network != null && (!network.BattleStarted || network.LocalHp <= 0)) return;
        desiredSlot = FpsInput.RequestedWeapon(desiredSlot);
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
        if (FpsInput.ReloadPressed && !spec.Melee)
        {
            if (network != null) network.SendReload();
            else if (offlineReloadEnds == 0 && offlineAmmo[offlineSlot] < spec.Capacity && offlineReserve[offlineSlot] > 0)
                offlineReloadEnds = Time.unscaledTime + spec.ReloadSeconds;
        }
        bool trigger = spec.Automatic ? FpsInput.FireHeld : FpsInput.FirePressed;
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
        // Update has already checked ammunition, reload state and the firing interval.
        var shotClip = spec.Code == "PISTOL" ? pistolShot : spec.Code == "SNIPER" ? sniperShot : (spec.Code == "M4" || spec.Code == "SMG") ? arShot : null;
        if (shotClip != null && shotAudio != null) shotAudio.PlayOneShot(shotClip);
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
