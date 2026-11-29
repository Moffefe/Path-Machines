using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    /// <summary>
    /// Prepares fixed window shafts and authored prop lighting with pooled basement decoration.
    /// One world-camera callback updates every accent without changing gameplay randomness.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BasementLightingAccent : VisualEnvironmentModule
    {
        [Tooltip("Shared CameraState contract.")][SerializeField] private CameraStateSO cameraSO;
        private static readonly List<BasementLightingAccent> Accents = new List<BasementLightingAccent>(128);
        private static readonly int VisibilityID = Shader.PropertyToID("_Visibility");
        private static readonly int PhaseID = Shader.PropertyToID("_Phase");
        private const float ShaftSpacing = 96f;
        private const float FirstShaftDistance = 18f;
        private static readonly List<RetainedShaft> RetainedShafts = new List<RetainedShaft>(8);
        private static readonly Plane[] ViewPlanes = new Plane[6];
        private static readonly Plane[] RetentionPlanes = new Plane[6];
        private static int refreshedFrame = -1;
        private static Transform retainedRoot;
        private static bool preparedLevel;
        private static bool canPrepareInView;
        private static bool isQuitting;

        [Header("Owned presentation children")]
        [SerializeField] [Tooltip("Authored local lights. Their inspector intensities remain the source of truth.")] private Light[] accentLights = new Light[0];
        [SerializeField] [Tooltip("Light-shaft renderers using the basement beam shader. Their materials remain shared.")] private Renderer[] beamRenderers = new Renderer[0];
        [SerializeField] [Tooltip("Authored looping dust, spores, steam or embers, restarted whenever the decoration is reused.")] private ParticleSystem[] atmosphereParticles = new ParticleSystem[0];

        [Header("Window shafts")]
        [SerializeField] [Tooltip("Distributes this floor's cool window light across the road and distant hall, with approximately 40 percent coverage from fixed spatial spacing. Warm props and floor haze keep their own lighting.")] private bool patternedWindowShaft;

        [Header("Continuity")]
        [SerializeField] [Min(0.05f)] [Tooltip("Seconds used to blend newly spawned decoration lighting into the scene.")] private float fadeDuration = 0.9f;
        [SerializeField] [Range(0f, 0.2f)] [Tooltip("Gentle intensity variation, independent of the road and gameplay random generators.")] private float pulseAmount = 0.04f;
        [SerializeField] [Range(0.05f, 3f)] [Tooltip("Speed of the two smooth waves used for the light pulse.")] private float pulseSpeed = 0.55f;
        [SerializeField] [Tooltip("World receivers only. UI preview layers must remain excluded.")] private LayerMask affectedLayers = 769;

        private sealed class RetainedShaft
        {
            public GameObject root;
            public Bounds bounds;
            public Light[] lights;
            public LightShadows[] shadows;
        }

        private float[] lightIntensities;
        private LightShadows[] lightShadows;
        private float[] particleRates;
        private MaterialPropertyBlock beamProperties;
        private float visibility;
        private float phase;
        private bool particlesPlaying;
        private bool hasWindowShaft;
        private bool shaftPrepared;
        private float shaftLateralPosition;
        private bool isDistantShaft;



        #region Event Handlers
        private static void OnEnvironmentRelease()
        {
            DisableAccents();
            refreshedFrame = -1;
        }

        private static void OnCameraPreCull(Camera camera)
        {
            Camera activeCamera = VisualEnvironmentController.Current?.Camera;
            if (activeCamera == null || camera != activeCamera || refreshedFrame == Time.frameCount)
                return;

            refreshedFrame = Time.frameCount;
            VisualEnvironmentContext context = VisualEnvironmentController.Current;
            bool isReady = context != null && !context.IsReleased && context.Target != null;
            if (!isReady)
            {
                DisableAccents();
                return;
            }

            // Prepare under the loading cover. Window sources keep their full intensity for their
            // complete world-space lifetime; travel coverage comes from spacing, never a global timer.
            canPrepareInView = !preparedLevel || !context.IsActive;
            GeometryUtility.CalculateFrustumPlanes(camera, ViewPlanes);
            RefreshRetainedShafts(camera);
            for (int i = 0; i < Accents.Count; ++i)
                if (Accents[i].Context == context)
                    Accents[i].Refresh();
            preparedLevel = true;
        }
        #endregion

        #region MonoBehaviour Methods
        private void Awake()
        {
            lightIntensities = new float[accentLights.Length];
            lightShadows = new LightShadows[accentLights.Length];
            particleRates = new float[atmosphereParticles.Length];
            beamProperties = new MaterialPropertyBlock();
            for (int i = 0; i < accentLights.Length; ++i)
            {
                lightIntensities[i] = accentLights[i].intensity;
                lightShadows[i] = accentLights[i].shadows;
                accentLights[i].renderMode = LightRenderMode.ForcePixel;
                accentLights[i].cullingMask = affectedLayers;
            }
            for (int i = 0; i < atmosphereParticles.Length; ++i)
                particleRates[i] = atmosphereParticles[i].emission.rateOverTimeMultiplier;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            DisableAccent();
            if (!Application.isPlaying || Accents.Contains(this))
                return;

            if (Accents.Count == 0 && RetainedShafts.Count == 0)
            {
                Camera.onPreCull += OnCameraPreCull;
                VisualEnvironmentController.OnReleasing += OnEnvironmentRelease;
            }
            Accents.Add(this);
        }

        protected override void OnDisable()
        {
            Camera activeCamera = VisualEnvironmentController.Current?.Camera;
            bool canRetain = Application.isPlaying && !isQuitting && patternedWindowShaft && shaftPrepared && hasWindowShaft && activeCamera != null && Context != null && !Context.IsReleased;
            if (canRetain)
            {
                RefreshRetainedShafts(activeCamera);
                bool isNearView = false;
                Bounds bounds = new Bounds(transform.position, Vector3.zero);
                for (int i = 0; i < beamRenderers.Length; ++i)
                {
                    if (!beamRenderers[i].enabled)
                        continue;
                    bounds.Encapsulate(beamRenderers[i].bounds);
                    isNearView |= GeometryUtility.TestPlanesAABB(RetentionPlanes, beamRenderers[i].bounds);
                }
                if (isNearView)
                {
                    // Only presentation children survive the floor lease: never retain road, obstacles or colliders.
                    if (retainedRoot == null)
                    {
                        retainedRoot = new GameObject("Basement retained light sources") { hideFlags = HideFlags.DontSave }.transform;
                        retainedRoot.SetParent(DynamicRoad.Instance.transform, false);
                    }
                    var root = new GameObject("Retained window source") { hideFlags = HideFlags.DontSave };
                    root.SetActive(false);
                    root.transform.SetParent(retainedRoot, false);
                    for (int i = 0; i < beamRenderers.Length; ++i)
                    {
                        if (!beamRenderers[i].enabled)
                            continue;
                        GameObject clone = Instantiate(beamRenderers[i].gameObject, root.transform, true);
                        beamRenderers[i].GetPropertyBlock(beamProperties);
                        clone.GetComponent<Renderer>().SetPropertyBlock(beamProperties);
                    }
                    for (int i = 0; i < accentLights.Length; ++i)
                    {
                        if (accentLights[i].enabled)
                            Instantiate(accentLights[i].gameObject, root.transform, true);
                    }
                    Light[] lights = root.GetComponentsInChildren<Light>(true);
                    LightShadows[] shadows = new LightShadows[lights.Length];
                    for (int i = 0; i < lights.Length; ++i)
                        shadows[i] = lights[i].shadows;
                    RetainedShafts.Add(new RetainedShaft { root = root, bounds = bounds, lights = lights, shadows = shadows });
                    root.SetActive(true);
                }
            }
            if (isQuitting || !Application.isPlaying)
                ClearRetainedShafts();
            Accents.Remove(this);
            DisableAccent();
            if (Accents.Count == 0 && RetainedShafts.Count == 0)
                Unsubscribe();
            base.OnDisable();
        }

        private void OnApplicationQuit()
        {
            isQuitting = true;
        }

        private void OnValidate()
        {
            fadeDuration = Mathf.Max(0.05f, fadeDuration);
            pulseAmount = Mathf.Clamp(pulseAmount, 0f, 0.2f);
            pulseSpeed = Mathf.Clamp(pulseSpeed, 0.05f, 3f);
        }
        #endregion

        private void Refresh()
        {
            if (!particlesPlaying)
            {
                Vector3 position = transform.position;
                uint seed = unchecked((uint)(Mathf.RoundToInt(position.x * 17f) * 73856093 ^ Mathf.RoundToInt(position.z * 17f) * 19349663 ^ GetInstanceID()));
                phase = (seed % 6283u) * 0.001f;
                if (patternedWindowShaft)
                {
                    // Use accumulated road distance, so corners and offset-list compaction keep the
                    // same spacing. Each source belongs to exactly one floor interval.
                    var points = DynamicRoad.Instance.Road.roadPoints.list;
                    if (points.Count < 2)
                        return;

                    int nearest = 0;
                    float nearestDistance = float.PositiveInfinity;
                    for (int i = 0; i < points.Count; ++i)
                    {
                        float distance = (points[i].position - position).sqrMagnitude;
                        if (distance < nearestDistance)
                        {
                            nearestDistance = distance;
                            nearest = i;
                        }
                    }
                    float fromDistance = points[nearest].distance;
                    float toDistance = nearest + 1 < points.Count ? points[nearest + 1].distance : fromDistance + 6f;
                    int station = Mathf.Max(0, Mathf.CeilToInt((fromDistance - FirstShaftDistance - 0.001f) / ShaftSpacing));
                    float stationDistance = FirstShaftDistance + station * ShaftSpacing;
                    hasWindowShaft = stationDistance >= fromDistance - 0.001f && stationDistance < toDistance - 0.001f;
                    int lane = station % 6;
                    isDistantShaft = lane == 5;
                    Vector3 cameraOffset = cameraSO.Camera.transform.position - cameraSO.Target.position;
                    float farSide = Vector3.Dot(cameraOffset, transform.right) > 0f ? -1f : 1f;
                    shaftLateralPosition = lane == 0 ? -5f : lane == 1 ? 0f : lane == 2 ? 5f : lane == 3 ? -2.5f : lane == 4 ? 2.5f : farSide * 17f;
                    Vector3 direction = Quaternion.Euler(48f, 30f, 0f) * Vector3.forward;
                    float targetHeight = isDistantShaft ? -8f : 0f;
                    Vector3 origin = new Vector3(shaftLateralPosition, targetHeight, 3f) - direction * ((9f - targetHeight) / -direction.y);
                    for (int i = 0; i < beamRenderers.Length; ++i)
                    {
                        beamRenderers[i].transform.localPosition = origin;
                        beamRenderers[i].transform.localScale = isDistantShaft ? new Vector3(4.2f, 0.9f, 31f) : new Vector3(3.3f, 0.7f, 18f);
                    }
                    for (int i = 0; i < accentLights.Length; ++i)
                    {
                        accentLights[i].transform.localPosition = origin;
                        accentLights[i].range = isDistantShaft ? 33f : 22f;
                    }
                    for (int i = 0; i < atmosphereParticles.Length; ++i)
                    {
                        if (atmosphereParticles[i].name == "Cool Shaft Dust")
                            atmosphereParticles[i].transform.localPosition = new Vector3(shaftLateralPosition, isDistantShaft ? -3f : 2.2f, 3f);
                    }
                }
                for (int i = 0; i < atmosphereParticles.Length; ++i)
                {
                    atmosphereParticles[i].useAutoRandomSeed = false;
                    atmosphereParticles[i].randomSeed = unchecked(seed + (uint)i * 397u) | 1u;
                    atmosphereParticles[i].Play(false);
                }
                particlesPlaying = true;
            }

            visibility = patternedWindowShaft ? 1f : Mathf.MoveTowards(visibility, 1f, Mathf.Min(Time.unscaledDeltaTime, 0.1f) / fadeDuration);
            float fade = Mathf.SmoothStep(0f, 1f, visibility);
            float time = Time.time * pulseSpeed;
            float pulse = 1f + pulseAmount * (0.65f * Mathf.Sin(time + phase) + 0.35f * Mathf.Sin(time * 1.73f + phase * 2.1f));
            if (patternedWindowShaft)
            {
                pulse = 1f;
                if (hasWindowShaft && !shaftPrepared)
                {
                    bool isOutsideView = true;
                    for (int i = 0; i < beamRenderers.Length; ++i)
                        isOutsideView &= !GeometryUtility.TestPlanesAABB(ViewPlanes, beamRenderers[i].bounds);
                    shaftPrepared = canPrepareInView || isOutsideView;
                }
            }
            float windowFade = patternedWindowShaft && (!hasWindowShaft || !shaftPrepared) ? 0f : 1f;
            for (int i = 0; i < accentLights.Length; ++i)
            {
                accentLights[i].intensity = lightIntensities[i] * fade * pulse * windowFade;
                bool canCastShadows = false;
                accentLights[i].enabled = windowFade > 0f && Context != null && Context.TryUseLight(accentLights[i], lightShadows[i] != LightShadows.None, out canCastShadows);
                accentLights[i].shadows = canCastShadows ? lightShadows[i] : LightShadows.None;
            }
            beamProperties.SetFloat(VisibilityID, fade * pulse * windowFade);
            beamProperties.SetFloat(PhaseID, phase);
            for (int i = 0; i < beamRenderers.Length; ++i)
            {
                beamRenderers[i].SetPropertyBlock(beamProperties);
                beamRenderers[i].enabled = windowFade > 0f;
            }
            for (int i = 0; i < atmosphereParticles.Length; ++i)
            {
                var emission = atmosphereParticles[i].emission;
                emission.rateOverTimeMultiplier = particleRates[i] * fade * (patternedWindowShaft && atmosphereParticles[i].name == "Cool Shaft Dust" ? windowFade : 1f);
            }
        }

        private void DisableAccent()
        {
            visibility = 0f;
            particlesPlaying = false;
            shaftPrepared = false;
            for (int i = 0; i < accentLights.Length; ++i)
                accentLights[i].enabled = false;
            for (int i = 0; i < beamRenderers.Length; ++i)
                beamRenderers[i].enabled = false;
            for (int i = 0; i < atmosphereParticles.Length; ++i)
                atmosphereParticles[i].Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private static void DisableAccents()
        {
            preparedLevel = false;
            ClearRetainedShafts();
            if (Accents.Count == 0)
                Unsubscribe();
            for (int i = 0; i < Accents.Count; ++i)
                Accents[i].DisableAccent();
        }

        private static void RefreshRetainedShafts(Camera camera)
        {
            GeometryUtility.CalculateFrustumPlanes(camera, RetentionPlanes);
            for (int i = 0; i < RetentionPlanes.Length; ++i)
                RetentionPlanes[i] = new Plane(RetentionPlanes[i].normal, RetentionPlanes[i].distance + 15f);
            for (int i = RetainedShafts.Count - 1; i >= 0; --i)
            {
                RetainedShaft shaft = RetainedShafts[i];
                if (shaft.root != null)
                {
                    VisualEnvironmentContext context = VisualEnvironmentController.Current;
                    for (int j = 0; j < shaft.lights.Length; ++j)
                    {
                        Light light = shaft.lights[j];
                        bool canCastShadows = false;
                        light.enabled = context != null && context.TryUseLight(light, shaft.shadows[j] != LightShadows.None, out canCastShadows);
                        light.shadows = canCastShadows ? shaft.shadows[j] : LightShadows.None;
                    }
                }
                if (shaft.root == null || !GeometryUtility.TestPlanesAABB(RetentionPlanes, shaft.bounds))
                {
                    if (shaft.root != null)
                    {
                        shaft.root.SetActive(false);
                        Destroy(shaft.root);
                    }
                    RetainedShafts.RemoveAt(i);
                }
            }
            if (RetainedShafts.Count == 0)
            {
                ClearRetainedShafts();
                if (Accents.Count == 0)
                    Unsubscribe();
            }
        }

        private static void ClearRetainedShafts()
        {
            if (retainedRoot != null)
            {
                retainedRoot.gameObject.SetActive(false);
                Destroy(retainedRoot.gameObject);
            }
            retainedRoot = null;
            RetainedShafts.Clear();
        }

        private static void Unsubscribe()
        {
            Camera.onPreCull -= OnCameraPreCull;
            VisualEnvironmentController.OnReleasing -= OnEnvironmentRelease;
            refreshedFrame = -1;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            Unsubscribe();
            ClearRetainedShafts();
            preparedLevel = false;
            isQuitting = false;
            for (int i = 0; i < Accents.Count; ++i)
            {
                if (Accents[i] != null)
                    Accents[i].DisableAccent();
            }
            Accents.Clear();
            refreshedFrame = -1;
        }
    }
}
