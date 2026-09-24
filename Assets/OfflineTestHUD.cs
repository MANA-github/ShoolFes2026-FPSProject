using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Created only by the offline spawn path. All tuning is local to this scene.
public class OfflineTestHUD : MonoBehaviour
{
    private WeaponController weapon;
    private TMP_Text status;

    void Start()
    {
        weapon = GetComponentInChildren<WeaponController>();
        foreach (var renderer in GetComponents<Renderer>()) renderer.enabled = false;
        var canvas = MatchScreenUI.CreateCanvas(transform, "Offline test HUD", 20);
        status = MatchScreenUI.Text(canvas.transform, "", -430, 25);
        MatchScreenUI.Text(canvas.transform, "+", 0, 26);
        MatchScreenUI.Text(canvas.transform,
            "OFFLINE TEST | No time limit\n[1/2/3] Weapon   [R] Reload   [F] Refill ammo\n[Up/Down] Bullet speed +/-5   [Esc] Lobby", 410, 25);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            UdpNetworkClient.Instance?.PrepareForLobby();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("Lobby");
            return;
        }
        if (weapon == null || !BattleIntro.ControlsEnabled) return;
        if (Input.GetKeyDown(KeyCode.F)) weapon.RefillTestAmmo();
        if (Input.GetKeyDown(KeyCode.UpArrow)) weapon.AdjustTestSpeed(5f);
        if (Input.GetKeyDown(KeyCode.DownArrow)) weapon.AdjustTestSpeed(-5f);
        bool knife = weapon.TestWeapon == "KNIFE";
        status.text = knife ? "KNIFE | Melee" :
            $"{weapon.TestWeapon}  {weapon.TestAmmo} / {weapon.TestReserve}  |  Speed: {weapon.TestBulletSpeed:0.#} m/s"
            + (weapon.TestReloading ? "  RELOADING..." : "");
    }
}
