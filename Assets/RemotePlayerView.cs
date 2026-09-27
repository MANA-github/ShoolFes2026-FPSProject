using TMPro;
using UnityEngine;

// Visual-only opponent: no local camera, input controller, or locally mutable Health.
public class RemotePlayerView : MonoBehaviour
{
    public int PlayerId { get; private set; }
    private NetworkPlayerState state;
    public string EquippedWeapon => state != null ? state.Weapon : "M4";
    private Vector3 motionVelocity;
    private float lastStateTime;
    public Vector3 MotionVelocity => Time.unscaledTime - lastStateTime < .3f ? motionVelocity : Vector3.zero;
    private Camera localCamera;
    private TMP_Text label;
    private Material bodyMaterial;
    private Transform nameplate;

    public static RemotePlayerView Create(int id, NetworkPlayerState initial, Camera camera)
    {
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = $"RemotePlayer_{id}";
        body.transform.SetPositionAndRotation(initial.Position, Quaternion.Euler(0, initial.Yaw, 0));
        var remote = body.AddComponent<RemotePlayerView>();
        remote.PlayerId = id;
        remote.localCamera = camera;
        // Trigger avoids remote snapshots pushing the local CharacterController.
        body.GetComponent<Collider>().isTrigger = true;
        if (PlayerAvatar.Attach(body.transform, false) == null)
        {
            remote.bodyMaterial = body.GetComponent<Renderer>().material;
            remote.bodyMaterial.color = UdpNetworkClient.TeamForPlayer(id) == 1 ? new Color(0.2f, 0.65f, 1f) : new Color(1f, 0.35f, 0.2f);
    
            GameObject facing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            facing.name = "Facing";
            facing.transform.SetParent(body.transform, false);
            facing.transform.localPosition = new Vector3(0, 0.55f, 0.48f);
            facing.transform.localScale = new Vector3(0.3f, 0.15f, 0.2f);
            Destroy(facing.GetComponent<Collider>());
            facing.GetComponent<Renderer>().sharedMaterial = remote.bodyMaterial;
    
        }

        GameObject text = new GameObject("Player label", typeof(TextMeshPro));
        text.transform.SetParent(body.transform, false);
        text.transform.localPosition = new Vector3(0, 1.5f, 0);
        remote.nameplate = text.transform;
        remote.label = text.GetComponent<TextMeshPro>();
        remote.label.fontSize = 3;
        remote.label.color = UdpNetworkClient.TeamForPlayer(id) == 1 ? new Color(.2f, .65f, 1f) : new Color(1f, .35f, .2f);
        remote.label.alignment = TextAlignmentOptions.Center;
        remote.label.rectTransform.sizeDelta = new Vector2(4, 1);
        remote.SetState(initial);
        return remote;
    }

    public void SetState(NetworkPlayerState next)
    {
        if (state != null && next.Revision <= state.Revision) return;
        float now = Time.unscaledTime;
        if (state != null)
        {
            float interval = now - lastStateTime;
            Vector3 delta = next.Position - state.Position;
            if (delta.sqrMagnitude > 4f || !next.Alive || !state.Alive) motionVelocity = Vector3.zero;
            else if (interval > .001f) motionVelocity = Vector3.ClampMagnitude(delta / interval, 12);
        }
        else motionVelocity = Vector3.zero;
        lastStateTime = now;
        state = next;
        gameObject.SetActive(next.Alive);
        bool ally = UdpNetworkClient.Instance != null && UdpNetworkClient.Instance.LocalTeam == UdpNetworkClient.TeamForPlayer(PlayerId);
        string role = UdpNetworkClient.Instance != null && UdpNetworkClient.Instance.IsSpectating
            ? (UdpNetworkClient.TeamForPlayer(PlayerId) == 1 ? "BLUE" : "RED") : (ally ? "ALLY" : "ENEMY");
        label.text = $"{role} {PlayerId}\nHP {next.Hp}";
    }

    void Update()
    {
        if (state == null) return;
        float blend = 1f - Mathf.Exp(-20f * Time.deltaTime);
        transform.position = Vector3.Distance(transform.position, state.Position) > 5f
            ? state.Position : Vector3.Lerp(transform.position, state.Position, blend);
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, state.Yaw, 0), blend);
        if (localCamera != null) nameplate.rotation = localCamera.transform.rotation;
    }

    void OnDestroy() { if (bodyMaterial != null) Destroy(bodyMaterial); }
}
