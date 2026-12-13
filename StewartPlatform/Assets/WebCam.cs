using System.Collections;
using System.Collections.Generic;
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

    [Tooltip("Seconds between frozen snapshots.")]
    [Min(0.05f)]
    [SerializeField]
    private float snapshotInterval = 1f;

    [Tooltip("Maximum number of frozen snapshots kept in the scene.")]
    [Min(1)]
    [SerializeField]
    private int maxSnapshots = 30;

    private const string EyeOnlyShaderName = "RP2040Robot/OpenXR/Eye Only Unlit";
    private const string BaseMapId = "_BaseMap";
    private const string ColorId = "_Color";
    private const string VisibleEyeId = "_VisibleEye";
    private const string QueueOffsetId = "_QueueOffset";
    private const string ZTestId = "_ZTest";
    private const string ZWriteId = "_ZWrite";
    private const string CullId = "_Cull";
    private const string StencilRefId = "_StencilRef";
    private const float StencilRef = 1f;

    private const int BaseQueue = (int)RenderQueue.Geometry;

    private sealed class Snapshot
    {
        public GameObject gameObject;
        public Material material;
        public RenderTexture texture;
    }

    private readonly List<Snapshot> snapshots = new List<Snapshot>();

    private WebCamTexture webcam;
    private Material material;
    private Shader eyeOnlyShader;
    private MeshFilter sourceMeshFilter;
    private Coroutine captureCoroutine;
    private int snapshotCounter;

    private void Start()
    {
        Renderer targetRenderer = GetComponent<MeshRenderer>();
        eyeOnlyShader = Shader.Find(EyeOnlyShaderName);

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

        // Depth test against other shaders normally. Among Eye Only meshes the
        // stencil keeps the first drawn (highest priority) pixel, so the source
        // and the newest snapshots stay on top of older ones.
        material.SetFloat(ZWriteId, 1f);
        material.SetFloat(ZTestId, (float)CompareFunction.LessEqual);
        material.SetFloat(CullId, (float)CullMode.Back);
        material.SetFloat(StencilRefId, StencilRef);

        sourceMeshFilter = targetRenderer.GetComponent<MeshFilter>();
        if (sourceMeshFilter == null || sourceMeshFilter.sharedMesh == null)
        {
            Debug.LogError("MeshFilter with a mesh was not found.", this);
            Destroy(material);
            material = null;
            return;
        }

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

        material.SetTexture(BaseMapId, webcam);
        targetRenderer.material = material;
        targetRenderer.shadowCastingMode = ShadowCastingMode.Off;
        targetRenderer.receiveShadows = false;

        ApplyRenderOrder();

        captureCoroutine = StartCoroutine(CaptureLoop());
    }

    private IEnumerator CaptureLoop()
    {
        while (true)
        {
            // Wait until the webcam output is actually available.
            yield return new WaitUntil(() => webcam == null || webcam.width > 16);
            if (webcam == null)
                yield break;

            yield return new WaitForSeconds(snapshotInterval);
            if (webcam == null)
                yield break;

            CaptureSnapshot();
        }
    }

    private void CaptureSnapshot()
    {
        if (webcam.width <= 16 || webcam.height <= 16)
            return;

        int snapshotIndex = snapshotCounter++;

        RenderTexture texture = new RenderTexture(
            webcam.width, webcam.height, 0, RenderTextureFormat.ARGB32);
        texture.name = $"WebCamSnapshot_{snapshotIndex}";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.Create();
        Graphics.Blit(webcam, texture);

        Material snapshotMaterial = new Material(eyeOnlyShader);
        snapshotMaterial.SetTexture(BaseMapId, texture);
        snapshotMaterial.SetColor(ColorId, Color.white);
        snapshotMaterial.SetFloat(VisibleEyeId, (float)visibleEye);

        // Same stencil group as the source. Since snapshots are drawn newest
        // first, the stencil test rejects older ones wherever a newer one (or
        // the source) is already visible, regardless of their depth.
        snapshotMaterial.SetFloat(ZWriteId, 1f);
        snapshotMaterial.SetFloat(ZTestId, (float)CompareFunction.LessEqual);
        snapshotMaterial.SetFloat(CullId, (float)CullMode.Back);
        snapshotMaterial.SetFloat(StencilRefId, StencilRef);

        GameObject snapshotObject = new GameObject($"WebCamSnapshot_{snapshotIndex}");
        snapshotObject.transform.SetPositionAndRotation(
            transform.position, transform.rotation);
        snapshotObject.transform.localScale = transform.lossyScale;

        MeshFilter meshFilter = snapshotObject.AddComponent<MeshFilter>();
        meshFilter.sharedMesh = sourceMeshFilter.sharedMesh;

        MeshRenderer meshRenderer = snapshotObject.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = snapshotMaterial;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;

        snapshots.Add(new Snapshot
        {
            gameObject = snapshotObject,
            material = snapshotMaterial,
            texture = texture
        });

        while (snapshots.Count > maxSnapshots)
            DestroySnapshot(0);

        ApplyRenderOrder();
    }

    private void ApplyRenderOrder()
    {
        if (material == null)
            return;

        int baseQueue = BaseQueue + Mathf.RoundToInt(material.GetFloat(QueueOffsetId));
        int count = snapshots.Count;

        // The source and the newest snapshot are drawn first (highest
        // priority). The stencil then keeps that first pixel, so the newest
        // image always wins and the source always stays on top.
        material.renderQueue = baseQueue + 1;

        for (int i = 0; i < count; i++)
        {
            // i = 0 is the oldest snapshot, i = count - 1 is the newest.
            Snapshot snapshot = snapshots[i];
            if (snapshot.material != null)
                snapshot.material.renderQueue = baseQueue + 2 + (count - 1 - i);
        }
    }

    private void DestroySnapshot(int index)
    {
        Snapshot snapshot = snapshots[index];
        snapshots.RemoveAt(index);

        if (snapshot.gameObject != null)
            Destroy(snapshot.gameObject);

        if (snapshot.material != null)
            Destroy(snapshot.material);

        if (snapshot.texture != null)
        {
            snapshot.texture.Release();
            Destroy(snapshot.texture);
        }
    }

    private void ApplyVisibleEye()
    {
        if (material != null)
            material.SetFloat(VisibleEyeId, (float)visibleEye);

        foreach (Snapshot snapshot in snapshots)
        {
            if (snapshot.material != null)
                snapshot.material.SetFloat(VisibleEyeId, (float)visibleEye);
        }
    }

    private void OnValidate()
    {
        ApplyVisibleEye();
    }

    private void OnDestroy()
    {
        if (captureCoroutine != null)
            StopCoroutine(captureCoroutine);

        if (webcam != null)
            webcam.Stop();

        while (snapshots.Count > 0)
            DestroySnapshot(0);

        if (material != null)
            Destroy(material);
    }
}
