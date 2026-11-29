using UnityEngine;



namespace CrazePath
{
    /// <summary>
    /// Fits the baked garden behind the world camera using the same centered crop as menu framing.
    /// Per-renderer properties keep the image material unchanged in the editor and at runtime.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshRenderer), typeof(MeshFilter))]
    public sealed class MenuBackdrop : MonoBehaviour
    {
        private static readonly int UvRectID = Shader.PropertyToID("_UvRect");

        [SerializeField] [Min(1f)] [Tooltip("Camera-space distance of the image, behind both menu characters.")] private float distance = 80f;

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock properties;



        #region Event Handlers
        private void OnCameraPreCull(Camera source)
        {
            if (Application.IsPlaying(gameObject) && source.GetComponentInParent<CameraController>() != null)
                Refresh(source);
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            properties = new MaterialPropertyBlock();
            Camera.onPreCull += OnCameraPreCull;
        }

        private void OnDisable()
        {
            Camera.onPreCull -= OnCameraPreCull;
        }

        private void OnValidate()
        {
            distance = Mathf.Max(1f, distance);
        }
        #endregion

        #region Public Methods
        public void Refresh(Camera source)
        {
            // Asset assignment can be incomplete while this component is being created in the editor.
            if (meshRenderer.sharedMaterial == null || meshRenderer.sharedMaterial.mainTexture == null)
                return;

            Texture image = meshRenderer.sharedMaterial.mainTexture;
            float imageAspect = (float)image.width / image.height;
            float aspect = source.aspect;
            Vector2 visible = aspect < imageAspect ? new Vector2(aspect / imageAspect, 1f) : new Vector2(1f, imageAspect / aspect);
            float depth = Mathf.Clamp(distance, source.nearClipPlane + 1f, source.farClipPlane * 0.95f);
            float height = 2f * depth * Mathf.Tan(source.fieldOfView * Mathf.Deg2Rad * 0.5f);
            transform.SetPositionAndRotation(source.transform.position + source.transform.forward * depth, source.transform.rotation);
            transform.localScale = new Vector3(height * aspect, height, 1f);
            properties.SetVector(UvRectID, new Vector4((1f - visible.x) * 0.5f, (1f - visible.y) * 0.5f, visible.x, visible.y));
            meshRenderer.SetPropertyBlock(properties);
        }
        #endregion
    }
}
