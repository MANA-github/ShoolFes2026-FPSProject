using UnityEngine;

public class AimController : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform weaponHolder;
    [SerializeField] private Transform aimPoint;
    [SerializeField] private GameObject reticle;

    [Header("視野角")]
    [SerializeField] private float normalFov = 60f;
    [SerializeField] private float aimFov = 40f;

    [Header("移動速度")]
    [SerializeField] private float aimSpeed = 10f;

    private Vector3 hipPosition;
    private Quaternion hipRotation;

    public bool IsAiming { get; private set; }

    void Start()
    {
        if (weaponHolder != null)
        {
            hipPosition = weaponHolder.localPosition;
            hipRotation = weaponHolder.localRotation;
        }

        playerCamera.fieldOfView = normalFov;
        if (reticle != null) reticle.SetActive(false);
    }

    void Update()
    {
        if (!BattleIntro.ControlsEnabled) return;
        IsAiming = Input.GetMouseButton(1);

        UpdateFieldOfView();
        UpdateWeaponPosition();
        UpdateReticle();
    }

    void UpdateFieldOfView()
    {
        float targetFov = IsAiming ? aimFov : normalFov;

        playerCamera.fieldOfView = Mathf.Lerp(
            playerCamera.fieldOfView,
            targetFov,
            aimSpeed * Time.deltaTime
        );
    }

    void UpdateWeaponPosition()
    {
        if (weaponHolder == null || aimPoint == null) return;
        Vector3 targetPosition =
            IsAiming ? aimPoint.localPosition : hipPosition;

        Quaternion targetRotation =
            IsAiming ? aimPoint.localRotation : hipRotation;

        weaponHolder.localPosition = Vector3.Lerp(
            weaponHolder.localPosition,
            targetPosition,
            aimSpeed * Time.deltaTime
        );

        weaponHolder.localRotation = Quaternion.Slerp(
            weaponHolder.localRotation,
            targetRotation,
            aimSpeed * Time.deltaTime
        );
    }

    void UpdateReticle()
    {
        if (reticle != null) reticle.SetActive(IsAiming);
    }
}