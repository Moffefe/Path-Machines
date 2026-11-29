using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    /// <summary>
    /// Registers an authored flat reflective face without creating materials or running an object update loop.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Renderer))]
    public sealed class PlanarReflectionSurface : MonoBehaviour
    {
        internal static readonly List<PlanarReflectionSurface> ActiveSurfaces = new List<PlanarReflectionSurface>(64);
        private static readonly int TextureID = Shader.PropertyToID("_PlanarReflectionTexture");
        private static readonly int MatrixID = Shader.PropertyToID("_PlanarReflectionVP");
        private static readonly int EnabledID = Shader.PropertyToID("_PlanarReflectionEnabled");
        private static readonly int PlaneID = Shader.PropertyToID("_PlanarReflectionPlane");
        private static readonly int MaximumMipID = Shader.PropertyToID("_PlanarReflectionMaxMip");

        public Renderer TargetRenderer { get { return targetRenderer; } }
        public Vector3 WorldPoint { get { return transform.TransformPoint(localPoint); } }
        public Vector3 WorldNormal { get { return transform.worldToLocalMatrix.transpose.MultiplyVector(localNormal).normalized; } }
        public int Priority { get { return priority; } }
        public bool RoughSurface { get { return roughSurface; } }
        internal int CaptureVersion { get; private set; }

        [SerializeField] [Tooltip("A point on the reflective face in this object's local coordinates.")] private Vector3 localPoint;
        [SerializeField] [Tooltip("The local normal pointing out of the visible reflective face.")] private Vector3 localNormal = Vector3.forward;
        [SerializeField] [Tooltip("Mirrors should have a higher capture priority than decorative window glass.")] private int priority;
        [SerializeField] [Tooltip("Generate a filtered reflection pyramid for rough wet stone. Leave disabled for mirrors and glass.")] private bool roughSurface;

        private Renderer targetRenderer;
        private MaterialPropertyBlock propertyBlock;
        private bool hasReflection;



        #region MonoBehaviour Methods
        private void Awake()
        {
            targetRenderer = GetComponent<Renderer>();
            propertyBlock = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            if (Application.isPlaying && !ActiveSurfaces.Contains(this))
                ActiveSurfaces.Add(this);
        }

        private void OnDisable()
        {
            ActiveSurfaces.Remove(this);
            ClearReflection();
        }

        private void OnValidate()
        {
            localNormal = localNormal.sqrMagnitude > 0.0001f ? localNormal.normalized : Vector3.forward;
        }
        #endregion

        #region Public Methods
        internal void SetReflection(RenderTexture texture, Matrix4x4 viewProjection, Vector4 plane, int captureVersion)
        {
            targetRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetTexture(TextureID, texture);
            propertyBlock.SetMatrix(MatrixID, viewProjection);
            propertyBlock.SetVector(PlaneID, plane);
            propertyBlock.SetFloat(MaximumMipID, texture.mipmapCount - 1);
            propertyBlock.SetFloat(EnabledID, 1f);
            targetRenderer.SetPropertyBlock(propertyBlock);
            CaptureVersion = captureVersion;
            hasReflection = true;
        }

        internal void ClearReflection()
        {
            if (!hasReflection || targetRenderer == null)
                return;

            targetRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(EnabledID, 0f);
            propertyBlock.SetTexture(TextureID, Texture2D.blackTexture);
            targetRenderer.SetPropertyBlock(propertyBlock);
            CaptureVersion = 0;
            hasReflection = false;
        }
        #endregion

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            ActiveSurfaces.Clear();
        }
    }
}
