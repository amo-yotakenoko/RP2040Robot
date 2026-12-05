using UnityEngine;

public class ArmTarget : MonoBehaviour
{

    [SerializeField] private Transform rightController;

    private void LateUpdate()
    {
        if (!rightController.gameObject.activeInHierarchy)
            return;

        transform.SetPositionAndRotation(rightController.position, rightController.rotation * Quaternion.Euler(90, 0, 0));
    }
}
