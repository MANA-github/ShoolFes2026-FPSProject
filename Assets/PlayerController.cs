using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float sprintSpeed = 8f;
    public float squatSpeed = 2f;

    public float jumpPower = 7f;
    public float gravity = -20f;

    private CharacterController controller;
    private Vector3 velocity;
    public Vector3 Velocity => velocity;

    void Start()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 move = transform.right * x + transform.forward * z;

        float currentSpeed = moveSpeed;

        if (Input.GetKey(KeyCode.LeftShift))
        {
            currentSpeed = sprintSpeed;
        }

        if (Input.GetKey(KeyCode.LeftControl))
        {
            currentSpeed = squatSpeed;
        }

        if (controller.isGrounded)
        {
            if (velocity.y < 0)
            {
                velocity.y = -2f;
            }

            if (Input.GetButtonDown("Jump"))
            {
                velocity.y = Mathf.Sqrt(jumpPower * -2f * gravity);
            }
        }

        velocity.y += gravity * Time.deltaTime;

        Vector3 finalMove = move * currentSpeed + velocity;
        controller.Move(finalMove * Time.deltaTime);

        Debug.Log($"Player Y: {transform.position.y:F2} | Velocity Y: {velocity.y:F2} | Grounded: {controller.isGrounded}");
        
    }
}
