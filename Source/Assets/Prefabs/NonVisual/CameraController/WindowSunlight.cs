using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;



namespace CrazePath
{
    /// <summary>
    /// Keeps pooled living-room window beams continuous through one shared camera callback.
    /// Each window owns its helper light; decorative source prefabs and menu previews stay unchanged.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WindowSunlight : VisualEnvironmentModule
    {
        private const int MaximumSoftShadowLights = 64;
        private const string SoftShadowKeyword = "CRAZEPATH_WINDOW_SOFT_SHADOWS";
        private static readonly int LightPositionsID = Shader.PropertyToID("_CrazePathWindowPositions");
        private static readonly int LightProjectionID = Shader.PropertyToID("_CrazePathWindowProjection");
        private static readonly int LightSoftnessID = Shader.PropertyToID("_CrazePathWindowSoftness");
        private static readonly int LightCountID = Shader.PropertyToID("_CrazePathWindowLightCount");
        private static readonly List<WindowSunlight> Windows = new List<WindowSunlight>(64);
        private static readonly Vector4[] LightPositions = new Vector4[MaximumSoftShadowLights];
        private static readonly Vector4[] LightProjection = new Vector4[MaximumSoftShadowLights];
        private static readonly Vector4[] LightSoftness = new Vector4[MaximumSoftShadowLights];
        private static readonly Vector4[] EmptyLightData = new Vector4[MaximumSoftShadowLights];
        private static Vector4[] previousPositions;
        private static Vector4[] previousProjection;
        private static Vector4[] previousSoftness;
        private static int previousLightCount;
        private static bool previousKeyword;
        private static bool hasShadowGlobals;
        private static int refreshedFrame = -1;

        [Header("Window projection")]
        [SerializeField] [Tooltip("Soft window opening mask, including the frame divisions. Its alpha controls the spotlight.")] private Texture2D cookie;
        [SerializeField] [Tooltip("Light origin in the gameplay decoration's local coordinates, just inside the window.")] private Vector3 localPosition = new Vector3(0f, 3.15f, 0.45f);
        [SerializeField] [Tooltip("Direction into the room, in the gameplay decoration's local coordinates.")] private Vector3 localDirection = new Vector3(0.28f, -0.6f, 1f);
        [SerializeField] [Range(20f, 110f)] [Tooltip("Angle of the projected window opening.")] private float spotAngle = 74f;
        [SerializeField] [Min(1f)] [Tooltip("World distance reached by sunlight when the decoration has unit scale.")] private float range = 12f;

        [Header("Light and shadows")]
        [SerializeField] [ColorUsage(false)] [Tooltip("Warm afternoon sunlight, balanced against the cooler room fill.")] private Color color = new Color(1f, 0.73f, 0.42f);
        [SerializeField] [Range(0f, 8f)] [Tooltip("Brightness of the local window beam.")] private float intensity = 3.2f;
        [SerializeField] [Range(0f, 1f)] [Tooltip("Strength of the soft shadows cast by furniture and the avatar.")] private float shadowStrength = 0.8f;
        [SerializeField] [Tooltip("World layers affected by the window light. UI and menu previews must be excluded.")] private LayerMask affectedLayers = 769;
        [SerializeField] [Range(0.05f, 2f)] [Tooltip("Seconds used to fade in the beam when its gameplay decoration becomes active.")] private float fadeDuration = 0.35f;

        [Header("Contact-hardening window shadows")]
        [SerializeField] [Range(0.05f, 1.5f)] [Tooltip("Physical radius of the window light source in world units. Shadows spread as they leave the caster.")] private float sourceRadius = 0.35f;
        [SerializeField] [Min(0.01f)] [Tooltip("Near clipping plane used to linearize the window's perspective shadow map.")] private float shadowNearPlane = 0.1f;
        [SerializeField] [Min(0f)] [Tooltip("Minimum world penumbra radius near contact. Native hardware filtering still covers the shadow texel.")] private float minimumPenumbra = 0.012f;
        [SerializeField] [Min(0.01f)] [Tooltip("Maximum world penumbra and blocker search radius. Limits the spread of distant shadows.")] private float maximumPenumbra = 1.2f;
        [SerializeField] [Min(0.001f)] [Tooltip("World separation required before a depth sample counts as a blocker.")] private float blockerBias = 0.025f;
        [SerializeField] [Min(0f)] [Tooltip("Receiver comparison bias in world units, additional to the light's caster bias.")] private float comparisonBias = 0.008f;

        private Light sunlight;
        private float visibility;



        #region Event Handlers
        private static void OnEnvironmentRelease()
        {
            ClearLights();
        }

        private static void OnCameraPreCull(Camera camera)
        {
            Camera activeCamera = VisualEnvironmentController.Current?.Camera;
            if (activeCamera == null || camera != activeCamera || refreshedFrame == Time.frameCount)
                return;

            refreshedFrame = Time.frameCount;
            VisualEnvironmentContext context = VisualEnvironmentController.Current;
            bool isWorldReady = context != null && context.IsActive && !context.IsReleased;
            if (!isWorldReady)
            {
                ClearLights();
                return;
            }

            for (int i = 0; i < Windows.Count; ++i)
                if (Windows[i].Context == context && (camera.cullingMask & (1 << Windows[i].gameObject.layer)) != 0)
                    Windows[i].RefreshLight();

            RefreshShadowGlobals();
        }
        #endregion

        #region MonoBehaviour Methods
        protected override void OnEnable()
        {
            base.OnEnable();
            if (!Application.isPlaying || Windows.Contains(this))
                return;

            if (Windows.Count == 0)
            {
                Camera.onPreCull += OnCameraPreCull;
                VisualEnvironmentController.OnReleasing += OnEnvironmentRelease;
            }
            Windows.Add(this);
        }

        protected override void OnDisable()
        {
            Windows.Remove(this);
            DisableLight();
            RefreshShadowGlobals();
            if (Windows.Count == 0)
            {
                Camera.onPreCull -= OnCameraPreCull;
                VisualEnvironmentController.OnReleasing -= OnEnvironmentRelease;
                refreshedFrame = -1;
            }
            base.OnDisable();
        }

        private void OnDestroy()
        {
            ClearLight();
        }

        private void OnApplicationQuit()
        {
            ClearLights();
        }

        private void OnValidate()
        {
            localDirection = localDirection.sqrMagnitude > 0.0001f ? localDirection.normalized : Vector3.forward;
            spotAngle = Mathf.Clamp(spotAngle, 20f, 110f);
            range = Mathf.Max(1f, range);
            fadeDuration = Mathf.Max(0.05f, fadeDuration);
            sourceRadius = Mathf.Clamp(sourceRadius, 0.05f, 1.5f);
            shadowNearPlane = Mathf.Max(0.01f, shadowNearPlane);
            minimumPenumbra = Mathf.Max(0f, minimumPenumbra);
            maximumPenumbra = Mathf.Max(minimumPenumbra, maximumPenumbra);
            blockerBias = Mathf.Max(0.001f, blockerBias);
            comparisonBias = Mathf.Max(0f, comparisonBias);
        }
        #endregion

        private void RefreshInfluence()
        {
            Vector3 origin = transform.TransformPoint(localPosition);
            Quaternion rotation = Quaternion.LookRotation(transform.TransformDirection(localDirection), transform.up);
            float worldRange = range * Mathf.Max(Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y)), Mathf.Abs(transform.lossyScale.z));

            if (sunlight != null)
            {
                sunlight.transform.SetPositionAndRotation(origin, rotation);
                sunlight.range = worldRange;
            }
        }

        private void RefreshLight()
        {
            if (cookie == null)
            {
                DisableLight();
                return;
            }

            visibility = Mathf.MoveTowards(visibility, 1f, Mathf.Min(Time.unscaledDeltaTime, 0.1f) / fadeDuration);
            if (sunlight == null && visibility > 0f)
            {
                var lightObject = new GameObject("Window Sunlight") { hideFlags = HideFlags.DontSave };
                lightObject.transform.SetParent(transform, false);
                sunlight = lightObject.AddComponent<Light>();
                sunlight.enabled = false;
                sunlight.type = LightType.Spot;
#if UNITY_EDITOR
                sunlight.lightmapBakeType = LightmapBakeType.Realtime;
#endif
                sunlight.renderMode = LightRenderMode.ForcePixel;
                sunlight.shadows = LightShadows.Soft;
                sunlight.shadowCustomResolution = 1024;
                sunlight.shadowBias = 0.02f;
                sunlight.shadowNormalBias = 0.15f;
                sunlight.shadowNearPlane = shadowNearPlane;
                sunlight.bounceIntensity = 0f;
            }

            if (sunlight != null)
            {
                RefreshInfluence();
                sunlight.cookie = cookie;
                sunlight.color = color;
                sunlight.spotAngle = spotAngle;
                sunlight.innerSpotAngle = spotAngle * 0.8f;
                sunlight.cullingMask = affectedLayers;
                sunlight.shadowStrength = shadowStrength;
                sunlight.shadowNearPlane = Mathf.Clamp(shadowNearPlane, 0.01f, sunlight.range * 0.5f);
                sunlight.intensity = intensity * Mathf.SmoothStep(0f, 1f, visibility);
                bool canCastShadows = false;
                sunlight.enabled = visibility > 0f && Context != null && Context.TryUseLight(sunlight, true, out canCastShadows);
                sunlight.shadows = sunlight.enabled && canCastShadows ? LightShadows.Soft : LightShadows.None;
            }
        }

        private void DisableLight()
        {
            visibility = 0f;
            if (sunlight != null)
                sunlight.enabled = false;
        }

        private void ClearLight()
        {
            DisableLight();
            if (sunlight != null)
            {
                Destroy(sunlight.gameObject);
                sunlight = null;
            }
        }

        private static void ClearLights()
        {
            for (int i = 0; i < Windows.Count; ++i)
                Windows[i].DisableLight();
            ReleaseShadowGlobals();
        }

        private static void RefreshShadowGlobals()
        {
            VisualEnvironmentContext context = VisualEnvironmentController.Current;
            bool isSupported = Application.isPlaying && GraphicsSettings.currentRenderPipeline == null && SystemInfo.graphicsDeviceType == GraphicsDeviceType.Direct3D11 && SystemInfo.graphicsShaderLevel >= 40;
            if (context == null || context.IsReleased || !isSupported)
            {
                ReleaseShadowGlobals();
                return;
            }

            int count = 0;
            // Overflow keeps its native Unity shadows; this capacity never limits enabled lights.
            for (int i = 0; i < Windows.Count && count < MaximumSoftShadowLights; ++i)
            {
                WindowSunlight window = Windows[i];
                if (window.sunlight == null || !window.sunlight.enabled || window.visibility <= 0f)
                    continue;

                Light light = window.sunlight;
                Vector3 position = light.transform.position;
                LightPositions[count] = new Vector4(position.x, position.y, position.z, 1f);
                LightProjection[count] = new Vector4(light.shadowNearPlane, light.range, 0.5f / Mathf.Tan(light.spotAngle * 0.5f * Mathf.Deg2Rad), window.sourceRadius);
                LightSoftness[count] = new Vector4(window.minimumPenumbra, window.maximumPenumbra, window.blockerBias, window.comparisonBias);
                ++count;
            }

            if (count == 0)
            {
                ReleaseShadowGlobals();
                return;
            }

            for (int i = count; i < MaximumSoftShadowLights; ++i)
            {
                LightPositions[i] = Vector4.zero;
                LightProjection[i] = Vector4.zero;
                LightSoftness[i] = Vector4.zero;
            }

            if (!hasShadowGlobals)
            {
                previousPositions = Shader.GetGlobalVectorArray(LightPositionsID);
                previousProjection = Shader.GetGlobalVectorArray(LightProjectionID);
                previousSoftness = Shader.GetGlobalVectorArray(LightSoftnessID);
                previousLightCount = Shader.GetGlobalInt(LightCountID);
                previousKeyword = Shader.IsKeywordEnabled(SoftShadowKeyword);
                hasShadowGlobals = true;
            }

            Shader.SetGlobalVectorArray(LightPositionsID, LightPositions);
            Shader.SetGlobalVectorArray(LightProjectionID, LightProjection);
            Shader.SetGlobalVectorArray(LightSoftnessID, LightSoftness);
            Shader.SetGlobalInt(LightCountID, count);
            Shader.EnableKeyword(SoftShadowKeyword);
        }

        private static void ReleaseShadowGlobals()
        {
            if (!hasShadowGlobals)
                return;

            RestoreShadowArray(LightPositionsID, previousPositions);
            RestoreShadowArray(LightProjectionID, previousProjection);
            RestoreShadowArray(LightSoftnessID, previousSoftness);
            Shader.SetGlobalInt(LightCountID, previousLightCount);
            if (previousKeyword)
                Shader.EnableKeyword(SoftShadowKeyword);
            else
                Shader.DisableKeyword(SoftShadowKeyword);
            hasShadowGlobals = false;
        }

        private static void RestoreShadowArray(int propertyID, Vector4[] previous)
        {
            // Unity rejects empty vector arrays. Zero the owned slots when the global did not exist.
            Shader.SetGlobalVectorArray(propertyID, EmptyLightData);
            if (previous != null && previous.Length > 0)
                Shader.SetGlobalVectorArray(propertyID, previous);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            ReleaseShadowGlobals();
            Camera.onPreCull -= OnCameraPreCull;
            VisualEnvironmentController.OnReleasing -= OnEnvironmentRelease;
            for (int i = 0; i < Windows.Count; ++i)
            {
                if (Windows[i] != null)
                    Windows[i].ClearLight();
            }
            Windows.Clear();
            refreshedFrame = -1;
        }
    }
}
