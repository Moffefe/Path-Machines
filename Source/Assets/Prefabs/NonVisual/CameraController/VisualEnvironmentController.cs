using System;
using BeautifyEffect;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Owns shared rendering and coordinates prepared, active and released local presentation.</summary>
    [DefaultExecutionOrder(-80)]
    [RequireComponent(typeof(CameraController), typeof(EnvironmentReflections), typeof(PlanarReflections))]
    public sealed class VisualEnvironmentController : Singleton<VisualEnvironmentController>
    {
        public static event Action OnReleasing;
        public static VisualEnvironmentContext Current { get; private set; }

        [Header("Windows rendering limits")]
        [SerializeField] [Min(1)] [Tooltip("Shared limit across window, lamp, accent and emissive lights.")] private int maximumLocalLights = 128;
        [SerializeField] [Min(0)] private int maximumShadowLights = 64;

        private CameraController cameraController;
        private EnvironmentReflections environmentReflections;
        private PlanarReflections planarReflections;
        private ContactSoftShadows directionalShadows;
        private WorldImageEffects worldEffects;
        private Beautify beautify;
        private Color previousBackground;
        private CameraClearFlags previousClearFlags;
        private float previousFarClip;
        private DepthTextureMode previousDepthMode;
        private bool previousHdr;
        private bool previousMsaa;



        protected override void Awake()
        {
            cameraController = GetComponent<CameraController>();
            environmentReflections = GetComponent<EnvironmentReflections>();
            planarReflections = GetComponent<PlanarReflections>();
            directionalShadows = GetComponent<ContactSoftShadows>();
            worldEffects = cameraController.Camera.GetComponent<WorldImageEffects>();
            beautify = cameraController.Camera.GetComponent<Beautify>();
            previousBackground = cameraController.Camera.backgroundColor;
            previousClearFlags = cameraController.Camera.clearFlags;
            previousFarClip = cameraController.Camera.farClipPlane;
            previousDepthMode = cameraController.Camera.depthTextureMode;
            previousHdr = cameraController.Camera.allowHDR;
            previousMsaa = cameraController.Camera.allowMSAA;
            base.Awake();
            Release();
        }

        private void OnDisable()
        {
            Release();
        }

        public void Prepare(VisualEnvironmentProfile profile, Transform target, Transform lightAnchor, PathFollower pathFollower = null, Transform reflectionExclusion = null)
        {
            if (profile == null || profile.beautify == null)
                throw new InvalidOperationException("The environment must have a complete visual profile and a Beautify profile.");
            Release();
            Current = new VisualEnvironmentContext(cameraController.Camera, target, reflectionExclusion, profile, maximumLocalLights, maximumShadowLights);
            LightController.Instance.ApplySettings(profile.lighting);
            if (pathFollower != null)
                LightController.Instance.Follow(pathFollower);
            else
                LightController.Instance.Follow(lightAnchor);
            cameraController.Camera.allowHDR = true;
            cameraController.Camera.allowMSAA = false;
            cameraController.Camera.clearFlags = CameraClearFlags.SolidColor;
            cameraController.Camera.backgroundColor = profile.cameraBackground;
            cameraController.Camera.farClipPlane = profile.cameraFarClip;
            cameraController.Camera.depthTextureMode = DepthTextureMode.Depth;
            worldEffects.Configure(profile.worldEffects);
            beautify.profile = profile.beautify;
            beautify.enabled = true;
            environmentReflections.Configure(profile.environmentReflections);
            planarReflections.Configure(profile.planarReflections);
            directionalShadows.Configure(profile.directionalShadows);
            foreach (VisualEnvironmentModule module in VisualEnvironmentModule.Modules.ToArray())
                if (module != null)
                    module.Prepare(Current);
        }

        public void Activate()
        {
            if (Current == null)
                throw new InvalidOperationException("Prepare the visual environment before activation.");
            Current.IsActive = true;
        }

        public void Release()
        {
            if (Current != null)
            {
                Current.IsActive = false;
                Current.IsReleased = true;
                OnReleasing?.Invoke();
                foreach (VisualEnvironmentModule module in VisualEnvironmentModule.Modules.ToArray())
                    if (module != null)
                        module.Release();
                Current = null;
            }
            if (environmentReflections != null) environmentReflections.enabled = false;
            if (planarReflections != null) planarReflections.enabled = false;
            if (directionalShadows != null) directionalShadows.enabled = false;
            if (worldEffects != null) worldEffects.Clear();
            if (beautify != null) beautify.enabled = false;
            if (cameraController != null)
            {
                cameraController.Camera.backgroundColor = previousBackground;
                cameraController.Camera.clearFlags = previousClearFlags;
                cameraController.Camera.farClipPlane = previousFarClip;
                cameraController.Camera.depthTextureMode = previousDepthMode;
                cameraController.Camera.allowHDR = previousHdr;
                cameraController.Camera.allowMSAA = previousMsaa;
            }
            if (LightController.InstanceExists) LightController.Instance.Clear();
            Shader.SetGlobalFloat("_CrazePathReflectionAttenuation", 0f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEnvironment()
        {
            Current = null;
            OnReleasing = null;
        }
    }
}
