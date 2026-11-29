using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    /// <summary>
    /// Renders visible mirror, window and wet ground planes from the actual world camera every frame.
    /// Coplanar faces share a capture, and all temporary cameras and textures belong to this component.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CameraController))]
    public sealed class PlanarReflections : MonoBehaviour
    {
        private int MaximumCaptures => Mathf.Clamp(settings.maximumCaptures, 1, 2);
        private static readonly int CaptureID = Shader.PropertyToID("_CrazePathPlanarCapture");
        private static bool isCapturing;

        [System.Serializable]
        public sealed class Settings
        {
            public bool enabled = true;
            [Range(1, 2)] public int maximumCaptures = 2;
            public float resolutionScale = 0.5f;
            public int maximumDimension = 1024;
            public float clipPlaneOffset = 0.02f;
            public LayerMask captureLayers = 769;
        }

        private Settings settings = new Settings();
        private float resolutionScale => settings.resolutionScale;
        private int maximumDimension => settings.maximumDimension;
        private float clipPlaneOffset => settings.clipPlaneOffset;
        private LayerMask captureLayers => settings.captureLayers;

        private CameraController cameraController;
        private readonly Plane[] frustumPlanes = new Plane[6];
        private readonly List<CapturePlane> planes = new List<CapturePlane>(32);
        private readonly List<VisibleSurface> visibleSurfaces = new List<VisibleSurface>(64);
        private readonly CaptureSlot[] slots = { new CaptureSlot(), new CaptureSlot() };
        private int captureVersion;
        private Camera probeCaptureCamera;
        private float previousProbeCapture;



        public void Configure(Settings configuration)
        {
            enabled = false;
            settings = configuration;
            enabled = configuration.enabled;
        }

        #region Event Handlers
        private void OnCameraPreCull(Camera source)
        {
            if (!isCapturing && source.cameraType == CameraType.Reflection)
            {
                previousProbeCapture = Shader.GetGlobalFloat(CaptureID);
                probeCaptureCamera = source;
                Shader.SetGlobalFloat(CaptureID, 1f);
                return;
            }

            if (isCapturing || source != cameraController.Camera)
                return;

            VisualEnvironmentContext context = VisualEnvironmentController.Current;
            if (context == null || context.IsReleased || context.Target == null)
            {
                ClearCaptures();
                return;
            }

            ++captureVersion;
            int usedSlots = 0;
            try
            {
                RefreshVisiblePlanes(source);
                while (usedSlots < MaximumCaptures)
                {
                    int bestIndex = -1;
                    for (int i = 0; i < planes.Count; ++i)
                    {
                        CapturePlane plane = planes[i];
                        if (!plane.selected && (bestIndex < 0 || plane.priority > planes[bestIndex].priority || (plane.priority == planes[bestIndex].priority && plane.score > planes[bestIndex].score)))
                            bestIndex = i;
                    }

                    if (bestIndex < 0)
                        break;

                    CapturePlane selectedPlane = planes[bestIndex];
                    selectedPlane.selected = true;
                    planes[bestIndex] = selectedPlane;
                    CaptureSlot slot = slots[usedSlots];
                    ++usedSlots;
                    Matrix4x4 viewProjection = RenderPlane(source, selectedPlane, slot);
                    Vector4 reflectionPlane = new Vector4(selectedPlane.normal.x, selectedPlane.normal.y, selectedPlane.normal.z, -Vector3.Dot(selectedPlane.normal, selectedPlane.point));
                    for (int i = 0; i < visibleSurfaces.Count; ++i)
                    {
                        VisibleSurface visible = visibleSurfaces[i];
                        if (visible.planeIndex == bestIndex)
                            visible.surface.SetReflection(slot.texture, viewProjection, reflectionPlane, captureVersion);
                    }
                }
            }
            finally
            {
                List<PlanarReflectionSurface> surfaces = PlanarReflectionSurface.ActiveSurfaces;
                for (int i = 0; i < surfaces.Count; ++i)
                {
                    PlanarReflectionSurface surface = surfaces[i];
                    if (surface != null && surface.CaptureVersion != captureVersion)
                        surface.ClearReflection();
                }
            }
        }

        private void OnCameraPostRender(Camera source)
        {
            if (source != probeCaptureCamera)
                return;

            Shader.SetGlobalFloat(CaptureID, previousProbeCapture);
            probeCaptureCamera = null;
        }
        #endregion

        #region MonoBehaviour Methods
        private void Awake()
        {
            cameraController = GetComponent<CameraController>();
        }

        private void OnEnable()
        {
            if (!Application.isPlaying)
                return;

            Camera.onPreCull += OnCameraPreCull;
            Camera.onPostRender += OnCameraPostRender;
        }

        private void OnDisable()
        {
            Camera.onPreCull -= OnCameraPreCull;
            Camera.onPostRender -= OnCameraPostRender;
            Shader.SetGlobalFloat(CaptureID, 0f);
            probeCaptureCamera = null;
            ClearCaptures();
        }

        #endregion

        private void RefreshVisiblePlanes(Camera source)
        {
            planes.Clear();
            visibleSurfaces.Clear();
            GeometryUtility.CalculateFrustumPlanes(source, frustumPlanes);
            List<PlanarReflectionSurface> surfaces = PlanarReflectionSurface.ActiveSurfaces;
            Vector3 cameraPosition = source.transform.position;
            for (int i = 0; i < surfaces.Count; ++i)
            {
                PlanarReflectionSurface surface = surfaces[i];
                if (surface == null)
                    continue;

                Renderer renderer = surface.TargetRenderer;
                bool canRender = renderer != null && renderer.enabled && !renderer.forceRenderingOff && (source.cullingMask & (1 << renderer.gameObject.layer)) != 0;
                if (!canRender || !GeometryUtility.TestPlanesAABB(frustumPlanes, renderer.bounds))
                    continue;

                Vector3 point = surface.WorldPoint;
                Vector3 normal = surface.WorldNormal;
                if (Vector3.Dot(normal, cameraPosition - point) <= 0.001f)
                    continue;

                int planeIndex = -1;
                for (int j = 0; j < planes.Count; ++j)
                {
                    CapturePlane plane = planes[j];
                    if (Vector3.Dot(normal, plane.normal) > 0.999f && Mathf.Abs(Vector3.Dot(point - plane.point, plane.normal)) < 0.03f)
                    {
                        planeIndex = j;
                        break;
                    }
                }

                if (planeIndex < 0)
                {
                    planeIndex = planes.Count;
                    planes.Add(new CapturePlane { point = point, normal = normal, priority = surface.Priority });
                }
                CapturePlane matchedPlane = planes[planeIndex];
                matchedPlane.priority = Mathf.Max(matchedPlane.priority, surface.Priority);
                matchedPlane.filtered |= surface.RoughSurface;
                matchedPlane.score += renderer.bounds.extents.sqrMagnitude / Mathf.Max(0.01f, (renderer.bounds.center - cameraPosition).sqrMagnitude);
                planes[planeIndex] = matchedPlane;
                visibleSurfaces.Add(new VisibleSurface { surface = surface, planeIndex = planeIndex });
            }
        }

        private Matrix4x4 RenderPlane(Camera source, CapturePlane plane, CaptureSlot slot)
        {
            float scale = Mathf.Min(resolutionScale, (float)maximumDimension / Mathf.Max(source.pixelWidth, source.pixelHeight));
            int width = Mathf.Max(16, Mathf.RoundToInt(source.pixelWidth * scale));
            int height = Mathf.Max(16, Mathf.RoundToInt(source.pixelHeight * scale));
            if (slot.camera == null)
            {
                var cameraObject = new GameObject("Planar Reflection Camera") { hideFlags = HideFlags.HideAndDontSave };
                slot.camera = cameraObject.AddComponent<Camera>();
                slot.skybox = cameraObject.AddComponent<Skybox>();
                slot.camera.enabled = false;
            }
            if (slot.texture == null || slot.texture.width != width || slot.texture.height != height || slot.texture.useMipMap != plane.filtered)
            {
                if (slot.texture != null)
                {
                    slot.texture.Release();
                    Destroy(slot.texture);
                }
                slot.texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGBHalf)
                {
                    name = "Planar Reflection HDR",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = plane.filtered ? FilterMode.Trilinear : FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    useMipMap = plane.filtered,
                    autoGenerateMips = false,
                    antiAliasing = 1
                };
                slot.texture.Create();
            }

            Camera reflectionCamera = slot.camera;
            reflectionCamera.CopyFrom(source);
            reflectionCamera.enabled = false;
            reflectionCamera.cameraType = CameraType.Reflection;
            reflectionCamera.allowHDR = true;
            reflectionCamera.allowMSAA = false;
            reflectionCamera.useOcclusionCulling = false;
            reflectionCamera.depthTextureMode = DepthTextureMode.None;
            reflectionCamera.cullingMask = source.cullingMask & captureLayers.value;
            reflectionCamera.targetTexture = slot.texture;
            reflectionCamera.rect = new Rect(0f, 0f, 1f, 1f);
            reflectionCamera.aspect = source.aspect;
            if (reflectionCamera.clearFlags == CameraClearFlags.Depth || reflectionCamera.clearFlags == CameraClearFlags.Nothing)
                reflectionCamera.clearFlags = CameraClearFlags.SolidColor;
            Skybox sourceSkybox = source.GetComponent<Skybox>();
            slot.skybox.enabled = sourceSkybox != null && sourceSkybox.enabled && sourceSkybox.material != null;
            slot.skybox.material = slot.skybox.enabled ? sourceSkybox.material : null;

            Vector3 n = plane.normal;
            float d = -Vector3.Dot(n, plane.point);
            Matrix4x4 reflection = Matrix4x4.identity;
            reflection.m00 = 1f - 2f * n.x * n.x;
            reflection.m01 = -2f * n.x * n.y;
            reflection.m02 = -2f * n.x * n.z;
            reflection.m03 = -2f * d * n.x;
            reflection.m10 = -2f * n.y * n.x;
            reflection.m11 = 1f - 2f * n.y * n.y;
            reflection.m12 = -2f * n.y * n.z;
            reflection.m13 = -2f * d * n.y;
            reflection.m20 = -2f * n.z * n.x;
            reflection.m21 = -2f * n.z * n.y;
            reflection.m22 = 1f - 2f * n.z * n.z;
            reflection.m23 = -2f * d * n.z;

            Matrix4x4 reflectedView = source.worldToCameraMatrix * reflection;
            reflectionCamera.transform.SetPositionAndRotation(reflection.MultiplyPoint(source.transform.position), Quaternion.LookRotation(reflection.MultiplyVector(source.transform.forward), reflection.MultiplyVector(source.transform.up)));
            reflectionCamera.worldToCameraMatrix = reflectedView;
            Vector3 clipPosition = reflectedView.MultiplyPoint(plane.point + n * clipPlaneOffset);
            Vector3 clipNormal = reflectedView.MultiplyVector(n).normalized;
            Vector4 clipPlane = new Vector4(clipNormal.x, clipNormal.y, clipNormal.z, -Vector3.Dot(clipPosition, clipNormal));
            reflectionCamera.projectionMatrix = source.projectionMatrix;
            reflectionCamera.projectionMatrix = reflectionCamera.CalculateObliqueMatrix(clipPlane);
            Matrix4x4 viewProjection = GL.GetGPUProjectionMatrix(reflectionCamera.projectionMatrix, true) * reflectedView;

            bool previousCulling = GL.invertCulling;
            RenderTexture previousActive = RenderTexture.active;
            float previousCapture = Shader.GetGlobalFloat(CaptureID);
            isCapturing = true;
            try
            {
                Shader.SetGlobalFloat(CaptureID, 1f);
                GL.invertCulling = !previousCulling;
                reflectionCamera.Render();
                if (plane.filtered)
                    slot.texture.GenerateMips();
            }
            finally
            {
                GL.invertCulling = previousCulling;
                RenderTexture.active = previousActive;
                Shader.SetGlobalFloat(CaptureID, previousCapture);
                isCapturing = false;
            }
            return viewProjection;
        }

        private void ClearCaptures()
        {
            List<PlanarReflectionSurface> surfaces = PlanarReflectionSurface.ActiveSurfaces;
            for (int i = 0; i < surfaces.Count; ++i)
            {
                if (surfaces[i] != null)
                    surfaces[i].ClearReflection();
            }
            for (int i = 0; i < slots.Length; ++i)
                ReleaseSlot(slots[i]);
            planes.Clear();
            visibleSurfaces.Clear();
        }

        private void ReleaseSlot(CaptureSlot slot)
        {
            if (slot.camera != null)
            {
                slot.camera.targetTexture = null;
                Destroy(slot.camera.gameObject);
            }
            if (slot.texture != null)
            {
                slot.texture.Release();
                Destroy(slot.texture);
            }
            slot.camera = null;
            slot.skybox = null;
            slot.texture = null;
        }

        private struct CapturePlane
        {
            public Vector3 point;
            public Vector3 normal;
            public int priority;
            public float score;
            public bool selected;
            public bool filtered;
        }

        private struct VisibleSurface
        {
            public PlanarReflectionSurface surface;
            public int planeIndex;
        }

        private sealed class CaptureSlot
        {
            public Camera camera;
            public Skybox skybox;
            public RenderTexture texture;
        }
    }
}
