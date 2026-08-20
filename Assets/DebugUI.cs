using UnityEngine;
using TMPro;

public class DebugUI : MonoBehaviour
{
    public CharacterController controller;
    public TextMeshProUGUI debugText;

    void Update()
    {
        if (controller == null || debugText == null)
        {
            return;
        }

        Vector3 position = controller.transform.position;
        Vector3 velocity = controller.velocity;

        // 水平方向の速度だけ取得
        Vector3 horizontalVelocity =
            new Vector3(velocity.x, 0f, velocity.z);

        float speed = horizontalVelocity.magnitude;

        debugText.text =
            "FPS DEBUG\n" +
            "\n" +
            $"Position:\n" + 
            $"\tX {position.x:F2}\n" + 
            $"\tY {position.y:F2}\n" + 
            $"\tZ {position.z:F2}\n" +
            $"Velocity:\n" + 
            $"\tX {velocity.x:F2}\n" + 
            $"\tY {velocity.y:F2}\n" + 
            $"\tZ {velocity.z:F2}\n" +
            $"Speed: {speed:F2}\n" +
            $"Grounded: {controller.isGrounded}";
    }
}