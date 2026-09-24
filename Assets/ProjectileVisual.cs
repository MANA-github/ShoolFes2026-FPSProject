using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

// Online visuals follow authoritative server flights. They never apply local PvP damage.
public class ProjectileVisual : MonoBehaviour
{
    public const float OfflineSpeed = 30f;
    private static readonly Dictionary<long, ProjectileVisual> active = new Dictionary<long, ProjectileVisual>();
    private static readonly HashSet<long> closedFlights = new HashSet<long>();
    private static readonly HashSet<long> shownImpacts = new HashSet<long>();
    private long flightId;
    private Vector3 origin;
    private Vector3 direction;
    private float speed;
    private float maxDistance;
    private float travelled;
    private float snapshotDistance = -1f;
    private float snapshotTime;
    private float arrivedAt = -1f;
    private int offlineDamage = 10;
    private bool online;
    private bool flash;
    private Transform owner;
    private GameObject holePrefab;
    private Material material;
    private LineRenderer trail;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ResetState() { ClearAll(); }

    public static void ClearAll()
    {
        foreach (var visual in active.Values)
            if (visual != null) Destroy(visual.gameObject);
        active.Clear();
        closedFlights.Clear();
        shownImpacts.Clear();
    }

    static bool Float(string value, out float number)
    {
        return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
            && !float.IsNaN(number) && !float.IsInfinity(number);
    }

    static bool Vector(string[] p, int start, out Vector3 value)
    {
        value = Vector3.zero;
        if (!Float(p[start], out float x) || !Float(p[start + 1], out float y) || !Float(p[start + 2], out float z)) return false;
        value = new Vector3(x, y, z);
        return true;
    }

    public static void ReceiveFlight(string[] p, int roundToken)
    {
        if (p.Length != 13 || !int.TryParse(p[1], out int token) || token != roundToken
            || !long.TryParse(p[2], out long id) || id <= 0 || closedFlights.Contains(id)
            || !Vector(p, 4, out Vector3 from) || !Vector(p, 7, out Vector3 direction)
            || !Float(p[10], out float speed) || speed <= 0
            || !Float(p[11], out float limit) || limit < 0 || limit > 100
            || !Float(p[12], out float distance) || distance < 0 || distance > limit) return;
        if (!active.TryGetValue(id, out var visual) || visual == null)
        {
            visual = CreateDot("Network projectile", new Color(1f, 0.75f, 0.1f), 0.12f);
            visual.online = true;
            visual.flightId = id;
            visual.origin = from;
            visual.direction = direction.normalized;
            visual.speed = speed;
            visual.maxDistance = limit;
            visual.AddTrail();
            active[id] = visual;
        }
        if (distance <= visual.snapshotDistance) return;
        visual.snapshotDistance = distance;
        visual.snapshotTime = Time.unscaledTime;
        visual.travelled = Mathf.Max(visual.travelled, distance);
        visual.Draw();
    }

    public static void ReceiveImpact(string[] p, int roundToken)
    {
        if (p.Length != 10 || !int.TryParse(p[1], out int token) || token != roundToken
            || !long.TryParse(p[2], out long id) || id <= 0
            || !int.TryParse(p[3], out int target)
            || !Vector(p, 4, out Vector3 position) || !Vector(p, 7, out Vector3 direction)
            || !shownImpacts.Add(id)) return;
        closedFlights.Add(id);
        if (active.TryGetValue(id, out var visual) && visual != null)
        {
            active.Remove(id);
            Destroy(visual.gameObject);
        }
        if (target < 0) return; // Maximum range, no impact.
        ShowFlash(position, target > 0 ? new Color(1f, 0.25f, 0.1f) : Color.yellow);
        if (target > 0) return;
        // Recover the static surface normal locally for the bullet-hole decal.
        var weapon = FindObjectOfType<WeaponController>();
        if (weapon == null || weapon.bulletHolePrefab == null) return;
        Ray ray = new Ray(position - direction.normalized * 0.2f, direction.normalized);
        if (WorldHit(ray, 0.4f, null, out RaycastHit hit)) MakeHole(hit, weapon.bulletHolePrefab);
    }

    public static void FireOffline(Ray ray, float range, Transform shooter, GameObject prefab, float bulletSpeed = OfflineSpeed, int damage = 10)
    {
        var visual = CreateDot("Local projectile", new Color(1f, 0.75f, 0.1f), 0.12f);
        visual.origin = ray.origin;
        visual.direction = ray.direction.normalized;
        visual.speed = bulletSpeed;
        visual.offlineDamage = damage;
        visual.maxDistance = range;
        visual.owner = shooter;
        visual.holePrefab = prefab;
        visual.AddTrail();
        visual.Draw();
    }

    static ProjectileVisual CreateDot(string name, Color color, float size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        var collider = go.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        go.transform.localScale = Vector3.one * size;
        var visual = go.AddComponent<ProjectileVisual>();
        var renderer = go.GetComponent<Renderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        visual.material = renderer.material;
        visual.material.color = color;
        if (visual.material.HasProperty("_EmissionColor"))
        {
            visual.material.EnableKeyword("_EMISSION");
            visual.material.SetColor("_EmissionColor", color * 3f);
        }
        return visual;
    }

    void AddTrail()
    {
        trail = gameObject.AddComponent<LineRenderer>();
        trail.sharedMaterial = material;
        trail.useWorldSpace = true;
        trail.positionCount = 2;
        trail.startWidth = 0.06f;
        trail.endWidth = 0.02f;
        trail.shadowCastingMode = ShadowCastingMode.Off;
    }

    void Update()
    {
        if (flash) return;
        if (online)
        {
            travelled = Mathf.Max(travelled, Mathf.Min(maxDistance,
                snapshotDistance + (Time.unscaledTime - snapshotTime) * speed));
            if (travelled >= maxDistance)
            {
                if (arrivedAt < 0) arrivedAt = Time.unscaledTime;
                if (Time.unscaledTime - arrivedAt > 0.35f)
                {
                    // Lost impact packets must not leave a permanent bullet in the scene.
                    closedFlights.Add(flightId);
                    active.Remove(flightId);
                    Destroy(gameObject);
                }
            }
        }
        else
        {
            float step = Mathf.Min(maxDistance - travelled, speed * Time.deltaTime);
            Ray segment = new Ray(origin + direction * travelled, direction);
            if (WorldHit(segment, step, owner, out RaycastHit hit))
            {
                hit.collider.GetComponent<Health>()?.TakeDamage(offlineDamage);
                ShowFlash(hit.point, Color.yellow);
                MakeHole(hit, holePrefab);
                Destroy(gameObject);
                return;
            }
            travelled += step;
            if (travelled >= maxDistance) Destroy(gameObject);
        }
        Draw();
    }

    void Draw()
    {
        transform.position = origin + direction * travelled;
        if (trail == null) return;
        trail.SetPosition(0, transform.position);
        trail.SetPosition(1, origin + direction * Mathf.Max(0, travelled - 0.6f));
    }

    static bool WorldHit(Ray ray, float distance, Transform shooter, out RaycastHit nearest)
    {
        nearest = default;
        bool found = false;
        foreach (var hit in Physics.RaycastAll(ray, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if ((shooter != null && hit.collider.transform.IsChildOf(shooter))
                || hit.collider.GetComponentInParent<RemotePlayerView>() != null
                || hit.collider.GetComponentInParent<PlayerController>() != null) continue;
            if (!found || hit.distance < nearest.distance) { found = true; nearest = hit; }
        }
        return found;
    }

    static void ShowFlash(Vector3 position, Color color)
    {
        var effect = CreateDot("Impact", color, 0.2f);
        effect.flash = true;
        effect.transform.position = position;
        Destroy(effect.gameObject, 0.12f);
    }

    static void MakeHole(RaycastHit hit, GameObject prefab)
    {
        if (prefab == null) return;
        var hole = Instantiate(prefab, hit.point + hit.normal * 0.002f, Quaternion.LookRotation(hit.normal));
        hole.transform.SetParent(hit.collider.transform);
        foreach (var collider in hole.GetComponentsInChildren<Collider>()) collider.enabled = false;
        Destroy(hole, 10f);
    }

    void OnDestroy()
    {
        // ClearAll can run before Unity destroys the old scene's objects.
        if (active.TryGetValue(flightId, out var current) && current == this) active.Remove(flightId);
        if (material != null) Destroy(material);
    }
}
