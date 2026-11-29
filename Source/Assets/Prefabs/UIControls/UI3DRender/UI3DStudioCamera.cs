using UnityEngine;
using UnityEngine.Rendering;



namespace CrazePath
{
    /// <summary>Renders a consistent transparent studio portrait and restores the world lighting after each camera.</summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class UI3DStudioCamera : MonoBehaviour
    {
        private static readonly int ReflectionAttenuationID = Shader.PropertyToID("_CrazePathReflectionAttenuation");
        private const string WindowShadowKeyword = "CRAZEPATH_WINDOW_SOFT_SHADOWS";
        private static UI3DStudioCamera activeStudio;

        [Header("Studio")]
        [Tooltip("Only enabled while this camera renders, so simultaneous UI portraits cannot add their lights together.")][SerializeField] private Light[] lights = System.Array.Empty<Light>();
        [Tooltip("Resolves HDR highlights and MSAA coverage into the transparent UI texture.")][SerializeField] private Material toneMapping;
        [SerializeField] private Color ambientSky = new(.32f, .38f, .46f);
        [SerializeField] private Color ambientEquator = new(.18f, .21f, .25f);
        [SerializeField] private Color ambientGround = new(.1f, .11f, .13f);

        private Camera studioCamera;
        private RenderTexture output;
        private SphericalHarmonicsL2 studioAmbient;
        private AmbientMode previousAmbientMode;
        private SphericalHarmonicsL2 previousAmbientProbe;
        private Color previousAmbientSky;
        private Color previousAmbientEquator;
        private Color previousAmbientGround;
        private float previousAmbientIntensity;
        private float previousReflectionAttenuation;
        private bool previousFog;
        private bool previousWindowShadows;
        private bool hasLightingOverride;



        #region Event Handlers
        private void OnCameraPreCull(Camera source)
        {
            // Also recover when a disabled/destroyed camera skipped its post-render callback.
            if (activeStudio != null && activeStudio.studioCamera != source) activeStudio.RestoreLighting();
            if (source != studioCamera) return;
            RestoreLighting();

            previousAmbientMode = RenderSettings.ambientMode;
            previousAmbientProbe = RenderSettings.ambientProbe;
            previousAmbientSky = RenderSettings.ambientSkyColor;
            previousAmbientEquator = RenderSettings.ambientEquatorColor;
            previousAmbientGround = RenderSettings.ambientGroundColor;
            previousAmbientIntensity = RenderSettings.ambientIntensity;
            previousFog = RenderSettings.fog;
            previousReflectionAttenuation = Shader.GetGlobalFloat(ReflectionAttenuationID);
            previousWindowShadows = Shader.IsKeywordEnabled(WindowShadowKeyword);
            hasLightingOverride = true;
            activeStudio = this;

            RenderSettings.ambientMode = AmbientMode.Custom;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.ambientProbe = studioAmbient;
            RenderSettings.fog = false;
            Shader.SetGlobalFloat(ReflectionAttenuationID, 0f);
            Shader.DisableKeyword(WindowShadowKeyword);
            foreach (var light in lights) light.enabled = true;
        }

        private void OnCameraPostRender(Camera source)
        {
            if (source != studioCamera) return;
            RenderTexture previous = RenderTexture.active;
            try
            {
                if (output != null) Graphics.Blit(studioCamera.targetTexture, output, toneMapping);
            }
            finally
            {
                RenderTexture.active = previous;
                RestoreLighting();
            }
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            studioCamera = GetComponent<Camera>();
            studioAmbient = new SphericalHarmonicsL2();
            studioAmbient.AddAmbientLight(ambientEquator);
            studioAmbient.AddDirectionalLight(Vector3.up, ambientSky, .55f);
            studioAmbient.AddDirectionalLight(Vector3.down, ambientGround, .3f);
            foreach (var light in lights) light.enabled = false;
            Camera.onPreCull -= OnCameraPreCull;
            Camera.onPostRender -= OnCameraPostRender;
            Camera.onPreCull += OnCameraPreCull;
            Camera.onPostRender += OnCameraPostRender;
        }

        private void OnDisable()
        {
            Camera.onPreCull -= OnCameraPreCull;
            Camera.onPostRender -= OnCameraPostRender;
            RestoreLighting();
        }

        private void OnDestroy() => OnDisable();
        #endregion

        #region Public Methods
        public void SetOutput(RenderTexture target) => output = target;
        #endregion

        private void RestoreLighting()
        {
            if (!hasLightingOverride) return;
            foreach (var light in lights)
                if (light != null) light.enabled = false;
            RenderSettings.ambientMode = previousAmbientMode;
            RenderSettings.ambientSkyColor = previousAmbientSky;
            RenderSettings.ambientEquatorColor = previousAmbientEquator;
            RenderSettings.ambientGroundColor = previousAmbientGround;
            RenderSettings.ambientIntensity = previousAmbientIntensity;
            RenderSettings.ambientProbe = previousAmbientProbe;
            RenderSettings.fog = previousFog;
            Shader.SetGlobalFloat(ReflectionAttenuationID, previousReflectionAttenuation);
            if (previousWindowShadows) Shader.EnableKeyword(WindowShadowKeyword);
            else Shader.DisableKeyword(WindowShadowKeyword);
            hasLightingOverride = false;
            if (activeStudio == this) activeStudio = null;
        }
    }
}
