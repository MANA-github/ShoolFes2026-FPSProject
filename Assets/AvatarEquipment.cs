using UnityEngine;
using UnityEngine.Rendering;

// Visual attachment only. Weapon selection comes from the existing authoritative state.
[DefaultExecutionOrder(120)]
public sealed class AvatarEquipment : MonoBehaviour
{
    [SerializeField] Transform owner, model;
    [SerializeField] bool firstPerson;
    Transform rightUpper, rightElbow, rightHand, leftUpper, leftElbow, leftHand;
    GameObject held;
    Material metal, grip;
    string displayed;
    RemotePlayerView remote;
    WeaponController localWeapon;
    PlayerAvatarMotion motion;

    public void Initialize(Transform player, Transform skeleton, bool local)
    {
        owner = player; model = skeleton; firstPerson = local;
        FindBones();
    }
    void FindBones()
    {
        if (owner == null || model == null) return;
        remote = owner.GetComponent<RemotePlayerView>();
        localWeapon = owner.GetComponentInChildren<WeaponController>();
        motion = GetComponent<PlayerAvatarMotion>();
        foreach (var bone in model.GetComponentsInChildren<Transform>(true))
        {
            switch (bone.name)
            {
                case "J_Bip_R_UpperArm": rightUpper = bone; break;
                case "J_Bip_R_LowerArm": rightElbow = bone; break;
                case "J_Bip_R_Hand": rightHand = bone; break;
                case "J_Bip_L_UpperArm": leftUpper = bone; break;
                case "J_Bip_L_LowerArm": leftElbow = bone; break;
                case "J_Bip_L_Hand": leftHand = bone; break;
            }
        }
    }
    void OnEnable()
    {
        // Also remove an already-spawned attachment when scripts reload during Play.
        if (held != null) { held.SetActive(false); Destroy(held); held = null; }
        enabled = false;
    }
    void LateUpdate()
    {
        if (owner == null || rightUpper == null || rightElbow == null || rightHand == null) return;
        string code;
        if (remote != null) code = remote.EquippedWeapon;
        else
        {
            var net = UdpNetworkClient.Instance;
            code = net != null && !net.IsOfflineTest ? net.LocalWeapon : localWeapon != null ? localWeapon.TestWeapon : "M4";
        }
        if (string.IsNullOrEmpty(code)) code = "M4";
        if (code != displayed || held == null) Equip(code);
        if (held == null) return;
        bool knife = code == "KNIFE";
        // Keep the procedural knife slash; otherwise solve a stable grip in front of the torso.
        if (!knife || motion == null || !motion.KnifeAttacking)
        {
            Vector3 target = rightUpper.position + owner.TransformDirection(new Vector3(-.035f, -.27f, knife ? .20f : .32f));
            SolveArm(rightUpper, rightElbow, rightHand, target, owner.right);
        }
        held.transform.position = rightHand.position;
        held.transform.rotation = knife && motion != null && motion.KnifeAttacking
            ? Quaternion.LookRotation(rightHand.position - rightElbow.position, owner.up)
            : owner.rotation;
        if (!knife)
        {
            Vector3 support = held.transform.position + owner.TransformDirection(code == "PISTOL"
                ? new Vector3(-.045f, -.025f, .015f) : new Vector3(-.015f, .015f, code == "SMG" ? .18f : .25f));
            SolveArm(leftUpper, leftElbow, leftHand, support, -owner.right);
        }
    }

    // Analytic two-bone IK; upper/lower rotations preserve the imported bone axes.
    public static void SolveArm(Transform upper, Transform elbow, Transform hand, Vector3 target, Vector3 pole)
    {
        if (upper == null || elbow == null || hand == null) return;
        float a = Vector3.Distance(upper.position, elbow.position), b = Vector3.Distance(elbow.position, hand.position);
        if (a < .001f || b < .001f) return;
        Vector3 delta = target - upper.position;
        if (delta.sqrMagnitude < .000001f) return;
        Vector3 direction = delta.normalized;
        float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .0001f, a + b - .0001f);
        Vector3 bend = Vector3.ProjectOnPlane(pole, direction).normalized;
        if (bend.sqrMagnitude < .01f) bend = Vector3.ProjectOnPlane(Vector3.down, direction).normalized;
        float along = (a * a - b * b + distance * distance) / (2 * distance);
        Vector3 elbowTarget = upper.position + direction * along + bend * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
        upper.rotation = Quaternion.FromToRotation(elbow.position - upper.position, elbowTarget - upper.position) * upper.rotation;
        Vector3 reachable = upper.position + direction * distance;
        elbow.rotation = Quaternion.FromToRotation(hand.position - elbow.position, reachable - elbow.position) * elbow.rotation;
    }

    void Equip(string code)
    {
        if (held != null) { held.name = "Retired weapon"; held.SetActive(false); Destroy(held); }
        displayed = code;
        if (metal == null)
        {
            metal = new Material(Shader.Find("Standard")) { color = new Color(.16f, .18f, .20f) };
            metal.SetFloat("_Metallic", .75f); metal.SetFloat("_Glossiness", .38f);
            grip = new Material(Shader.Find("Standard")) { color = new Color(.055f, .06f, .065f) };
            grip.SetFloat("_Glossiness", .18f);
        }
        held = new GameObject("Held " + code);
        held.transform.SetParent(rightHand, false);
        Vector3 scale = rightHand.lossyScale;
        held.transform.localScale = new Vector3(1 / Mathf.Max(.001f, Mathf.Abs(scale.x)), 1 / Mathf.Max(.001f, Mathf.Abs(scale.y)), 1 / Mathf.Max(.001f, Mathf.Abs(scale.z)));
        if (code == "M4")
        {
            var asset = Resources.Load<GameObject>("Weapons/AvatarRifle");
            if (asset != null)
            {
                var rifle = Instantiate(asset, held.transform, false);
                rifle.transform.localRotation = Quaternion.Euler(0, 180, 0);
                rifle.transform.localPosition = new Vector3(0, .02f, -.33f);
                foreach (var r in rifle.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = r.name.Contains("Grip") || r.name.Contains("Stock") ? grip : metal;
                    r.sharedMaterials = mats;
                }
            }
            else BuildCompactGun(false);
        }
        else if (code == "KNIFE")
        {
            Part("Grip", new Vector3(0, 0, -.025f), new Vector3(.035f, .035f, .12f), grip);
            Part("Guard", new Vector3(0, 0, .04f), new Vector3(.09f, .025f, .015f), metal);
            Part("Blade", new Vector3(0, 0, .14f), new Vector3(.038f, .008f, .19f), metal);
        }
        else BuildCompactGun(code == "PISTOL");
        foreach (var collider in held.GetComponentsInChildren<Collider>(true)) { collider.enabled = false; Destroy(collider); }
        foreach (var r in held.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = firstPerson ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
    }
    void BuildCompactGun(bool pistol)
    {
        Part("Receiver", new Vector3(0, .065f, .08f), new Vector3(.06f, .065f, pistol ? .20f : .32f), metal);
        Part("Grip", new Vector3(0, -.005f, 0), new Vector3(.045f, .13f, .065f), grip);
        Part("Barrel", new Vector3(0, .065f, pistol ? .20f : .32f), new Vector3(.025f, .025f, .09f), metal);
        if (!pistol)
        {
            Part("Stock", new Vector3(0, .025f, -.16f), new Vector3(.05f, .075f, .18f), grip);
            Part("Magazine", new Vector3(0, -.06f, .13f), new Vector3(.035f, .18f, .055f), metal);
        }
    }
    void Part(string name, Vector3 position, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name; part.transform.SetParent(held.transform, false);
        part.transform.localPosition = position; part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
    }
    void OnDestroy()
    {
        if (held != null) Destroy(held);
        if (metal != null) Destroy(metal);
        if (grip != null) Destroy(grip);
    }
}
