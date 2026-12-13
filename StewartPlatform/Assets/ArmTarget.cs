using UnityEngine;
using UnityEngine.XR;

public class ArmTarget : MonoBehaviour
{
    private Transform rightController;
    private InputDevice rightHandDevice;
    public Vector3 positionOffset;

    private void LateUpdate()
    {
        if (rightController == null)
        {
            GameObject controllerObject = GameObject.Find("Right Controller");
            if (controllerObject == null)
                return;

            rightController = controllerObject.transform;
        }

        if (!rightController.gameObject.activeInHierarchy)
            return;

        if (!rightHandDevice.isValid)
            rightHandDevice = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        if (!rightHandDevice.TryGetFeatureValue(CommonUsages.triggerButton, out bool pressed) || !pressed)
            return;


        transform.SetPositionAndRotation(rightController.position + rightController.TransformDirection(positionOffset), rightController.rotation * Quaternion.Euler(90, 0, 0));
    }
}
