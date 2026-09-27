using UnityEngine;

public class MouseLook : MonoBehaviour
{
    public float mouseSensitivity = 100f;
    [Tooltip("Controller look speed in degrees per second")]
    public float controllerSensitivity = 180f;

    public float normalPosition = 0.7f;
    public float squatPosition = 0.3f;
    [Min(0.01f)] public float crouchSmoothTime = 0.12f;
    private float heightVelocity;
    private PlayerController movement;

    public Transform playerBody;
    private float xRotation = 0f;

    private float mouseX;
    private float mouseY;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        movement = playerBody != null ? playerBody.GetComponent<PlayerController>() : GetComponentInParent<PlayerController>();
        xRotation = 0f;
        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }

    void Update()
    {
        if (!BattleIntro.ControlsEnabled) return;
        if (Time.deltaTime == 0 || Time.frameCount < 3)
            return;


        mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        Vector2 stick = FpsInput.Look * controllerSensitivity * Time.deltaTime * (FpsInput.AimHeld ? .6f : 1f);
        mouseX += stick.x;
        mouseY += stick.y;
        xRotation -= mouseY;

        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        transform.localRotation =
            Quaternion.Euler(xRotation, 0f, 0f);

        playerBody.Rotate(Vector3.up * mouseX);
    }
    // Read the finalized movement state after PlayerController.Update, including
    // ground contact and jump input, so camera crouch cannot activate in mid-air.
    void LateUpdate()
    {
        if (Time.deltaTime <= 0f) return;
        float targetHeight = BattleIntro.ControlsEnabled && movement != null && movement.IsCrouching
            ? squatPosition : normalPosition;
        Vector3 position = transform.localPosition;
        position.y = Mathf.SmoothDamp(position.y, targetHeight, ref heightVelocity,
            Mathf.Max(0.01f, crouchSmoothTime), Mathf.Infinity, Time.deltaTime);
        transform.localPosition = position;
    }

    void OnDisable() { heightVelocity = 0f; }
}