using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Shares a bounded world-light budget between authored emissive surfaces and their existing or owned local lights.</summary>
    [DisallowMultipleComponent]
    public sealed class EmissiveSpillLight : VisualEnvironmentModule
    {
        private const int MaximumLights = 8;
        private const int PreviewLayer = 11;
        private const float SelectionDistance = 60f;
        private const float MinimumScale = 0.0001f;
        private static readonly int ColorID = Shader.PropertyToID("_Color");
        private static readonly int EmissionIntensityID = Shader.PropertyToID("_EmissionIntensity");
        private static readonly List<EmissiveSpillLight> Sources = new List<EmissiveSpillLight>(64);
        private static readonly EmissiveSpillLight[] Nearest = new EmissiveSpillLight[MaximumLights];
        private static readonly float[] Scores = new float[MaximumLights];
        private static readonly Plane[] ViewPlanes = new Plane[6];
        private static int refreshedFrame = -1;

        internal Renderer[] Emitters => emitters;
        internal Shader EmissionShader => sourceMaterial != null ? sourceMaterial.shader : null;
        internal static List<EmissiveSpillLight> ActiveSources => Sources;

        [Header("Emission source")]
        [SerializeField] [Tooltip("Renderers belonging to one physical source, such as a pair of eyes. Empty preserves the authored television anchor and color.")] private Renderer[] emitters = new Renderer[0];
        [SerializeField] [Tooltip("Accept only this material's shader. Runtime color clones remain valid, while shader overrides can suppress inherited sources.")] private Material sourceMaterial;
        [SerializeField] [ColorUsage(false)] [Tooltip("Representative texture color multiplied by the material tint for local spill. White preserves flat-color sources; atlas-based eyes use their authored texture color.")] private Color textureColor = Color.white;
        [SerializeField] [Tooltip("Optional authored light. Its transform, range and animated intensity remain unchanged, and this component never destroys it.")] private Light existingLight;
        [SerializeField] [Tooltip("Owned light shape. Its origin is always authored relative to the light anchor.")] private LightType lightType = LightType.Spot;
        [SerializeField] [Tooltip("Scale an owned light's range with its source. Existing authored lights always retain their range.")] private bool scaleRange = true;

        [Header("Local spill")]
        [SerializeField] [Tooltip("Optional frame following the emissive surface or its animated parent. Empty uses this component's transform. Existing authored lights retain their own transform.")] private Transform lightAnchor;
        [SerializeField] [Tooltip("Owned light origin in light-anchor coordinates, positioned at the emissive surface with any required outward clearance.")] private Vector3 localPosition = new Vector3(-0.185f, 2.075f, 2.26f);
        [SerializeField] [Tooltip("Owned light direction in light-anchor coordinates.")] private Vector3 localDirection = new Vector3(0f, -0.8f, -1f);
        [SerializeField] [Range(30f, 130f)] [Tooltip("Broad cone spreading source light onto nearby surfaces.")] private float spotAngle = 115f;
        [SerializeField] [Range(1f, 5f)] [Tooltip("Owned light reach when the source has unit scale.")] private float range = 5f;
        [SerializeField] [ColorUsage(false)] [Tooltip("Authored color for sources with an explicit light anchor and no emissive renderer.")] private Color color = new Color(0.12f, 1f, 0.25f);
        [SerializeField] [Range(0f, 5f)] [Tooltip("Owned spill brightness. Material emission controls the colored halo independently.")] private float intensity = 4.5f;
        [SerializeField] [Range(0.05f, 2f)] [Tooltip("Seconds used to fade in selected sources. Invisible or unselected sources switch off immediately.")] private float fadeDuration = 0.4f;
        [SerializeField] [Tooltip("World receivers and eligible source layers. UI preview layer 11 is always excluded.")] private LayerMask affectedLayers = 769;

        private Light ownedLight;
        private float fadeProgress;
        private Vector3 sourcePosition;
        private Color sourceColor;
        private float sourceRange;
        private int sourceLayer;



        #region Event Handlers
        private static void OnEnvironmentRelease()
        {
            DisableLights();
            refreshedFrame = -1;
        }

        private static void OnCameraPreCull(Camera camera)
        {
            if (!Application.isPlaying)
                return;
            Camera activeCamera = VisualEnvironmentController.Current?.Camera;
            if ((camera.cullingMask & (1 << PreviewLayer)) != 0)
                RefreshPreviewLights(camera);

            if (activeCamera == null || camera != activeCamera || refreshedFrame == Time.frameCount)
                return;

            refreshedFrame = Time.frameCount;
            VisualEnvironmentContext context = VisualEnvironmentController.Current;
            bool isReady = context != null && context.IsActive && !context.IsReleased;
            if (!isReady)
            {
                DisableLights();
                return;
            }

            Vector3 focus = context.Target.position;
            RefreshLights(camera, focus, Mathf.Min(Time.unscaledDeltaTime, 0.1f));
        }
        #endregion

        #region MonoBehaviour Methods
        protected override void OnEnable()
        {
            base.OnEnable();
            if (!Application.isPlaying || Sources.Contains(this))
                return;

            DisableLight();
            if (Sources.Count == 0)
            {
                Camera.onPreCull += OnCameraPreCull;
                VisualEnvironmentController.OnReleasing += OnEnvironmentRelease;
            }
            Sources.Add(this);
            refreshedFrame = -1;
        }

        protected override void OnDisable()
        {
            Sources.Remove(this);
            DisableLight();
            refreshedFrame = -1;
            if (Sources.Count == 0)
                Unsubscribe();
            base.OnDisable();
        }

        private void OnDestroy()
        {
            DisableLight();
            ClearOwnedLight();
        }

        private void OnValidate()
        {
            localDirection = localDirection.sqrMagnitude > 0.0001f ? localDirection.normalized : Vector3.back;
            lightType = lightType == LightType.Point ? LightType.Point : LightType.Spot;
            spotAngle = Mathf.Clamp(spotAngle, 30f, 130f);
            range = Mathf.Clamp(range, 1f, 5f);
            intensity = Mathf.Clamp(intensity, 0f, 5f);
            fadeDuration = Mathf.Clamp(fadeDuration, 0.05f, 2f);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (existingLight != null)
                return;

            Transform anchor = lightAnchor != null ? lightAnchor : transform;
            Vector3 origin = anchor.TransformPoint(localPosition);
            Color previousColor = Gizmos.color;
            Gizmos.color = new Color(1f, 0.75f, 0.1f, 1f);
            Gizmos.DrawWireSphere(origin, 0.06f);
            Gizmos.DrawLine(anchor.position, origin);
            if (lightType == LightType.Spot)
                Gizmos.DrawLine(origin, origin + anchor.TransformDirection(localDirection) * 0.35f);
            Gizmos.color = previousColor;
        }
#endif
        #endregion

        private static void RefreshLights(Camera camera, Vector3 focus, float deltaTime)
        {
            GeometryUtility.CalculateFrustumPlanes(camera, ViewPlanes);
            for (int i = 0; i < MaximumLights; ++i)
            {
                Nearest[i] = null;
                Scores[i] = float.MaxValue;
            }

            for (int sourceIndex = Sources.Count - 1; sourceIndex >= 0; --sourceIndex)
            {
                EmissiveSpillLight source = Sources[sourceIndex];
                if (source == null)
                {
                    Sources.RemoveAt(sourceIndex);
                    continue;
                }
                if (!source.PrepareSource(camera))
                    continue;

                float distance = (source.sourcePosition - focus).sqrMagnitude;
                Bounds influence = new Bounds(source.sourcePosition, Vector3.one * source.sourceRange * 2f);
                if (distance > SelectionDistance * SelectionDistance || !GeometryUtility.TestPlanesAABB(ViewPlanes, influence))
                    continue;

                Light light = source.existingLight != null ? source.existingLight : source.ownedLight;
                float score = distance * (light != null && light.enabled ? 0.85f : 1f);
                for (int i = 0; i < MaximumLights; ++i)
                {
                    if (score >= Scores[i])
                        continue;
                    for (int j = MaximumLights - 1; j > i; --j)
                    {
                        Scores[j] = Scores[j - 1];
                        Nearest[j] = Nearest[j - 1];
                    }
                    Scores[i] = score;
                    Nearest[i] = source;
                    break;
                }
            }

            // Release old slots before enabling replacements so handoffs never exceed the shared limit.
            for (int i = 0; i < Sources.Count; ++i)
                if (System.Array.IndexOf(Nearest, Sources[i]) < 0)
                    Sources[i].DisableLight();
            for (int i = 0; i < MaximumLights; ++i)
                if (Nearest[i] != null)
                    Nearest[i].RefreshLight(Mathf.Max(0f, deltaTime));
            if (Sources.Count == 0)
                Unsubscribe();
        }

        private static void RefreshPreviewLights(Camera camera)
        {
            for (int i = 0; i < Sources.Count; ++i)
            {
                EmissiveSpillLight source = Sources[i];
                if (source == null)
                    continue;
                if (source.ownedLight != null && source.ownedLight.gameObject.layer == PreviewLayer)
                    source.ownedLight.enabled = false;
                Light light = source.existingLight;
                if (light == null || light.gameObject.layer != PreviewLayer)
                    continue;

                bool canShow = source.PrepareSource(camera, true);
                if (canShow)
                {
                    light.color = source.sourceColor;
                    light.cullingMask = 1 << PreviewLayer;
                }
                light.enabled = canShow;
            }
        }

        private bool PrepareSource(Camera camera, bool isPreview = false)
        {
            bool hasExistingLight = existingLight != null;
            if (hasExistingLight && !existingLight.gameObject.activeInHierarchy)
                return false;

            int allowedLayers = isPreview ? camera.cullingMask & (1 << PreviewLayer) : affectedLayers.value & camera.cullingMask & ~(1 << PreviewLayer);
            Color combinedColor = new Color(0f, 0f, 0f, 0f);
            int activeEmitters = 0;
            bool hasEmitters = emitters != null && emitters.Length > 0;
            if (hasEmitters)
            {
                for (int i = 0; i < emitters.Length; ++i)
                {
                    Renderer emitter = emitters[i];
                    if (emitter == null || !emitter.enabled || emitter.forceRenderingOff || !emitter.gameObject.activeInHierarchy || (allowedLayers & (1 << emitter.gameObject.layer)) == 0)
                        continue;
                    Vector3 scale = emitter.transform.lossyScale;
                    if (Mathf.Abs(scale.x) < MinimumScale || Mathf.Abs(scale.y) < MinimumScale || Mathf.Abs(scale.z) < MinimumScale)
                        continue;

                    Material material = emitter.sharedMaterial;
                    if (material == null || (sourceMaterial != null && material.shader != sourceMaterial.shader) || !material.HasProperty(ColorID) || (!isPreview && (!material.HasProperty(EmissionIntensityID) || material.GetFloat(EmissionIntensityID) <= 1f)))
                        continue;
                    Color emitterColor = material.GetColor(ColorID);
                    if (emitterColor.maxColorComponent <= 0.0001f)
                        continue;

                    if (activeEmitters == 0)
                        sourceLayer = emitter.gameObject.layer;
                    combinedColor += emitterColor;
                    ++activeEmitters;
                }
                if (activeEmitters == 0)
                    return false;
                sourceColor = combinedColor / activeEmitters;
                sourceColor *= textureColor;
                sourceColor.a = 1f;
            }
            else
            {
                Vector3 scale = transform.lossyScale;
                if ((allowedLayers & (1 << gameObject.layer)) == 0 || Mathf.Abs(scale.x) < MinimumScale || Mathf.Abs(scale.y) < MinimumScale || Mathf.Abs(scale.z) < MinimumScale)
                    return false;
                sourceColor = color;
                sourceLayer = gameObject.layer;
            }

            Vector3 sourceScale = transform.lossyScale;
            float rangeScale = scaleRange ? Mathf.Max(Mathf.Max(Mathf.Abs(sourceScale.x), Mathf.Abs(sourceScale.y)), Mathf.Abs(sourceScale.z)) : 1f;
            Transform anchor = lightAnchor != null ? lightAnchor : transform;
            sourcePosition = hasExistingLight ? existingLight.transform.position : anchor.TransformPoint(localPosition);
            sourceRange = hasExistingLight ? existingLight.range : range * rangeScale;
            return sourceRange > 0f;
        }

        private void RefreshLight(float deltaTime)
        {
            fadeProgress = Mathf.MoveTowards(fadeProgress, 1f, deltaTime / Mathf.Max(0.05f, fadeDuration));
            if (fadeProgress <= 0f)
                return;

            bool hasExistingLight = existingLight != null;
            if (!hasExistingLight && ownedLight == null)
            {
                var lightObject = new GameObject("Emissive Spill Light") { hideFlags = HideFlags.DontSave };
                lightObject.transform.SetParent(transform, false);
                ownedLight = lightObject.AddComponent<Light>();
                ownedLight.enabled = false;
#if UNITY_EDITOR
                ownedLight.lightmapBakeType = LightmapBakeType.Realtime;
#endif
                ownedLight.bounceIntensity = 0f;
            }

            if (hasExistingLight && ownedLight != null)
                ownedLight.enabled = false;
            Light light = hasExistingLight ? existingLight : ownedLight;
            float visibility = Mathf.SmoothStep(0f, 1f, fadeProgress);
            if (!hasExistingLight)
            {
                Transform anchor = lightAnchor != null ? lightAnchor : transform;
                ownedLight.gameObject.layer = sourceLayer;
                light.type = lightType;
                light.transform.SetPositionAndRotation(sourcePosition, Quaternion.LookRotation(anchor.TransformDirection(localDirection), anchor.up));
                light.range = sourceRange;
                light.spotAngle = spotAngle;
                light.innerSpotAngle = spotAngle * 0.75f;
                light.intensity = intensity * visibility;
            }
            // Authored lights already animate their intensity; keep short flashes at their full source color.
            light.color = sourceColor;
            light.cullingMask = affectedLayers.value & ~(1 << PreviewLayer);
            light.renderMode = LightRenderMode.ForcePixel;
            light.shadows = LightShadows.None;
            bool canCastShadows;
            light.enabled = Context != null && Context.TryUseLight(light, false, out canCastShadows);
        }

        private void DisableLight()
        {
            fadeProgress = 0f;
            if (existingLight != null)
                existingLight.enabled = false;
            if (ownedLight != null)
                ownedLight.enabled = false;
        }

        private void ClearOwnedLight()
        {
            if (ownedLight != null)
            {
                if (Application.isPlaying)
                    Destroy(ownedLight.gameObject);
                else
                    DestroyImmediate(ownedLight.gameObject);
                ownedLight = null;
            }
        }

        private static void DisableLights()
        {
            for (int i = 0; i < Sources.Count; ++i)
                if (Sources[i] != null)
                    Sources[i].DisableLight();
        }

        private static void Unsubscribe()
        {
            Camera.onPreCull -= OnCameraPreCull;
            VisualEnvironmentController.OnReleasing -= OnEnvironmentRelease;
            EmissiveHaloCapture.ClearAll();
            refreshedFrame = -1;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            Unsubscribe();
            for (int i = 0; i < Sources.Count; ++i)
            {
                if (Sources[i] == null)
                    continue;
                Sources[i].DisableLight();
                Sources[i].ClearOwnedLight();
            }
            Sources.Clear();
            for (int i = 0; i < MaximumLights; ++i)
                Nearest[i] = null;
        }
    }
}
