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
        if (!BattleIntro.ControlsEnabled) return;
        Vector2 input = FpsInput.Move;
        float x = input.x;
        float z = input.y;
        Vector3 move = transform.right * x + transform.forward * z;

        float currentSpeed = moveSpeed;

        if (FpsInput.SprintHeld)
        {
            currentSpeed = sprintSpeed;
        }

        if (FpsInput.CrouchHeld)
        {
            currentSpeed = squatSpeed;
        }

        if (controller.isGrounded)
        {
            if (velocity.y < 0)
            {
                velocity.y = -2f;
            }

            if (FpsInput.JumpPressed)
            {
                velocity.y = Mathf.Sqrt(jumpPower * -2f * gravity);
            }
        }

        velocity.y += gravity * Time.deltaTime;

        Vector3 finalMove = move * currentSpeed + velocity;
        controller.Move(finalMove * Time.deltaTime);


        
    }
}
