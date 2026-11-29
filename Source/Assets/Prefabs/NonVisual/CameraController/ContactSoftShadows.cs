using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;



namespace CrazePath
{
    /// <summary>
    /// Temporarily replaces the desktop directional shadow collector in supported menu and level views.
    /// Camera nesting restores the parent state; all graphics settings and globals are restored on release.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CameraController))]
    public sealed class ContactSoftShadows : MonoBehaviour
    {
        private const string CollectorResource = "Materials/Shaders/ContactSoftShadows";
        private static readonly int ParametersID = Shader.PropertyToID("_CrazePathSoftShadowParameters");
        private static readonly int ConfigID = Shader.PropertyToID("_CrazePathSoftShadowConfig");
        private static ContactSoftShadows owner;

        public bool IsActive { get { return owner == this && hasOverride; } }

        [System.Serializable]
        public sealed class Settings
        {
            public bool enabled = true;
            [Min(1f)] public float shadowDistance = 70f;
            [Range(0.1f, 20f)] public float sourceAngle = 7f;
            [Range(1f, 40f)] public float blockerSearchDistance = 16f;
            [Min(0f)] public float minimumPenumbra = 0.015f;
            [Min(0.01f)] public float maximumPenumbra = 1.2f;
            [Min(0.001f)] public float blockerBias = 0.025f;
            [Min(0f)] public float comparisonBias = 0.008f;
        }

        private Settings settings = new Settings();

        private CameraController cameraController;
        private Shader collector;
        private Shader previousCollector;
        private BuiltinShaderMode previousMode;
        private Vector4 previousParameters;
        private Vector4 previousConfig;
        private readonly List<CameraState> cameraStates = new List<CameraState>(8);
        private bool hasOverride;
        private float activeBlockerBias;
        private float activeComparisonBias;
        private float previousShadowDistance;

        private struct CameraState
        {
            public Camera camera;
            public Vector4 config;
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
            if (source == cameraController.Camera)
                Refresh();

            if (!IsActive)
                return;

            Vector4 config = Shader.GetGlobalVector(ConfigID);
            cameraStates.Add(new CameraState { camera = source, config = config });
            bool isWorldCamera = source == cameraController.Camera && source.cameraType == CameraType.Game && !source.stereoEnabled;
            config = new Vector4(isWorldCamera ? 1f : 0f, QualitySettings.shadowCascades, activeBlockerBias, activeComparisonBias);
            Shader.SetGlobalVector(ConfigID, config);
        }

        private void OnCameraPostRender(Camera source)
        {
            if (!IsActive)
                return;

            for (int i = cameraStates.Count - 1; i >= 0; --i)
            {
                CameraState state = cameraStates[i];
                if (state.camera != source)
                    continue;

                Shader.SetGlobalVector(ConfigID, state.config);
                cameraStates.RemoveRange(i, cameraStates.Count - i);
                break;
            }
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
            ReleaseOverride();
        }

        private void OnApplicationQuit()
        {
            ReleaseOverride();
        }

        private void LateUpdate()
        {
            Refresh();
        }

        #endregion

        private void Refresh()
        {
            VisualEnvironmentContext context = VisualEnvironmentController.Current;
            LightController lightController = LightController.Instance;
            bool isWorldReady = context != null && !context.IsReleased;
            bool isSupported = Application.isPlaying && GraphicsSettings.currentRenderPipeline == null && SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D11 && SystemInfo.graphicsShaderLevel >= 40 && SystemInfo.supportsShadows;
            bool hasSupportedCascades = QualitySettings.shadowCascades == 0 || QualitySettings.shadowCascades == 1 || QualitySettings.shadowCascades == 4;
            bool hasSoftDirectional = lightController != null && lightController.Light != null && lightController.Light.enabled && lightController.Light.type == LightType.Directional && lightController.Light.shadows == LightShadows.Soft && QualitySettings.shadows == ShadowQuality.All;
            if (!isWorldReady || !isSupported || !hasSupportedCascades || !hasSoftDirectional)
            {
                ReleaseOverride();
                return;
            }

            if (collector == null)
                collector = Resources.Load<Shader>(CollectorResource);

            if (collector == null || !collector.isSupported || (owner != null && owner != this))
                return;

            if (!hasOverride)
            {
                previousShadowDistance = QualitySettings.shadowDistance;
                previousMode = GraphicsSettings.GetShaderMode(BuiltinShaderType.ScreenSpaceShadows);
                previousCollector = GraphicsSettings.GetCustomShader(BuiltinShaderType.ScreenSpaceShadows);
                previousParameters = Shader.GetGlobalVector(ParametersID);
                previousConfig = Shader.GetGlobalVector(ConfigID);
                owner = this;
                hasOverride = true;
                GraphicsSettings.SetCustomShader(BuiltinShaderType.ScreenSpaceShadows, collector);
                GraphicsSettings.SetShaderMode(BuiltinShaderType.ScreenSpaceShadows, BuiltinShaderMode.UseCustom);
            }

            if (GraphicsSettings.GetShaderMode(BuiltinShaderType.ScreenSpaceShadows) != BuiltinShaderMode.UseCustom || GraphicsSettings.GetCustomShader(BuiltinShaderType.ScreenSpaceShadows) != collector)
            {
                ReleaseOverride();
                return;
            }

            QualitySettings.shadowDistance = settings.shadowDistance;
            activeBlockerBias = settings.blockerBias;
            activeComparisonBias = settings.comparisonBias;
            Vector4 parameters = new Vector4(Mathf.Tan(settings.sourceAngle * Mathf.Deg2Rad * 0.5f), settings.blockerSearchDistance, settings.minimumPenumbra, settings.maximumPenumbra);
            Shader.SetGlobalVector(ParametersID, parameters);
        }

        private void ReleaseOverride()
        {
            if (!hasOverride)
                return;

            if (owner == this)
            {
                bool stillOwnsCollector = GraphicsSettings.GetShaderMode(BuiltinShaderType.ScreenSpaceShadows) == BuiltinShaderMode.UseCustom && GraphicsSettings.GetCustomShader(BuiltinShaderType.ScreenSpaceShadows) == collector;
                if (stillOwnsCollector)
                {
                    GraphicsSettings.SetCustomShader(BuiltinShaderType.ScreenSpaceShadows, previousCollector);
                    GraphicsSettings.SetShaderMode(BuiltinShaderType.ScreenSpaceShadows, previousMode);
                }

                QualitySettings.shadowDistance = previousShadowDistance;
                Shader.SetGlobalVector(ParametersID, previousParameters);
                Shader.SetGlobalVector(ConfigID, previousConfig);
                owner = null;
            }

            cameraStates.Clear();
            hasOverride = false;
        }
    }
}
