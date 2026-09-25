using UnityEngine;
using UnityEngine.InputSystem;

// Read named controls so USB/Bluetooth DualSense layouts use the package's mappings.
// Keyboard and mouse remain available, without legacy joystick axes double-counting input.
public static class FpsInput
{
    public static Gamepad Pad => Application.isPlaying && !Application.isFocused ? null : Gamepad.current;
    public static bool HasGamepad => Pad != null;
    public static Vector2 Move
    {
        get
        {
            var keyboard = new Vector2(
                (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0)
                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
                (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0)
                - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
            return Vector2.ClampMagnitude(keyboard + (Pad?.leftStick.ReadValue() ?? Vector2.zero), 1);
        }
    }
    public static Vector2 Look => Pad?.rightStick.ReadValue() ?? Vector2.zero;
    public static bool SprintHeld => Input.GetKey(KeyCode.LeftShift) || (Pad?.leftStickButton.isPressed ?? false);
    public static bool CrouchHeld => Input.GetKey(KeyCode.LeftControl) || (Pad?.buttonEast.isPressed ?? false);
    public static bool JumpPressed => Input.GetKeyDown(KeyCode.Space) || (Pad?.buttonSouth.wasPressedThisFrame ?? false);
    public static bool AimHeld => Input.GetMouseButton(1) || (Pad?.leftTrigger.isPressed ?? false);
    public static bool FireHeld => Input.GetMouseButton(0) || (Pad?.rightTrigger.isPressed ?? false);
    public static bool FirePressed => Input.GetMouseButtonDown(0) || (Pad?.rightTrigger.wasPressedThisFrame ?? false);
    public static bool ReloadPressed => Input.GetKeyDown(KeyCode.R) || (Pad?.buttonWest.wasPressedThisFrame ?? false);
    public static bool NextWeaponPressed => (Pad?.buttonNorth.wasPressedThisFrame ?? false) || (Pad?.rightShoulder.wasPressedThisFrame ?? false);
    public static bool PreviousWeaponPressed => Pad?.leftShoulder.wasPressedThisFrame ?? false;
    public static bool KnifePressed => Pad?.rightStickButton.wasPressedThisFrame ?? false;
    public static bool ContinueHeld => Input.GetMouseButton(0) || Input.GetKey(KeyCode.Return) || (Pad?.buttonSouth.isPressed ?? false);
    public static bool ContinuePressed => Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return) || (Pad?.buttonSouth.wasPressedThisFrame ?? false);
    public static bool LeaveTestPressed => Input.GetKeyDown(KeyCode.Escape) || (Pad?.startButton.wasPressedThisFrame ?? false);
    public static bool RefillTestPressed => Input.GetKeyDown(KeyCode.F) || (Pad?.dpad.left.wasPressedThisFrame ?? false);
    public static bool IncreaseSpeedPressed => Input.GetKeyDown(KeyCode.UpArrow) || (Pad?.dpad.up.wasPressedThisFrame ?? false);
    public static bool DecreaseSpeedPressed => Input.GetKeyDown(KeyCode.DownArrow) || (Pad?.dpad.down.wasPressedThisFrame ?? false);

    public static int RequestedWeapon(int selected)
    {
        if (NextWeaponPressed) selected = selected % 3 + 1;
        if (PreviousWeaponPressed) selected = (selected + 1) % 3 + 1;
        if (KnifePressed) selected = 3;
        if (Input.GetKeyDown(KeyCode.Alpha1)) selected = 1;
        if (Input.GetKeyDown(KeyCode.Alpha2)) selected = 2;
        if (Input.GetKeyDown(KeyCode.Alpha3)) selected = 3;
        return selected;
    }
}
