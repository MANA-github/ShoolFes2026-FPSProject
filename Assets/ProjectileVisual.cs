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
    private LineRenderer[] impactSparks;
    private float impactStarted;
    private Transform owner;
    private GameObject holePrefab;
    private Material material;
    private Mesh bulletMesh;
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
            visual = CreateBullet("Network projectile");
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
        if (target > 0)
        {
            ShowFlash(position, new Color(1f, 0.25f, 0.1f));
            return;
        }
        // Surface feedback does not depend on a local weapon or decal prefab (spectators too).
        Ray ray = new Ray(position - direction.normalized * 0.2f, direction.normalized);
        if (WorldHit(ray, 0.4f, null, out RaycastHit hit))
        {
            ShowSurfaceImpact(hit.point, hit.normal);
            var weapon = FindObjectOfType<WeaponController>();
            if (weapon != null) MakeHole(hit, weapon.bulletHolePrefab);
        }
        else ShowSurfaceImpact(position, -direction);
    }

    public static void FireOffline(Ray ray, float range, Transform shooter, GameObject prefab, float bulletSpeed = OfflineSpeed, int damage = 10)
    {
        var visual = CreateBullet("Local projectile");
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

    // A fired projectile is the copper-jacketed bullet, without the cartridge case.
    static ProjectileVisual CreateBullet(string name)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        var visual = go.AddComponent<ProjectileVisual>();
        visual.bulletMesh = BuildBulletMesh();
        go.GetComponent<MeshFilter>().sharedMesh = visual.bulletMesh;
        visual.material = new Material(Shader.Find("Standard"));
        visual.material.color = new Color(.72f, .38f, .17f);
        visual.material.SetFloat("_Metallic", .82f);
        visual.material.SetFloat("_Glossiness", .68f);
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = visual.material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return visual;
    }

    public static Mesh BuildBulletMesh()
    {
        const int sides = 20;
        // Boat-tail base, cylindrical jacket and rounded ogive, pointing along +Z.
        float[] z = { -.17f, -.155f, -.125f, -.025f, .008f, .038f, .064f, .083f, .096f, .102f };
        float[] radius = { .026f, .035f, .042f, .042f, .039f, .033f, .025f, .016f, .007f, 0f };
        var vertices = new Vector3[z.Length * sides + 1];
        var triangles = new int[((z.Length - 1) * sides * 2 + sides) * 3];
        int index = 0;
        for (int ring = 0; ring < z.Length; ring++)
            for (int side = 0; side < sides; side++)
            {
                float angle = side * Mathf.PI * 2 / sides;
                vertices[ring * sides + side] = new Vector3(Mathf.Cos(angle) * radius[ring], Mathf.Sin(angle) * radius[ring], z[ring]);
                if (ring == z.Length - 1) continue;
                int a = ring * sides + side, b = ring * sides + (side + 1) % sides;
                triangles[index++] = a; triangles[index++] = b; triangles[index++] = a + sides;
                triangles[index++] = b; triangles[index++] = b + sides; triangles[index++] = a + sides;
            }
        vertices[vertices.Length - 1] = new Vector3(0, 0, z[0]);
        for (int side = 0; side < sides; side++)
        {
            triangles[index++] = vertices.Length - 1;
            triangles[index++] = (side + 1) % sides;
            triangles[index++] = side;
        }
        var mesh = new Mesh { name = "Copper jacket ogive bullet" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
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
        trail.startWidth = 0.018f;
        trail.endWidth = 0.003f;
        trail.shadowCastingMode = ShadowCastingMode.Off;
    }

    void Update()
    {
        if (impactSparks != null) { AnimateSurfaceImpact(); return; }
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
                ShowSurfaceImpact(hit.point, hit.normal);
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
        if (direction.sqrMagnitude > .0001f) transform.rotation = Quaternion.LookRotation(direction);
        if (trail == null) return;
        trail.SetPosition(0, transform.position);
        trail.SetPosition(1, origin + direction * Mathf.Max(0, travelled - 0.28f));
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

    static void ShowSurfaceImpact(Vector3 position, Vector3 normal)
    {
        if (normal.sqrMagnitude < .0001f) normal = Vector3.up;
        var go = new GameObject("Surface impact sparks");
        go.transform.SetPositionAndRotation(position + normal.normalized * .006f, Quaternion.LookRotation(normal));
        var effect = go.AddComponent<ProjectileVisual>();
        effect.flash = true;
        effect.impactStarted = Time.unscaledTime;
        effect.material = new Material(Shader.Find("Standard"));
        effect.material.color = new Color(.72f, .74f, .76f);
        effect.material.SetFloat("_Glossiness", .15f);
        effect.impactSparks = new LineRenderer[5];
        for (int i = 0; i < effect.impactSparks.Length; i++)
        {
            var spark = new GameObject("Spark").AddComponent<LineRenderer>();
            spark.transform.SetParent(go.transform, false);
            spark.sharedMaterial = effect.material;
            spark.useWorldSpace = false;
            spark.positionCount = 2;
            spark.shadowCastingMode = ShadowCastingMode.Off;
            spark.receiveShadows = false;
            effect.impactSparks[i] = spark;
        }
        effect.AnimateSurfaceImpact();
        Destroy(go, .18f);
    }

    void AnimateSurfaceImpact()
    {
        float t = Mathf.Clamp01((Time.unscaledTime - impactStarted) / .18f);
        if (t >= 1) { Destroy(gameObject); return; }
        for (int i = 0; i < impactSparks.Length; i++)
        {
            float angle = i * Mathf.PI * 2 / impactSparks.Length;
            var outward = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), .55f).normalized;
            float distance = Mathf.Lerp(.018f, .095f, t) * (i % 2 == 0 ? 1 : .7f);
            var spark = impactSparks[i];
            spark.SetPosition(0, outward * distance);
            spark.SetPosition(1, outward * (distance + .025f * (1 - t)));
            spark.startWidth = .006f * (1 - t);
            spark.endWidth = .001f * (1 - t);
        }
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
        if (bulletMesh != null) Destroy(bulletMesh);
    }
}
