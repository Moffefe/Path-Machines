using UnityEngine;



namespace CrazePath
{
    /// <summary>Supplies depth and bounded integration quality to a reusable local mist volume, with optional ground wisps.</summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class LocalGroundMist : MonoBehaviour
    {
        private static readonly int SampleCountID = Shader.PropertyToID("_SampleCount");
        private static readonly int BaseHeightID = Shader.PropertyToID("_BaseHeight");

        [SerializeField] [Tooltip("Unit-box renderer using the shared local ground mist shader.")] private MeshRenderer volume;
        [SerializeField] [Tooltip("Optional world-space drifting particles; their shader fades against scene depth.")] private ParticleSystem wisps;
        [SerializeField] [Range(4, 10)] private int desktopSteps = 10;
        [SerializeField] [Range(4, 10)] private int mobileSteps = 4;

        private MaterialPropertyBlock properties;
        private bool needsParticleStart;



        #region Event Handlers
        private void OnCameraPreCull(Camera camera)
        {
            bool isWorldCamera = camera.cameraType == CameraType.Game || camera.cameraType == CameraType.SceneView || camera.cameraType == CameraType.Reflection;
            if (isWorldCamera && volume != null && volume.enabled && (camera.cullingMask & (1 << volume.gameObject.layer)) != 0)
                camera.depthTextureMode |= DepthTextureMode.Depth;
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            properties = new MaterialPropertyBlock();
            Camera.onPreCull += OnCameraPreCull;
            needsParticleStart = Application.isPlaying;
            Refresh(false);
        }

        private void OnDisable()
        {
            Camera.onPreCull -= OnCameraPreCull;
            needsParticleStart = false;
            if (wisps != null)
                wisps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void OnValidate()
        {
            desktopSteps = Mathf.Clamp(desktopSteps, 4, 10);
            mobileSteps = Mathf.Clamp(mobileSteps, 4, desktopSteps);
        }

        private void LateUpdate()
        {
            if (needsParticleStart)
                Refresh();
        }
        #endregion

        #region Public Methods
        public void Refresh(bool startParticles = true)
        {
            if (properties == null)
                properties = new MaterialPropertyBlock();
            if (volume != null)
            {
                volume.GetPropertyBlock(properties);
                properties.SetFloat(SampleCountID, Application.isMobilePlatform ? mobileSteps : desktopSteps);
                volume.SetPropertyBlock(properties);
            }
            if (wisps != null)
            {
                var renderer = wisps.GetComponent<ParticleSystemRenderer>();
                renderer.GetPropertyBlock(properties);
                properties.SetFloat(BaseHeightID, volume != null ? volume.bounds.min.y : transform.position.y);
                renderer.SetPropertyBlock(properties);
                // A pooled owner positions the volume before starting world-space prewarm.
                if (startParticles && Application.isPlaying && !wisps.isPlaying)
                    wisps.Play();
            }
            if (startParticles)
                needsParticleStart = false;
        }
        #endregion
    }
}
