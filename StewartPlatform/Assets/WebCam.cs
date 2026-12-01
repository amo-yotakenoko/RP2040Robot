using UnityEngine;
using UnityEngine.Rendering;

public class WebCam : MonoBehaviour
{
    public enum VisibleEye
    {
        Left = 0,
        Right = 1
    }

    [SerializeField]
    private VisibleEye visibleEye = VisibleEye.Left;

    [Min(0)]
    [SerializeField]
    private int webcamDeviceIndex = 0;

    private const string EyeOnlyShaderName = "RP2040Robot/OpenXR/Eye Only Unlit";

    private WebCamTexture webcam;
    private Material material;

    private void Start()
    {
        Renderer targetRenderer = GetComponent<MeshRenderer>();
        Shader eyeOnlyShader = Shader.Find(EyeOnlyShaderName);

        if (targetRenderer == null)
        {
            Debug.LogError("MeshRenderer was not found.", this);
            return;
        }

        if (eyeOnlyShader == null)
        {
            Debug.LogError($"Shader not found: {EyeOnlyShaderName}", this);
            return;
        }

        material = new Material(eyeOnlyShader);
        material.color = Color.white;
        ApplyVisibleEye();

        WebCamDevice[] devices = WebCamTexture.devices;
        if (devices.Length == 0)
        {
            Debug.LogError("No webcam was found.", this);
            Destroy(material);
            material = null;
            return;
        }

        if (webcamDeviceIndex < 0 || webcamDeviceIndex >= devices.Length)
        {
            Debug.LogError(
                $"Webcam index {webcamDeviceIndex} is out of range. " +
                $"Available webcam count: {devices.Length}.", this);
            Destroy(material);
            material = null;
            return;
        }

        webcam = new WebCamTexture(devices[webcamDeviceIndex].name);
        webcam.Play();

        material.SetTexture("_BaseMap", webcam);
        targetRenderer.material = material;
        targetRenderer.shadowCastingMode = ShadowCastingMode.Off;
        targetRenderer.receiveShadows = false;
    }

    private void ApplyVisibleEye()
    {
        if (material != null)
            material.SetFloat("_VisibleEye", (float)visibleEye);
    }

    private void OnValidate()
    {
        ApplyVisibleEye();
    }

    private void OnDestroy()
    {
        if (webcam != null)
            webcam.Stop();

        if (material != null)
            Destroy(material);
    }
}
