using System;
using BeautifyEffect;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Complete shared rendering settings for one menu or gameplay environment.</summary>
    [CreateAssetMenu(menuName = "Path Machines/Visual Environment Profile")]
    public sealed class VisualEnvironmentProfile : ScriptableObject
    {
        [Header("World lighting")]
        public VisualLightingSettings lighting = new VisualLightingSettings();
        [Header("Camera effects")]
        public Color cameraBackground = new Color(0.192f, 0.302f, 0.475f, 1f);
        [Min(1f)] public float cameraFarClip = 1000f;
        public BeautifyProfile beautify;
        public WorldImageEffects.Settings worldEffects = new WorldImageEffects.Settings();
        [Header("Shared shadows and reflections")]
        public ContactSoftShadows.Settings directionalShadows = new ContactSoftShadows.Settings();
        public EnvironmentReflections.Settings environmentReflections = new EnvironmentReflections.Settings();
        public PlanarReflections.Settings planarReflections = new PlanarReflections.Settings();



        private void OnValidate()
        {
            if (beautify == null)
                Debug.LogError("A visual environment requires an explicit Beautify profile.", this);
            lighting.shadowStrength = Mathf.Clamp01(lighting.shadowStrength);
            lighting.reflectionAttenuation = Mathf.Clamp01(lighting.reflectionAttenuation);
            lighting.fogEndDistance = Mathf.Max(lighting.fogStartDistance + 1f, lighting.fogEndDistance);
            cameraFarClip = Mathf.Max(1f, cameraFarClip);
            environmentReflections.resolution = Mathf.Clamp(Mathf.ClosestPowerOfTwo(environmentReflections.resolution), 32, 256);
            environmentReflections.refreshInterval = Mathf.Max(0.01f, environmentReflections.refreshInterval);
            environmentReflections.blendDuration = Mathf.Max(0.01f, environmentReflections.blendDuration);
            environmentReflections.captureRadius = Mathf.Max(10f, environmentReflections.captureRadius);
            planarReflections.maximumCaptures = Mathf.Clamp(planarReflections.maximumCaptures, 1, 2);
            planarReflections.resolutionScale = Mathf.Clamp(planarReflections.resolutionScale, 0.25f, 1f);
            planarReflections.maximumDimension = Mathf.Clamp(planarReflections.maximumDimension, 256, 2048);
            directionalShadows.maximumPenumbra = Mathf.Max(directionalShadows.minimumPenumbra, directionalShadows.maximumPenumbra);
        }
    }

    /// <summary>Art direction of the shared main light, ambient fill, fog and reflection gain.</summary>
    [Serializable]
    public sealed class VisualLightingSettings
    {
        public Color color = Color.white;
        [Min(0f)] public float intensity = 1f;
        public Vector2 angles = new Vector2(40f, 30f);
        [Tooltip("Keep the main light fixed in world space instead of following road bends.")] public bool useWorldDirection;
        [Min(0f)] public float directionFollowSpeed = 0.04f;
        [Min(0f)] public float directionDeadZone = 5f;
        public Color ambientLight = Color.gray;
        [Min(0f)] public float ambientIntensity = 1f;
        public bool useAmbientGradient;
        public Color ambientSkyColor = Color.gray;
        public Color ambientEquatorColor = Color.gray;
        public Color ambientGroundColor = Color.gray;
        [Range(0f, 1f)] public float reflectionAttenuation;
        [Range(0f, 1f)] public float shadowStrength = 1f;
        [Min(0f)] public float shadowBias = 0.05f;
        [Min(0f)] public float shadowNormalBias = 0.4f;
        public bool useFog;
        public Color fogColor = new Color(0.035f, 0.065f, 0.1f);
        [Min(0f)] public float fogStartDistance = 32f;
        [Min(1f)] public float fogEndDistance = 110f;
    }
}
