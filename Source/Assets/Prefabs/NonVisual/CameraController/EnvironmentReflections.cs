using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;



namespace CrazePath
{
    /// <summary>
    /// Captures a coherent local desktop environment without the avatar and blends completed cubemaps.
    /// Only renderers explicitly configured for reflections use the presentation probe.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CameraController))]
    public sealed class EnvironmentReflections : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Settings
        {
            public bool enabled = true;
            public int resolution = 256;
            public float intensity = 1.45f;
            public float refreshInterval = 0.4f;
            public float blendDuration = 0.15f;
            public float travelDistance = 0.5f;
            public float lightAngle = 5f;
            public float captureHeight = 3f;
            public float captureRadius = 60f;
            public LayerMask captureLayers = 769;
        }

        private Settings settings = new Settings();
        private int resolution => settings.resolution;
        private float intensity => settings.intensity;
        private float refreshInterval => settings.refreshInterval;
        private float blendDuration => settings.blendDuration;
        private float travelDistance => settings.travelDistance;
        private float lightAngle => settings.lightAngle;
        private float captureHeight => settings.captureHeight;
        private float captureRadius => settings.captureRadius;
        private LayerMask captureLayers => settings.captureLayers;

        private CameraController cameraController;
        private ReflectionProbe probe;
        private ReflectionProbe captureProbe;
        private Coroutine captureCoroutine;
        private RenderTexture readTexture;
        private RenderTexture workTexture;
        private RenderTexture blendTexture;
        private Transform capturedTarget;
        private Vector3 capturedPosition;
        private Vector3 capturedProbePosition;
        private Quaternion capturedLightRotation;
        private Vector3 pendingPosition;
        private Vector3 pendingProbePosition;
        private Quaternion pendingLightRotation;
        private float nextCaptureTime;
        private float blendStartTime;
        private int renderID = -1;
        private bool hasCapture;
        private bool isBlending;
        private bool isRequestingCapture;
        private Camera hiddenForCamera;
        private readonly List<Renderer> captureRenderers = new List<Renderer>(128);
        private readonly List<CaptureVisibility> hiddenRenderers = new List<CaptureVisibility>(128);

        private struct CaptureVisibility
        {
            public Renderer renderer;
            public bool forceRenderingOff;
        }



        public void Configure(Settings configuration)
        {
            enabled = false;
            settings = configuration;
            enabled = configuration.enabled;
        }

        #region Event Handlers
        private void OnCameraPreCull(Camera source)
        {
            // A skipped post-render callback must never hide the avatar from the next camera.
            RestoreCaptureVisibility();
            bool isProbeCamera = source.cameraType == CameraType.Reflection && captureProbe != null && (isRequestingCapture || renderID >= 0);
            if (!isProbeCamera)
                return;

            // Unity renders probe faces into an internal temporary 2D target, not workTexture.
            bool isOurCapture = source.targetTexture != null && source.targetTexture.width == resolution && source.targetTexture.height == resolution && (source.transform.position - pendingProbePosition).sqrMagnitude < 0.000001f;
            if (!isOurCapture)
                return;

            hiddenForCamera = source;
            foreach (Renderer renderer in captureRenderers)
            {
                if (renderer == null)
                    continue;
                hiddenRenderers.Add(new CaptureVisibility { renderer = renderer, forceRenderingOff = renderer.forceRenderingOff });
                renderer.forceRenderingOff = true;
            }
        }

        private void OnCameraPostRender(Camera source)
        {
            if (source == hiddenForCamera)
                RestoreCaptureVisibility();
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
            RestartCapture();
        }

        private void OnDisable()
        {
            Camera.onPreCull -= OnCameraPreCull;
            Camera.onPostRender -= OnCameraPostRender;
            StopCapture();
        }

        #endregion

        private IEnumerator CaptureCoroutine()
        {
            while (true)
            {
                yield return null;
                RestoreCaptureVisibility();
                VisualEnvironmentContext context = VisualEnvironmentController.Current;
                if (context == null || context.IsReleased || context.Target == null)
                {
                    if (probe != null || captureProbe != null)
                        ClearProbe();
                    continue;
                }
                Transform target = context.Target;
                if (probe != null && capturedTarget != target)
                    ClearProbe();

                if (probe == null)
                {
                    readTexture = CreateCubemap("Environment Reflection Read", 16);
                    workTexture = CreateCubemap("Environment Reflection Work", 16);
                    blendTexture = CreateCubemap("Environment Reflection Blend", 0);

                    var probeObject = new GameObject("Local Environment Reflection") { hideFlags = HideFlags.DontSave };
                    probe = probeObject.AddComponent<ReflectionProbe>();
                    probe.enabled = false;
                    probe.mode = ReflectionProbeMode.Custom;
                    probe.hdr = true;
                    probe.resolution = resolution;
                    probe.intensity = intensity;
                    probe.size = Vector3.one * (captureRadius * 2f);
                    probe.blendDistance = 5f;
                    probe.boxProjection = true;
                    probe.importance = 100;

                    var captureObject = new GameObject("Local Environment Reflection Capture") { hideFlags = HideFlags.DontSave };
                    captureProbe = captureObject.AddComponent<ReflectionProbe>();
                    captureProbe.enabled = false;
                    captureProbe.mode = ReflectionProbeMode.Realtime;
                    captureProbe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                    captureProbe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
                    captureProbe.resolution = resolution;
                    captureProbe.hdr = true;
                    captureProbe.clearFlags = ReflectionProbeClearFlags.SolidColor;
                    captureProbe.cullingMask = captureLayers;
                    captureProbe.nearClipPlane = 0.3f;
                    captureProbe.farClipPlane = captureRadius;
                    captureProbe.shadowDistance = 0f;
                    captureProbe.intensity = 0f;
                    captureProbe.importance = 0;
                    captureProbe.blendDistance = 0f;
                    captureProbe.size = Vector3.one * 0.01f;
                    captureProbe.enabled = true;
                    capturedTarget = target;
                }

                if (renderID >= 0)
                {
                    if (!captureProbe.IsFinishedRendering(renderID))
                        continue;

                    renderID = -1;
                    if (!hasCapture)
                    {
                        PublishCapture();
                    }
                    else
                    {
                        isBlending = true;
                        blendStartTime = Time.realtimeSinceStartup;
                    }
                }

                probe.intensity = intensity;
                if (isBlending)
                {
                    float progress = Mathf.Clamp01((Time.realtimeSinceStartup - blendStartTime) / Mathf.Max(0.01f, blendDuration));
                    float blend = Mathf.SmoothStep(0f, 1f, progress);
                    bool hasBlend = ReflectionProbe.BlendCubemap(readTexture, workTexture, blend, blendTexture);
                    if (hasBlend)
                    {
                        probe.customBakedTexture = blendTexture;
                        probe.transform.position = Vector3.Lerp(capturedProbePosition, pendingProbePosition, blend);
                        if (progress >= 1f)
                            PublishCapture();
                    }
                    else
                    {
                        PublishCapture();
                    }
                    continue;
                }

                Quaternion lightRotation = LightController.Instance.transform.rotation;
                bool hasTravelled = (target.position - capturedPosition).sqrMagnitude >= travelDistance * travelDistance;
                bool hasTurned = Quaternion.Angle(lightRotation, capturedLightRotation) >= lightAngle;
                bool shouldCapture = Time.realtimeSinceStartup >= nextCaptureTime && (!hasCapture || hasTravelled || hasTurned);
                if (!shouldCapture)
                    continue;

                pendingPosition = target.position;
                pendingProbePosition = pendingPosition + Vector3.up * captureHeight;
                pendingLightRotation = lightRotation;
                captureProbe.transform.position = pendingProbePosition;
                captureProbe.backgroundColor = RenderSettings.ambientLight;
                // Refresh once per capture so pooling, equipped visuals and avatar changes cannot leave a stale list.
                captureRenderers.Clear();
                Transform exclusionRoot = context.ReflectionExclusion;
                if (exclusionRoot != null)
                    exclusionRoot.GetComponentsInChildren(true, captureRenderers);
                isRequestingCapture = true;
                try
                {
                    renderID = captureProbe.RenderProbe(workTexture);
                }
                finally
                {
                    isRequestingCapture = false;
                    RestoreCaptureVisibility();
                }
                nextCaptureTime = Time.realtimeSinceStartup + refreshInterval;
            }
        }

        private void PublishCapture()
        {
            RenderTexture previousTexture = readTexture;
            readTexture = workTexture;
            workTexture = previousTexture;
            capturedPosition = pendingPosition;
            capturedProbePosition = pendingProbePosition;
            capturedLightRotation = pendingLightRotation;
            probe.customBakedTexture = readTexture;
            probe.transform.position = capturedProbePosition;
            probe.enabled = true;
            hasCapture = true;
            isBlending = false;
        }

        private void RestartCapture()
        {
            StopCapture();
            if (isActiveAndEnabled && Application.isPlaying)
                captureCoroutine = StartCoroutine(CaptureCoroutine());
        }

        private void StopCapture()
        {
            if (captureCoroutine != null)
                StopCoroutine(captureCoroutine);
            captureCoroutine = null;
            ClearProbe();
        }

        private void ClearProbe()
        {
            RestoreCaptureVisibility();
            captureRenderers.Clear();
            isRequestingCapture = false;
            if (captureProbe != null)
            {
                captureProbe.enabled = false;
                Destroy(captureProbe.gameObject);
            }
            if (probe != null)
            {
                probe.enabled = false;
                probe.customBakedTexture = null;
                Destroy(probe.gameObject);
            }
            captureProbe = null;
            probe = null;
            ClearTexture(ref readTexture);
            ClearTexture(ref workTexture);
            ClearTexture(ref blendTexture);
            capturedTarget = null;
            capturedPosition = Vector3.zero;
            capturedProbePosition = Vector3.zero;
            capturedLightRotation = Quaternion.identity;
            pendingPosition = Vector3.zero;
            pendingProbePosition = Vector3.zero;
            pendingLightRotation = Quaternion.identity;
            nextCaptureTime = 0f;
            blendStartTime = 0f;
            renderID = -1;
            hasCapture = false;
            isBlending = false;
        }

        private RenderTexture CreateCubemap(string textureName, int depth)
        {
            var texture = new RenderTexture(resolution, resolution, depth, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
            {
                name = textureName,
                hideFlags = HideFlags.DontSave,
                dimension = TextureDimension.Cube,
                useMipMap = true,
                autoGenerateMips = false,
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.Create();
            return texture;
        }

        private void RestoreCaptureVisibility()
        {
            foreach (CaptureVisibility state in hiddenRenderers)
                if (state.renderer != null)
                    state.renderer.forceRenderingOff = state.forceRenderingOff;
            hiddenRenderers.Clear();
            hiddenForCamera = null;
        }

        private void ClearTexture(ref RenderTexture texture)
        {
            if (texture != null)
                Destroy(texture);
            texture = null;
        }
    }
}
