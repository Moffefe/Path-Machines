using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;



namespace CrazePath
{
    /// <summary>
    /// Projects the current menu character pose onto a local ground patch and multiplies its shadow over the baked garden.
    /// Capture materials, textures and draw commands belong to this receiver and never override project shadow settings.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshRenderer), typeof(MeshFilter))]
    public sealed class MenuProjectedShadow : VisualEnvironmentModule
    {
        private static readonly int RegionID = Shader.PropertyToID("_Region");
        private static readonly int ProjectionID = Shader.PropertyToID("_Projection");
        private static readonly int BlurStepID = Shader.PropertyToID("_BlurStep");
        private static readonly int ShadowTextureID = Shader.PropertyToID("_ShadowTex");
        private static readonly int ContactID = Shader.PropertyToID("_Contact");
        private static readonly int ContactStrengthID = Shader.PropertyToID("_ContactStrength");

        [Header("Capture")]
        [SerializeField] [Tooltip("Menu-only silhouette and blur shader, explicitly referenced for player builds.")] private Shader captureShader;
        [SerializeField] [Range(256, 2048)] [Tooltip("Resolution of this character's silhouette mask.")] private int resolution = 1024;

        [Header("Ground receiver")]
        [SerializeField] [Tooltip("Ground patch dimensions in world X and Z.")] private Vector2 size = new Vector2(7f, 7f);
        [SerializeField] [Tooltip("Patch center offset from the character in world X and Z. Leave room along the shadow direction.")] private Vector2 centerOffset = new Vector2(-0.8f, -1.1f);
        [SerializeField] [Tooltip("Receiving surface height relative to the character anchor; zero places it at the feet.")] private float groundOffset;
        [SerializeField] [Range(0.01f, 0.25f)] [Tooltip("World-space softness of the projected silhouette.")] private float softness = 0.07f;
        [SerializeField] [Tooltip("Radii of the short contact shadow around the character anchor in world X and Z.")] private Vector2 contactRadius = new Vector2(0.5f, 0.65f);
        [SerializeField] [Range(0f, 1f)] [Tooltip("Additional grounding beneath the feet, independent of the long sun shadow.")] private float contactStrength = 0.28f;

        private Transform sourceRoot;
        private Transform groundAnchor;
        private Camera presentationCamera;
        private Light sunlight;
        private Renderer[] casters = System.Array.Empty<Renderer>();
        private int[] submeshCounts = System.Array.Empty<int>();
        private MeshRenderer receiver;
        private Material originalMaterial;
        private Material receiverMaterial;
        private Material captureMaterial;
        private RenderTexture shadowTexture;
        private RenderTexture blurTexture;
        private CommandBuffer commands;



        #region Event Handlers
        private void OnCameraPreCull(Camera source)
        {
            if (IsEnvironmentActive && source == presentationCamera && sourceRoot != null && groundAnchor != null && sunlight != null && sourceRoot.gameObject.activeInHierarchy)
                Refresh();
        }
        #endregion

        #region MonoBehaviour Methods
        private void Awake()
        {
            receiver = GetComponent<MeshRenderer>();
            originalMaterial = receiver.sharedMaterial;
            receiver.enabled = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Camera.onPreCull += OnCameraPreCull;
        }

        protected override void OnDisable()
        {
            Camera.onPreCull -= OnCameraPreCull;
            ClearSource();
            ClearCapture();
            base.OnDisable();
        }

        protected override void OnEnvironmentReleased()
        {
            ClearSource();
            ClearCapture();
        }

        private void OnValidate()
        {
            resolution = Mathf.ClosestPowerOfTwo(Mathf.Clamp(resolution, 256, 2048));
            size = new Vector2(Mathf.Max(1f, size.x), Mathf.Max(1f, size.y));
            contactRadius = new Vector2(Mathf.Max(0.01f, contactRadius.x), Mathf.Max(0.01f, contactRadius.y));
        }
        #endregion

        #region Public Methods
        public void SetSource(Transform character, Transform anchor, Camera camera, Light sun)
        {
            sourceRoot = character;
            groundAnchor = anchor;
            presentationCamera = camera;
            sunlight = sun;
            casters = character.GetComponentsInChildren<Renderer>(true).Where(element => element is MeshRenderer || element is SkinnedMeshRenderer).ToArray();
            submeshCounts = casters.Select(element => element.sharedMaterials.Length).ToArray();
        }

        public void ClearSource()
        {
            sourceRoot = null;
            groundAnchor = null;
            presentationCamera = null;
            sunlight = null;
            casters = System.Array.Empty<Renderer>();
            submeshCounts = System.Array.Empty<int>();
            if (receiver != null)
                receiver.enabled = false;
        }
        #endregion

        private void Refresh()
        {
            if (shadowTexture == null)
                RefreshCapture();

            Vector3 anchor = groundAnchor.position;
            float groundHeight = anchor.y + groundOffset;
            Vector3 center = new Vector3(anchor.x + centerOffset.x, groundHeight + 0.005f, anchor.z + centerOffset.y);
            Vector4 region = new Vector4(center.x, center.z, 1f / size.x, 1f / size.y);
            Vector3 direction = sunlight.transform.forward;
            // A sun below the horizon has no valid projection onto this horizontal ground patch.
            if (direction.y >= -0.01f)
            {
                receiver.enabled = false;
                return;
            }
            transform.SetPositionAndRotation(center, Quaternion.Euler(90f, 0f, 0f));
            transform.localScale = new Vector3(size.x, size.y, 1f);
            captureMaterial.SetVector(RegionID, region);
            captureMaterial.SetVector(ProjectionID, new Vector4(direction.x / direction.y, direction.z / direction.y, groundHeight, 0f));
            receiverMaterial.SetVector(RegionID, region);
            receiverMaterial.SetVector(ContactID, new Vector4(anchor.x, anchor.z, 1f / contactRadius.x, 1f / contactRadius.y));
            receiverMaterial.SetFloat(ContactStrengthID, contactStrength);

            // Draw only the bound character. Union blending prevents its overlapping body parts from darkening the mask repeatedly.
            commands.Clear();
            commands.SetRenderTarget(shadowTexture);
            commands.ClearRenderTarget(false, true, Color.clear);
            for (int i = 0; i < casters.Length; ++i)
            {
                Renderer caster = casters[i];
                if (caster == null || !caster.enabled || !caster.gameObject.activeInHierarchy)
                    continue;
                for (int submesh = 0; submesh < submeshCounts[i]; ++submesh)
                    commands.DrawRenderer(caster, captureMaterial, submesh, 0);
            }

            RenderTexture previousActive = RenderTexture.active;
            try
            {
                Graphics.ExecuteCommandBuffer(commands);
                captureMaterial.SetVector(BlurStepID, new Vector4(softness / size.x, 0f, 0f, 0f));
                Graphics.Blit(shadowTexture, blurTexture, captureMaterial, 1);
                captureMaterial.SetVector(BlurStepID, new Vector4(0f, softness / size.y, 0f, 0f));
                Graphics.Blit(blurTexture, shadowTexture, captureMaterial, 1);
            }
            finally
            {
                RenderTexture.active = previousActive;
            }
            receiver.enabled = true;
        }

        private void RefreshCapture()
        {
            shadowTexture = new RenderTexture(resolution, resolution, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = name + " Mask", hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            blurTexture = new RenderTexture(resolution, resolution, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = name + " Blur", hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            shadowTexture.Create();
            blurTexture.Create();
            captureMaterial = new Material(captureShader) { hideFlags = HideFlags.DontSave };
            receiverMaterial = new Material(originalMaterial) { hideFlags = HideFlags.DontSave };
            receiverMaterial.SetTexture(ShadowTextureID, shadowTexture);
            receiver.sharedMaterial = receiverMaterial;
            commands = new CommandBuffer { name = name + " Capture" };
        }

        private void ClearCapture()
        {
            if (receiver != null)
                receiver.sharedMaterial = originalMaterial;
            if (commands != null)
                commands.Release();
            commands = null;
            if (shadowTexture != null)
            {
                shadowTexture.Release();
                Destroy(shadowTexture);
            }
            if (blurTexture != null)
            {
                blurTexture.Release();
                Destroy(blurTexture);
            }
            if (receiverMaterial != null)
                Destroy(receiverMaterial);
            if (captureMaterial != null)
                Destroy(captureMaterial);
            shadowTexture = null;
            blurTexture = null;
            receiverMaterial = null;
            captureMaterial = null;
        }
    }
}
