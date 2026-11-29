using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Prepares pooled garden lamps before their influence enters view and keeps light and shadow handoffs continuous.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light))]
    public sealed class GardenLampLight : VisualEnvironmentModule
    {
        private static readonly List<GardenLampLight> Lamps = new List<GardenLampLight>(32);
        private static readonly List<Light> Retained = new List<Light>(8);
        private static readonly GardenLampLight[] Nearest = new GardenLampLight[12];
        private static readonly float[] Scores = new float[12];
        private static readonly Plane[] ViewPlanes = new Plane[6];
        private static readonly Plane[] PreparationPlanes = new Plane[6];
        private static Transform retainedRoot;
        private static int refreshedFrame = -1;
        private static bool preparedLevel;
        private static bool isQuitting;

        [SerializeField] [Min(0f)] [Tooltip("Authored lamp intensity, restored for each pooled lease.")] private float intensity = 1.82f;
        [SerializeField] [Min(0.05f)] [Tooltip("Blend time for light and shadow budget handoffs that remain visible. Offscreen sources are prepared immediately.")] private float fadeDuration = 0.6f;
        [SerializeField] [Min(1f)] [Tooltip("Preparation radius around the player, including lights whose receivers enter the camera before their source.")] private float preparationDistance = 85f;
        [SerializeField] [Min(0f)] [Tooltip("World-space camera margin used to prepare lamp influence before it enters view.")] private float preparationMargin = 12f;
        [SerializeField] [Tooltip("World receivers, including garden vegetation. UI layers remain excluded.")] private LayerMask affectedLayers = 773;

        private Light source;
        private float visibility;
        private float shadowVisibility;
        private float shadowStrength;
        private bool shadowLease;
        private bool firstPresentation;



        #region Event Handlers
        private static void OnEnvironmentRelease()
        {
            foreach (GardenLampLight lamp in Lamps)
                lamp.ClearLight();
            ClearRetained();
            preparedLevel = false;
            refreshedFrame = -1;
            if (Lamps.Count == 0)
                Unsubscribe();
        }

        private static void OnCameraPreCull(Camera camera)
        {
            if (!Application.isPlaying)
                return;
            Camera activeCamera = VisualEnvironmentController.Current?.Camera;
            if (activeCamera == null || camera != activeCamera || refreshedFrame == Time.frameCount)
                return;
            refreshedFrame = Time.frameCount;
            VisualEnvironmentContext context = VisualEnvironmentController.Current;
            bool canShow = context != null && !context.IsReleased && context.Target != null;
            if (!canShow)
            {
                OnEnvironmentRelease();
                return;
            }
            bool isPrewarming = !preparedLevel || !context.IsActive;
            RefreshLights(camera, context.Target.position, 12, 2, Mathf.Min(Time.unscaledDeltaTime, 0.1f), isPrewarming);
            preparedLevel = true;
        }
        #endregion

        #region MonoBehaviour Methods
        private void Awake()
        {
            source = GetComponent<Light>();
            shadowStrength = source.shadowStrength;
            source.cullingMask = affectedLayers;
            source.renderMode = LightRenderMode.ForcePixel;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            ClearLight();
            firstPresentation = true;
            if (Lamps.Contains(this))
                return;
            if (Lamps.Count == 0 && Retained.Count == 0)
            {
                Camera.onPreCull += OnCameraPreCull;
                VisualEnvironmentController.OnReleasing += OnEnvironmentRelease;
            }
            Lamps.Add(this);
        }

        protected override void OnDisable()
        {
            Camera activeCamera = Application.isPlaying && !isQuitting ? Context?.Camera : null;
            bool canRetain = Application.isPlaying && !isQuitting && source != null && source.enabled && activeCamera != null && Context != null && !Context.IsReleased;
            if (canRetain)
            {
                GeometryUtility.CalculateFrustumPlanes(activeCamera, ViewPlanes);
                Bounds influence = new Bounds(transform.position, Vector3.one * source.range * 2f);
                if (GeometryUtility.TestPlanesAABB(ViewPlanes, influence))
                {
                    // As in the basement, only the presentation source outlives a pooled owner, never gameplay or colliders.
                    if (retainedRoot == null)
                        retainedRoot = new GameObject("Garden retained lamp sources") { hideFlags = HideFlags.DontSave }.transform;
                    var go = new GameObject("Retained lamp light") { hideFlags = HideFlags.DontSave };
                    go.transform.SetParent(retainedRoot, false);
                    go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                    Light light = go.AddComponent<Light>();
                    light.enabled = false;
                    light.type = source.type;
                    light.color = source.color;
                    light.intensity = source.intensity;
                    light.range = source.range;
                    light.spotAngle = source.spotAngle;
                    light.innerSpotAngle = source.innerSpotAngle;
                    light.cookie = source.cookie;
                    light.cullingMask = source.cullingMask;
                    light.renderMode = source.renderMode;
                    light.shadows = source.shadows;
                    light.shadowStrength = source.shadowStrength;
                    light.shadowBias = source.shadowBias;
                    light.shadowNormalBias = source.shadowNormalBias;
                    light.shadowNearPlane = source.shadowNearPlane;
                    light.shadowResolution = source.shadowResolution;
                    light.shadowCustomResolution = source.shadowCustomResolution;
                    light.bounceIntensity = source.bounceIntensity;
                    light.enabled = true;
                    Retained.Add(light);
                }
            }
            Lamps.Remove(this);
            ClearLight();
            if (Lamps.Count == 0 && Retained.Count == 0)
                Unsubscribe();
            base.OnDisable();
        }

        private void OnApplicationQuit()
        {
            isQuitting = true;
        }

        private void OnValidate()
        {
            intensity = Mathf.Max(0f, intensity);
            fadeDuration = Mathf.Max(0.05f, fadeDuration);
            preparationDistance = Mathf.Max(1f, preparationDistance);
            preparationMargin = Mathf.Max(0f, preparationMargin);
        }
        #endregion

        private static void RefreshLights(Camera camera, Vector3 focus, int lightBudget, int shadowBudget, float deltaTime, bool isPrewarming)
        {
            GeometryUtility.CalculateFrustumPlanes(camera, ViewPlanes);
            int retainedShadows = 0;
            for (int i = Retained.Count - 1; i >= 0; --i)
            {
                Light light = Retained[i];
                bool hasReplacement = false;
                if (light != null)
                    foreach (GardenLampLight lamp in Lamps)
                        hasReplacement |= lamp.firstPresentation && (lamp.transform.position - light.transform.position).sqrMagnitude < 0.0001f;
                // Check only after pooled owners have been positioned; an off/on lease at the same location replaces its retained source.
                bool canRetain = light != null && !hasReplacement && GeometryUtility.TestPlanesAABB(ViewPlanes, new Bounds(light.transform.position, Vector3.one * light.range * 2f));
                if (!canRetain)
                {
                    if (light != null) { light.enabled = false; Destroy(light.gameObject); }
                    Retained.RemoveAt(i);
                }
                else
                {
                    VisualEnvironmentContext context = VisualEnvironmentController.Current;
                    bool canCastShadows = false;
                    light.enabled = context != null && context.TryUseLight(light, light.shadowStrength > 0.001f, out canCastShadows);
                    light.shadows = light.enabled && canCastShadows ? LightShadows.Soft : LightShadows.None;
                    if (light.shadows != LightShadows.None)
                        ++retainedShadows;
                }
            }
            int availableLights = Mathf.Max(0, lightBudget - Retained.Count);
            int availableShadows = Mathf.Max(0, shadowBudget - retainedShadows);
            for (int i = 0; i < Nearest.Length; ++i) { Nearest[i] = null; Scores[i] = float.MaxValue; }
            foreach (GardenLampLight lamp in Lamps)
            {
                Bounds influence = new Bounds(lamp.transform.position, Vector3.one * lamp.source.range * 2f);
                for (int i = 0; i < ViewPlanes.Length; ++i)
                    PreparationPlanes[i] = new Plane(ViewPlanes[i].normal, ViewPlanes[i].distance + lamp.preparationMargin);
                float distance = (lamp.transform.position - focus).sqrMagnitude;
                bool canPrepare = distance < lamp.preparationDistance * lamp.preparationDistance && GeometryUtility.TestPlanesAABB(PreparationPlanes, influence);
                if (!canPrepare)
                    continue;
                bool isVisible = GeometryUtility.TestPlanesAABB(ViewPlanes, influence);
                float score = distance * (lamp.visibility > 0f && isVisible ? 0.25f : 1f);
                for (int i = 0; i < availableLights; ++i)
                {
                    if (score >= Scores[i]) continue;
                    for (int j = availableLights - 1; j > i; --j) { Scores[j] = Scores[j - 1]; Nearest[j] = Nearest[j - 1]; }
                    Scores[i] = score; Nearest[i] = lamp; break;
                }
            }
            int leasedShadows = 0, activeLights = Retained.Count, activeShadows = retainedShadows;
            foreach (GardenLampLight lamp in Lamps)
            {
                if (System.Array.IndexOf(Nearest, lamp) < 0 || leasedShadows >= availableShadows)
                    lamp.shadowLease = false;
                if (lamp.shadowLease) ++leasedShadows;
                if (lamp.visibility > 0.001f) ++activeLights;
                if (lamp.shadowVisibility > 0.001f) ++activeShadows;
            }
            for (int i = 0; i < availableLights && leasedShadows < availableShadows; ++i)
            {
                GardenLampLight lamp = Nearest[i];
                if (lamp != null && !lamp.shadowLease) { lamp.shadowLease = true; ++leasedShadows; }
            }
            // One bounded handoff slot lets outgoing light and shadow contributions fade without a hard budget cut.
            int lightHeadroom = Mathf.Max(0, lightBudget + 1 - activeLights);
            int shadowHeadroom = shadowBudget > 0 ? Mathf.Max(0, shadowBudget + 1 - activeShadows) : 0;
            foreach (GardenLampLight lamp in Lamps)
            {
                bool isSelected = System.Array.IndexOf(Nearest, lamp) >= 0;
                bool isVisible = GeometryUtility.TestPlanesAABB(ViewPlanes, new Bounds(lamp.transform.position, Vector3.one * lamp.source.range * 2f));
                bool canPrepareImmediately = isPrewarming || lamp.firstPresentation || !isVisible;
                float target = isSelected ? 1f : 0f;
                if (target > 0f && lamp.visibility <= 0.001f)
                {
                    if (lightHeadroom > 0) --lightHeadroom;
                    else target = 0f;
                }
                lamp.visibility = canPrepareImmediately ? target : Mathf.MoveTowards(lamp.visibility, target, deltaTime / lamp.fadeDuration);
                float shadowTarget = target > 0f && lamp.shadowLease ? 1f : 0f;
                if (shadowTarget > 0f && lamp.shadowVisibility <= 0.001f)
                {
                    if (shadowHeadroom > 0) --shadowHeadroom;
                    else shadowTarget = 0f;
                }
                lamp.shadowVisibility = canPrepareImmediately ? shadowTarget : Mathf.MoveTowards(lamp.shadowVisibility, shadowTarget, deltaTime / lamp.fadeDuration);
                lamp.source.intensity = lamp.intensity * Mathf.SmoothStep(0f, 1f, lamp.visibility);
                lamp.source.shadowStrength = lamp.shadowStrength * Mathf.SmoothStep(0f, 1f, lamp.shadowVisibility) * Mathf.SmoothStep(0f, 1f, lamp.visibility);
                lamp.source.shadows = lamp.shadowVisibility > 0.001f ? LightShadows.Soft : LightShadows.None;
                bool canCastShadows = false;
                lamp.source.enabled = lamp.visibility > 0.001f && lamp.Context != null && lamp.Context.TryUseLight(lamp.source, lamp.shadowVisibility > 0.001f, out canCastShadows);
                if (!canCastShadows)
                    lamp.source.shadows = LightShadows.None;
                lamp.firstPresentation = false;
            }
            if (Lamps.Count == 0 && Retained.Count == 0)
            {
                ClearRetained();
                Unsubscribe();
            }
        }

        private void ClearLight()
        {
            if (source == null) source = GetComponent<Light>();
            source.enabled = false;
            source.shadows = LightShadows.None;
            visibility = shadowVisibility = 0f;
            shadowLease = false;
        }

        private static void ClearRetained()
        {
            if (retainedRoot != null) { retainedRoot.gameObject.SetActive(false); Destroy(retainedRoot.gameObject); }
            retainedRoot = null;
            Retained.Clear();
        }

        private static void Unsubscribe()
        {
            Camera.onPreCull -= OnCameraPreCull;
            VisualEnvironmentController.OnReleasing -= OnEnvironmentRelease;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            Unsubscribe();
            ClearRetained();
            Lamps.Clear();
            preparedLevel = isQuitting = false;
            refreshedFrame = -1;
        }
    }
}
