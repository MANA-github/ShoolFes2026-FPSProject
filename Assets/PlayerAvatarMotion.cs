using System.Collections.Generic;
using UnityEngine;

// Visual-only motion for the supplied VRoid skeleton; never moves the player hitbox.
[DefaultExecutionOrder(100)]
public sealed class PlayerAvatarMotion : MonoBehaviour
{
    sealed class Bone
    {
        public Transform transform;
        public Quaternion rest, frame;
        public Bone(Transform bone, Transform visual)
        {
            transform = bone;
            rest = bone.localRotation;
            frame = Quaternion.Inverse(bone.parent.rotation) * visual.rotation;
        }
        public void Pose(Quaternion delta)
        {
            transform.localRotation = frame * delta * Quaternion.Inverse(frame) * rest;
        }
    }

    readonly Dictionary<string, Bone> bones = new Dictionary<string, Bone>();
    [SerializeField, HideInInspector] Transform player;
    [SerializeField, HideInInspector] Transform modelRoot;
    CharacterController controller;
    PlayerController movement;
    RemotePlayerView remote;
    Vector3 lastPosition, restPosition;
    Quaternion leftArmDown, rightArmDown;
    float speed, phase, crouch, air;
    [System.NonSerialized] bool ready;
    float knifeAttackStarted = -100;
    public bool KnifeAttacking => Time.unscaledTime - knifeAttackStarted < KnifeView.Duration;
    public void PlayKnifeAttack() { knifeAttackStarted = Time.unscaledTime; }

    public void Initialize(Transform owner, Transform model)
    {
        RestorePose();
        ready = false;
        bones.Clear();
        player = owner;
        modelRoot = model;
        if (owner == null || model == null)
        {
            enabled = false;
            return;
        }
        controller = owner.GetComponent<CharacterController>();
        movement = owner.GetComponent<PlayerController>();
        remote = owner.GetComponent<RemotePlayerView>();
        foreach (var bone in model.GetComponentsInChildren<Transform>(true))
            if (bone.name.StartsWith("J_Bip_")) bones[bone.name] = new Bone(bone, transform);
        // Prefer the exact transforms used by skinning if an imported model has duplicate node names.
        foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            skin.updateWhenOffscreen = true;
            foreach (var bone in skin.bones)
                if (bone != null && bone.name.StartsWith("J_Bip_")) bones[bone.name] = new Bone(bone, transform);
        }
        string[] required = { "J_Bip_C_Hips", "J_Bip_C_Spine", "J_Bip_L_UpperArm", "J_Bip_R_UpperArm",
            "J_Bip_L_LowerArm", "J_Bip_R_LowerArm", "J_Bip_L_UpperLeg", "J_Bip_R_UpperLeg",
            "J_Bip_L_LowerLeg", "J_Bip_R_LowerLeg" };
        foreach (var name in required)
            if (!bones.ContainsKey(name))
            {
                Debug.LogWarning("Avatar motion requires bone: " + name, this);
                enabled = false;
                return;
            }
        // This component owns the visual pose; no imported Animator may overwrite it.
        foreach (var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
        leftArmDown = ArmDown("L");
        rightArmDown = ArmDown("R");
        restPosition = transform.localPosition;
        lastPosition = player.position;
        ready = true;
        speed = phase = crouch = air = 0;
        enabled = true;
    }

    Quaternion ArmDown(string side)
    {
        if (!bones.TryGetValue("J_Bip_" + side + "_UpperArm", out var upperBone)
            || !bones.TryGetValue("J_Bip_" + side + "_LowerArm", out var lowerBone)
            || upperBone.transform == null || lowerBone.transform == null) return Quaternion.identity;
        var upper = upperBone.transform;
        var lower = lowerBone.transform;
        Vector3 direction = transform.InverseTransformDirection(lower.position - upper.position).normalized;
        return Quaternion.FromToRotation(direction, new Vector3(side == "L" ? .12f : -.12f, -1, 0).normalized);
    }

    void OnEnable()
    {
        // Unity hot reload restores object references, but not Dictionary contents.
        // Rebuild the runtime cache instead of trusting a restored ready flag.
        if (!ready && player != null && modelRoot != null) Initialize(player, modelRoot);
        if (player != null) lastPosition = player.position;
        speed = phase = crouch = air = 0;
    }

    void LateUpdate() { AdvanceMotion(Time.deltaTime); }

    // Explicit timestep permits deterministic checks on the actual imported skinned mesh.
    public void AdvanceMotion(float dt)
    {
        if (!ready || player == null || dt <= 0) return;
        Vector3 delta = player.position - lastPosition;
        lastPosition = player.position;
        // Respawn / server corrections must not become a huge step or a jump.
        bool teleported = delta.sqrMagnitude > 4f;
        Vector3 velocity = teleported ? Vector3.zero : remote != null ? remote.MotionVelocity : delta / dt;
        float horizontal = new Vector2(velocity.x, velocity.z).magnitude;
        float blend = 1 - Mathf.Exp(-12 * dt);
        speed = Mathf.Lerp(teleported ? 0 : speed, Mathf.Min(horizontal, 12), blend);
        bool airborne = controller != null && controller.enabled ? !controller.isGrounded
            : Mathf.Abs(velocity.y) > 1.5f && !HasGroundBelow();
        air = Mathf.Lerp(teleported ? 0 : air, !teleported && airborne ? 1 : 0, blend);
        // Crouch input is local only; the existing network protocol has no crouch flag.
        crouch = airborne ? 0 : Mathf.Lerp(crouch, movement != null && movement.IsCrouching ? 1 : 0, blend);
        float moving = Mathf.Clamp01(speed / 1.2f) * (1 - air);
        float run = Mathf.InverseLerp(5, 8, speed);
        phase = Mathf.Repeat(phase + dt * Mathf.Lerp(7, 12, run) * Mathf.Clamp01(speed / 2), Mathf.PI * 2);
        float wave = Mathf.Sin(phase);
        Vector3 localVelocity = player.InverseTransformDirection(velocity);
        float forward = speed > .2f ? Mathf.Clamp(localVelocity.z / Mathf.Max(horizontal, .01f), -1, 1) : 0;
        float strafe = speed > .2f ? Mathf.Clamp(localVelocity.x / Mathf.Max(horizontal, .01f), -1, 1) : 0;
        float stride = Mathf.Lerp(32, 46, run) * moving;
        float breath = Mathf.Sin(Time.time * 2) * (1 - moving);

        Pose("C_Spine", 7 * crouch + 4 * run * moving + breath, 0, -strafe * moving * 3);
        Pose("C_Chest", -2 * breath, 0, 0);
        Pose("L_UpperLeg", wave * stride * forward - 35 * crouch - 22 * air, 0, -wave * stride * strafe * .5f);
        Pose("R_UpperLeg", -wave * stride * forward - 35 * crouch - 12 * air, 0, wave * stride * strafe * .5f);
        Pose("L_LowerLeg", Mathf.Max(0, -wave) * stride * 1.3f + 65 * crouch + 40 * air, 0, 0);
        Pose("R_LowerLeg", Mathf.Max(0, wave) * stride * 1.3f + 65 * crouch + 30 * air, 0, 0);
        Pose("L_Foot", -25 * crouch - 12 * air, 0, 0);
        Pose("R_Foot", -25 * crouch - 12 * air, 0, 0);
        Pose("L_UpperArm", Quaternion.Euler(-wave * moving * 20 - 15 * air, 0, 0) * leftArmDown);
        Pose("R_UpperArm", Quaternion.Euler(wave * moving * 20 - 15 * air, 0, 0) * rightArmDown);
        Pose("L_LowerArm", 0, -10 - 25 * run * moving, 0);
        Pose("R_LowerArm", 0, 10 + 25 * run * moving, 0);
        float attackAge = Time.unscaledTime - knifeAttackStarted;
        if (attackAge >= 0 && attackAge < KnifeView.Duration)
        {
            float cut = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.09f, .22f, attackAge));
            float weight = attackAge < .09f ? Mathf.SmoothStep(0, 1, attackAge / .09f)
                : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, KnifeView.Duration, attackAge));
            Pose("R_UpperArm", Quaternion.Euler(Mathf.Lerp(-105, -25, cut) * weight,
                Mathf.Lerp(-30, 45, cut) * weight, -20 * weight) * rightArmDown);
            Pose("R_LowerArm", -30 * weight, 10 + 40 * weight, 0);
            Pose("C_Spine", 7 * crouch + 8 * weight, Mathf.Lerp(-15, 20, cut) * weight, 0);
        }
        transform.localPosition = restPosition + Vector3.up * (-.18f * crouch + .012f * breath + .025f * Mathf.Abs(wave) * moving);
    }

    bool HasGroundBelow()
    {
        foreach (var hit in Physics.RaycastAll(player.position, Vector3.down, 1.25f, ~0, QueryTriggerInteraction.Ignore))
            if (!hit.collider.transform.IsChildOf(player) && hit.collider.GetComponentInParent<RemotePlayerView>() == null)
                return true;
        return false;
    }

    void Pose(string name, float x, float y, float z)
    {
        Pose(name, Quaternion.Euler(x, y, z));
    }

    void Pose(string name, Quaternion rotation)
    {
        if (bones.TryGetValue("J_Bip_" + name, out var bone) && bone.transform != null)
            bone.Pose(rotation);
    }

    void RestorePose()
    {
        if (!ready) return;
        foreach (var bone in bones.Values)
            if (bone.transform != null) bone.transform.localRotation = bone.rest;
        transform.localPosition = restPosition;
    }

    void OnDisable()
    {
        RestorePose();
        ready = false;
        knifeAttackStarted = -100;
    }
}
