using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    /// <summary>
    /// Shares one stencil-aware depth/normal capture and material outline mask per world camera.
    /// Each renderer retains a reference and releases it with its owning renderer.
    /// </summary>
    internal sealed class WorldGeometryCapture
    {
        private static readonly Dictionary<Camera, WorldGeometryCapture> Captures = new Dictionary<Camera, WorldGeometryCapture>();

        public Camera SourceCamera { get; private set; }
        public RenderTexture OutlineMask { get; private set; }

        private Shader shader;
        private Camera camera;
        private RenderTexture texture;
        private RenderBuffer[] colorBuffers;
        private int references;
        private int capturedFrame = -1;
        private Matrix4x4 capturedView;
        private Matrix4x4 capturedProjection;



        public static WorldGeometryCapture Retain(Camera source)
        {
            if (!Captures.TryGetValue(source, out WorldGeometryCapture capture))
            {
                capture = new WorldGeometryCapture { SourceCamera = source, shader = Shader.Find("Hidden/CrazePath/ComicGeometry") };
                Captures.Add(source, capture);
            }
            capture.references++;
            return capture;
        }

        public RenderTexture Capture(int width, int height)
        {
            if (shader == null || !shader.isSupported)
                return null;

            if (camera == null)
            {
                var capture = new GameObject("Comic Geometry Camera") { hideFlags = HideFlags.HideAndDontSave };
                camera = capture.AddComponent<Camera>();
                camera.enabled = false;
            }

            bool shouldResize = texture == null || texture.width != width || texture.height != height;
            if (shouldResize)
            {
                camera.targetTexture = null;
                Object.Destroy(texture);
                Object.Destroy(OutlineMask);
                texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                {
                    name = "Comic Geometry",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    antiAliasing = 1
                };
                texture.Create();
                OutlineMask = new RenderTexture(width, height, 0, SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8) ? RenderTextureFormat.R8 : RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                {
                    name = "Comic Outline Exclusions",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    antiAliasing = 1
                };
                OutlineMask.Create();
                colorBuffers = new[] { texture.colorBuffer, OutlineMask.colorBuffer };
            }

            Matrix4x4 view = SourceCamera.worldToCameraMatrix;
            Matrix4x4 projection = SourceCamera.projectionMatrix;
            bool shouldCapture = shouldResize || capturedFrame != Time.frameCount || capturedView != view || capturedProjection != projection;
            if (shouldCapture)
            {
                camera.CopyFrom(SourceCamera);
                camera.enabled = false;
                camera.transform.SetPositionAndRotation(SourceCamera.transform.position, SourceCamera.transform.rotation);
                camera.targetTexture = texture;
                camera.rect = new Rect(0f, 0f, 1f, 1f);
                camera.worldToCameraMatrix = view;
                camera.projectionMatrix = projection;
                camera.renderingPath = RenderingPath.Forward;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.5f, 0.5f, 1f, 0f);
                camera.depthTextureMode = DepthTextureMode.None;
                camera.allowHDR = false;
                camera.allowMSAA = false;
                // Write the exclusion mask alongside geometry so AO keeps the same depths and normals.
                camera.SetTargetBuffers(colorBuffers, texture.depthBuffer);
                RenderTexture previous = RenderTexture.active;
                try
                {
                    camera.RenderWithShader(shader, "RenderType");
                }
                finally
                {
                    RenderTexture.active = previous;
                }
                capturedFrame = Time.frameCount;
                capturedView = view;
                capturedProjection = projection;
            }
            return texture;
        }

        public void Release()
        {
            references--;
            if (references == 0)
            {
                Captures.Remove(SourceCamera);
                if (camera != null)
                {
                    camera.targetTexture = null;
                    Object.Destroy(camera.gameObject);
                }
                Object.Destroy(texture);
                Object.Destroy(OutlineMask);
                OutlineMask = null;
                colorBuffers = null;
                camera = null;
                texture = null;
            }
        }
    }
}
