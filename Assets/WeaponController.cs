using UnityEngine;

public class WeaponController : MonoBehaviour
{
    public float range = 100f;
    public Camera playerCamera;
    public GameObject bulletHolePrefab;

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Shoot();
        }
    }

    void Shoot()
    {
        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        if (Physics.Raycast(ray, out RaycastHit hit, range))
        {
            Debug.Log("Hit: " + hit.collider.name);

            CreateBulletHole(hit);

            Health target = hit.collider.GetComponent<Health>();

            if (target != null)
            {
                target.TakeDamage(10);
            }
        }
    }

    void CreateBulletHole(RaycastHit hit)
    {
        GameObject bulletHole = Instantiate(
            bulletHolePrefab,
            hit.point,
            Quaternion.LookRotation(hit.normal)
        );

        bulletHole.transform.SetParent(hit.collider.transform);
    }
}