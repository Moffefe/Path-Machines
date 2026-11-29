using UnityEngine;



namespace CrazePath
{
    /// <summary>Executes environment lighting and restores the scene baseline when its owner releases it.</summary>
    public class LightController : Singleton<LightController>
    {
        private static readonly int ReflectionAttenuationID = Shader.PropertyToID("_CrazePathReflectionAttenuation");

        public Light Light
        {
            get;
            private set;
        }
        public Transform Target
        {
            get;
            private set;
        }
        public PathFollower PathFollower
        {
            get;
            private set;
        }



        internal void ApplySettings(VisualLightingSettings settings)
        {
            this.settings                   = settings;
            Light.color                     = settings.color;
            Light.intensity                 = settings.intensity;
            if (settings.useWorldDirection)
                transform.rotation = Quaternion.Euler(settings.angles.x, settings.angles.y, 0f);
            RenderSettings.ambientLight     = settings.ambientLight;
            RenderSettings.ambientIntensity = settings.ambientIntensity;
            RenderSettings.ambientMode = settings.useAmbientGradient ? UnityEngine.Rendering.AmbientMode.Trilight : UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientSkyColor = settings.ambientSkyColor;
            RenderSettings.ambientEquatorColor = settings.ambientEquatorColor;
            RenderSettings.ambientGroundColor = settings.ambientGroundColor;
            Light.shadowStrength = settings.shadowStrength;
            Light.shadowBias = settings.shadowBias;
            Light.shadowNormalBias = settings.shadowNormalBias;
            Shader.SetGlobalFloat(ReflectionAttenuationID, Mathf.Clamp01(settings.reflectionAttenuation));
            RenderSettings.fog = settings.useFog;
            RenderSettings.fogColor = settings.fogColor;
            RenderSettings.fogStartDistance = settings.fogStartDistance;
            RenderSettings.fogEndDistance = Mathf.Max(settings.fogStartDistance + 1f, settings.fogEndDistance);
            RenderSettings.fogMode = FogMode.Linear;
        }

        internal void Clear()
        {
            if (settings != null)
            {
                ApplySettings(sceneSettings);
                RenderSettings.ambientMode = sceneAmbientMode;
                RenderSettings.fogMode = sceneFogMode;
                transform.rotation = sceneRotation;
            }
            settings = null;
            ResetTargets();
            Shader.SetGlobalFloat(ReflectionAttenuationID, 0f);
        }

        public void Follow(Transform target)
        {
            ResetTargets();
            Target = target;
            Lerp(1f);
        }

        public void Follow(PathFollower pathFollower)
        {
            ResetTargets();
            PathFollower = pathFollower;
            Lerp(1f);
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        private VisualLightingSettings settings;
        private VisualLightingSettings sceneSettings;
        private UnityEngine.Rendering.AmbientMode sceneAmbientMode;
        private FogMode sceneFogMode;
        private Quaternion sceneRotation;



        protected override void Awake()
        {
            Light = GetComponent<Light>();
            sceneAmbientMode = RenderSettings.ambientMode;
            sceneFogMode = RenderSettings.fogMode;
            sceneRotation = transform.rotation;
            sceneSettings = new VisualLightingSettings
            {
                color = Light.color,
                intensity = Light.intensity,
                ambientLight = RenderSettings.ambientLight,
                ambientIntensity = RenderSettings.ambientIntensity,
                ambientSkyColor = RenderSettings.ambientSkyColor,
                ambientEquatorColor = RenderSettings.ambientEquatorColor,
                ambientGroundColor = RenderSettings.ambientGroundColor,
                shadowStrength = Light.shadowStrength,
                shadowBias = Light.shadowBias,
                shadowNormalBias = Light.shadowNormalBias,
                useFog = RenderSettings.fog,
                fogColor = RenderSettings.fogColor,
                fogStartDistance = RenderSettings.fogStartDistance,
                fogEndDistance = RenderSettings.fogEndDistance
            };
            base.Awake();
        }

        private void OnEnable()
        {
            Shader.SetGlobalFloat(ReflectionAttenuationID, settings != null ? Mathf.Clamp01(settings.reflectionAttenuation) : 0f);
        }

        private void OnDisable()
        {
            Clear();
        }

        void Update()
        {
            if (settings != null)
                Lerp(Time.deltaTime * settings.directionFollowSpeed);
        }

        private void ResetTargets()
        {
            Target       = null;
            PathFollower = null;
        }

        private void Lerp(float t)
        {
            if (settings == null)
                return;

            Vector3 euler = Vector3.zero;

            if (settings.useWorldDirection)
                euler = new Vector3(settings.angles.x, settings.angles.y, 0f);
            else if (Target != null)
            {
                euler   = Target.rotation.eulerAngles;
                euler.x = settings.angles.x;
                euler.y += settings.angles.y;
                euler.z = 0f;
            }
            else if (PathFollower != null)
            {
                Vector3 from = PathFollower.index > 0 ? PathFollower.path.Points[PathFollower.index - 1] : PathFollower.transform.position;
                Vector3 to   = PathFollower.path.Points[PathFollower.index];

                euler   = Quaternion.LookRotation(to - from).eulerAngles;
                euler.x = settings.angles.x;
                euler.y += settings.angles.y;
                euler.z = 0f;
            }

            var targetRotation = Quaternion.Euler(euler);
            if (Quaternion.Angle(transform.rotation, targetRotation) > settings.directionDeadZone)
                transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, t);
        }
    }
}
