using UnityEngine;

public class ReticleController : MonoBehaviour
{
    [SerializeField] private GameObject reticle;

    void Start()
    {
        reticle.SetActive(false);
    }

    void Update()
    {
        bool isAiming = Input.GetMouseButton(1);

        reticle.SetActive(isAiming);
    }
}