# PS5 DualSense controls

Use Unity 2022.3.28f1. Input System 1.7.0 is included in the package manifest;
allow Unity to finish resolving packages and compiling scripts before playing or building.
Active Input Handling is already set to Both, preserving keyboard/mouse support.
Connect the controller to Windows, preferably by a data-capable USB cable for the first test.
Unity's DualSense HID layout also handles Bluetooth input; physical USB/Bluetooth operation
must be checked on the actual controller.

| Action | Controller |
| --- | --- |
| Move / look | Left / right stick |
| Sprint | Hold L3 |
| Crouch | Hold Circle |
| Jump | Cross |
| Fire / knife attack | R2 |
| Aim | Hold L2 |
| Reload | Square |
| Next weapon (main, pistol, knife) | Triangle or R1 |
| Previous weapon | L1 |
| Select knife | R3 |
| Navigate title/lobby | Left stick or D-pad |
| Confirm title/lobby/result | Cross |
| Leave offline test | Options |
| Offline test: refill all ammunition | D-pad left |
| Offline test: bullet speed +/-5 m/s | D-pad up/down |

Keyboard and mouse controls remain available. Result screens require a fresh press
after releasing Cross, Enter, or the mouse button held on entry.
Gameplay gamepad input is read only in the focused game window, so one controller
does not drive both clients during same-PC testing. Networking continues in the background.
Disconnecting the controller releases its movement/fire input; reconnecting is supported.

Adjust `Controller Sensitivity` on the camera's `MouseLook` component (default 180 degrees/s).
Stick deadzones use Input System's built-in stick processing. Aiming reduces stick look
speed to 60%. This change adds input support, not adaptive-trigger effects or vibration.

Verification uses a separate Unity project and virtual DualSense state events;
it does not replace an actual controller playtest.
