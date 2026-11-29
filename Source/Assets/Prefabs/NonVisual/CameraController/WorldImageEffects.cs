using System;
using UnityEngine;
using UnityEngine.Rendering;



namespace CrazePath
{
    /// <summary>Renders contact AO before transparency, then world ink, tonal bands and colored emission before Beautify.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class WorldImageEffects : MonoBehaviour
    {
        [Serializable]
        public sealed class Settings
        {
            [Range(0f, 2f)] public float occlusion = 1.2f;
            [Range(0.1f, 2f)] public float occlusionRadius = 0.7f;
            [Range(0.005f, 0.1f)] public float occlusionBias = 0.025f;
            [Range(0f, 1f)] public float outlineIntensity = 0.65f;
            public Color outlineColor = new Color(0.14f, 0.16f, 0.2f, 1f);
            [Range(0.5f, 3f)] public float outlineWidth = 2f;
            public float depthThreshold = 0.007f;
            public float normalThreshold = 0.35f;
            [Range(0f, 1f)] public float posterization = 0.14f;
            [Range(4, 32)] public int tonalSteps = 16;
            [Range(0f, 5f)] public float haloStrength = 2.8f;
            [Range(0.5f, 2f)] public float haloRadius = 1.25f;
        }

        private static readonly int AOTarget = Shader.PropertyToID("_WorldAOTarget");
        private static readonly int AOBlur = Shader.PropertyToID("_WorldAOBlur");
        private static readonly int SceneCopy = Shader.PropertyToID("_WorldSceneCopy");

        private Camera sourceCamera;
        private Settings settings;
        private Material aoMaterial;
        private Material styleMaterial;
        private Material haloMaterial;
        private WorldGeometryCapture geometry;
        private EmissiveHaloCapture emission;
        private CommandBuffer aoCommands;
        private CommandBuffer emissionCommands;



        #region MonoBehaviour Methods
        private void OnEnable()
        {
            sourceCamera = GetComponent<Camera>();
            aoCommands = new CommandBuffer { name = "World contact occlusion" };
            emissionCommands = new CommandBuffer { name = "World visible emission" };
            sourceCamera.AddCommandBuffer(CameraEvent.BeforeForwardAlpha, aoCommands);
            if (settings != null)
            {
                aoMaterial = CreateMaterial("Hidden/CrazePath/ComicAmbientOcclusion");
                styleMaterial = CreateMaterial("Hidden/CrazePath/ComicStyle");
                haloMaterial = CreateMaterial("Hidden/CrazePath/EmissiveHalo");
                emission = new EmissiveHaloCapture();
            }
        }

        private void OnDisable()
        {
            ReleaseResources();
        }

        private void OnPreCull()
        {
            if (aoCommands == null)
                return;
            aoCommands.Clear();
            if (settings == null || settings.occlusion <= 0f)
                return;
            RenderTexture captured = CaptureGeometry(sourceCamera.pixelWidth, sourceCamera.pixelHeight);
            if (captured == null)
                return;
            int width = Mathf.Max(1, (sourceCamera.pixelWidth + 1) / 2);
            int height = Mathf.Max(1, (sourceCamera.pixelHeight + 1) / 2);
            Matrix4x4 projection = sourceCamera.projectionMatrix;
            aoMaterial.SetTexture("_ComicGeometry", captured);
            aoMaterial.SetVector("_AOSettings", new Vector4(settings.occlusion, settings.occlusionRadius, settings.occlusionBias, 0f));
            aoMaterial.SetVector("_AOSize", new Vector4(1f / width, 1f / height, width, height));
            aoMaterial.SetVector("_ProjectionScale", new Vector4(1f / projection.m00, 1f / projection.m11, projection.m02, projection.m12));
            aoMaterial.SetVector("_ProjectionOffset", new Vector4(projection.m03, projection.m13, sourceCamera.orthographic ? 1f : 0f, sourceCamera.farClipPlane));
            RenderTextureFormat aoFormat = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8) ? RenderTextureFormat.R8 : RenderTextureFormat.ARGB32;
            aoCommands.GetTemporaryRT(SceneCopy, sourceCamera.pixelWidth, sourceCamera.pixelHeight, 0, FilterMode.Bilinear, RenderTextureFormat.DefaultHDR);
            aoCommands.GetTemporaryRT(AOTarget, width, height, 0, FilterMode.Bilinear, aoFormat, RenderTextureReadWrite.Linear);
            aoCommands.GetTemporaryRT(AOBlur, width, height, 0, FilterMode.Bilinear, aoFormat, RenderTextureReadWrite.Linear);
            aoCommands.Blit(BuiltinRenderTextureType.CameraTarget, SceneCopy);
            aoCommands.Blit(SceneCopy, AOTarget, aoMaterial, 0);
            aoCommands.SetGlobalVector("_BlurDirection", new Vector4(1f / width, 0f, 0f, 0f));
            aoCommands.Blit(AOTarget, AOBlur, aoMaterial, 1);
            aoCommands.SetGlobalVector("_BlurDirection", new Vector4(0f, 1f / height, 0f, 0f));
            aoCommands.Blit(AOBlur, AOTarget, aoMaterial, 1);
            aoCommands.SetGlobalTexture("_ComicAO", AOTarget);
            aoCommands.Blit(SceneCopy, BuiltinRenderTextureType.CameraTarget, aoMaterial, 2);
            aoCommands.ReleaseTemporaryRT(SceneCopy);
            aoCommands.ReleaseTemporaryRT(AOTarget);
            aoCommands.ReleaseTemporaryRT(AOBlur);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (settings == null)
            {
                Graphics.Blit(source, destination);
                return;
            }
            RenderTexture styled = null, half = null, blur = null, scratch = null;
            try
            {
                RenderTexture input = source;
                if (settings.outlineIntensity > 0f || settings.posterization > 0f)
                {
                    RenderTexture captured = CaptureGeometry(source.width, source.height);
                    styleMaterial.SetTexture("_ComicGeometry", captured != null ? (Texture)captured : Texture2D.blackTexture);
                    styleMaterial.SetTexture("_ComicOutlineMask", captured != null ? (Texture)geometry.OutlineMask : Texture2D.blackTexture);
                    styleMaterial.SetColor("_OutlineColor", settings.outlineColor);
                    styleMaterial.SetVector("_OutlineSettings", new Vector4(captured != null ? settings.outlineIntensity : 0f, settings.outlineWidth * source.height / 1080f, settings.depthThreshold, settings.normalThreshold));
                    styleMaterial.SetVector("_TonalSettings", new Vector4(settings.posterization, settings.tonalSteps, sourceCamera.farClipPlane, 0f));
                    styled = RenderTexture.GetTemporary(source.width, source.height, 0, source.format);
                    Graphics.Blit(source, styled, styleMaterial, 0);
                    input = styled;
                }
                emissionCommands.Clear();
                RenderTexture mask = settings.haloStrength > 0f ? emission.Capture(sourceCamera, source.width, source.height, emissionCommands, EmissiveSpillLight.ActiveSources) : null;
                Graphics.ExecuteCommandBuffer(emissionCommands);
                if (mask != null)
                {
                    half = RenderTexture.GetTemporary(Mathf.Max(1, source.width / 2), Mathf.Max(1, source.height / 2), 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                    blur = RenderTexture.GetTemporary(Mathf.Max(1, source.width / 4), Mathf.Max(1, source.height / 4), 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                    scratch = RenderTexture.GetTemporary(blur.width, blur.height, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                    half.filterMode = blur.filterMode = scratch.filterMode = FilterMode.Bilinear;
                    haloMaterial.SetVector("_HaloSettings", new Vector4(settings.haloStrength, settings.haloRadius * source.height / 1080f, 0f, 0f));
                    haloMaterial.SetTexture("_EmissionMask", mask);
                    Graphics.Blit(mask, half, haloMaterial, 0);
                    Graphics.Blit(half, blur, haloMaterial, 0);
                    Graphics.Blit(blur, scratch, haloMaterial, 1);
                    Graphics.Blit(scratch, blur, haloMaterial, 2);
                    haloMaterial.SetTexture("_HaloTex", blur);
                    Graphics.Blit(input, destination, haloMaterial, 3);
                }
                else
                    Graphics.Blit(input, destination);
            }
            finally
            {
                if (styled != null) RenderTexture.ReleaseTemporary(styled);
                if (half != null) RenderTexture.ReleaseTemporary(half);
                if (blur != null) RenderTexture.ReleaseTemporary(blur);
                if (scratch != null) RenderTexture.ReleaseTemporary(scratch);
                RenderTexture.active = destination;
            }
        }

        #endregion

        #region Public Methods
        public void Configure(Settings configuration)
        {
            Clear();
            settings = configuration;
            enabled = configuration.occlusion > 0f || configuration.outlineIntensity > 0f || configuration.posterization > 0f || configuration.haloStrength > 0f;
        }

        public void Clear()
        {
            enabled = false;
            ReleaseResources();
            settings = null;
        }

        #endregion

        private RenderTexture CaptureGeometry(int width, int height)
        {
            if (geometry == null)
                geometry = WorldGeometryCapture.Retain(sourceCamera);
            return geometry.Capture(width, height);
        }

        private static Material CreateMaterial(string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null || !shader.isSupported)
                throw new InvalidOperationException("Required world shader is unavailable: " + shaderName);
            return new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        private void ReleaseResources()
        {
            if (sourceCamera != null && aoCommands != null)
                sourceCamera.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha, aoCommands);
            aoCommands?.Release();
            emissionCommands?.Release();
            aoCommands = emissionCommands = null;
            geometry?.Release();
            geometry = null;
            emission?.Release();
            emission = null;
            if (aoMaterial != null) Destroy(aoMaterial);
            if (styleMaterial != null) Destroy(styleMaterial);
            if (haloMaterial != null) Destroy(haloMaterial);
            aoMaterial = styleMaterial = haloMaterial = null;
        }
    }
}
