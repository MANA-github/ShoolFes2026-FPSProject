using UnityEngine;

public class MouseLook : MonoBehaviour
{
    public float mouseSensitivity = 100f;
    [Tooltip("Controller look speed in degrees per second")]
    public float controllerSensitivity = 180f;

    public float normalPosition = 0.7f;
    public float squatPosition = 0.3f;

    public Transform playerBody;
    private float xRotation = 0f;

    private float mouseX;
    private float mouseY;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        xRotation = 0f;
        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }

    void Update()
    {
        if (!BattleIntro.ControlsEnabled) return;
        if (Time.deltaTime == 0 || Time.frameCount < 3)
            return;


        float currentPosition = normalPosition;

        if (FpsInput.CrouchHeld)
        {
            currentPosition = squatPosition;
        }
 
        transform.localPosition = new Vector3(
            transform.localPosition.x,
            currentPosition,
            transform.localPosition.z
        );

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
}