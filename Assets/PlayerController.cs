using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float sprintSpeed = 8f;
    public float squatSpeed = 2f;

    public float jumpPower = 7f;
    public float gravity = -20f;

    private CharacterController controller;
    private WeaponController weapon;
    private Vector3 velocity;
    public Vector3 Velocity => velocity;
    public bool IsCrouching { get; private set; }
    private bool gamepadSprint;
    private int sprintDeviceId = -1;

    void ResetMovementState()
    {
        gamepadSprint = false;
        sprintDeviceId = -1;
        IsCrouching = false;
    }

    void OnDisable() => ResetMovementState();
    void OnApplicationFocus(bool focused)
    {
        if (!focused) ResetMovementState();
    }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        weapon = GetComponentInChildren<WeaponController>();
    }

    void Update()
    {
        var network = UdpNetworkClient.Instance;
        if (!BattleIntro.ControlsEnabled || !Application.isFocused
            || (network != null && !network.IsOfflineTest && network.LocalHp <= 0))
        {
            ResetMovementState();
            return;
        }
        var pad = FpsInput.Pad;
        int deviceId = pad != null ? pad.deviceId : -1;
        if (deviceId != sprintDeviceId) gamepadSprint = false;
        sprintDeviceId = deviceId;
        // ReadValue already applies the Input System stick deadzone. A small margin
        // makes returning to neutral reliable even with minor stick drift.
        if (pad == null || pad.leftStick.ReadValue().sqrMagnitude <= .01f)
            gamepadSprint = false;
        else if (pad.leftStickButton.wasPressedThisFrame)
            gamepadSprint = true;

        Vector2 input = FpsInput.Move;
        float x = input.x;
        float z = input.y;
        Vector3 move = transform.right * x + transform.forward * z;

        float currentSpeed = moveSpeed;

        if (Input.GetKey(KeyCode.LeftShift) || gamepadSprint)
        {
            currentSpeed = sprintSpeed;
        }

        bool jumping = controller.isGrounded && FpsInput.JumpPressed;
        IsCrouching = controller.isGrounded && !jumping && FpsInput.CrouchHeld;
        if (IsCrouching)
        {
            currentSpeed = squatSpeed;
        }

        if (controller.isGrounded)
        {
            if (velocity.y < 0)
            {
                velocity.y = -2f;
            }

            if (jumping)
            {
                velocity.y = Mathf.Sqrt(jumpPower * -2f * gravity);
            }
        }

        velocity.y += gravity * Time.deltaTime;

        string equipped = network != null && !network.IsOfflineTest ? network.LocalWeapon
            : weapon != null ? weapon.TestWeapon : "M4";
        currentSpeed *= WeaponDefinitions.Get(equipped).MovementMultiplier;
        Vector3 finalMove = move * currentSpeed + velocity;
        controller.Move(finalMove * Time.deltaTime);
        // Move updates ground contact, including when walking off a ledge.
        if (!controller.isGrounded) IsCrouching = false;


        
    }
}
