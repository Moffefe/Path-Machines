using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;



namespace CrazePath
{
    /// <summary>Captures emission against explicit scene depth, sharing opaque/cutout geometry with the other world effects.</summary>
    internal sealed class EmissiveHaloCapture
    {
        private const float MinimumScale = 0.0001f;
        private static readonly int EmissionIntensityID = Shader.PropertyToID("_EmissionIntensity");
        private static readonly List<EmissiveHaloCapture> Captures = new List<EmissiveHaloCapture>(2);

        private readonly HashSet<Renderer> emitters = new HashSet<Renderer>();
        private readonly Plane[] viewPlanes = new Plane[6];
        private WorldGeometryCapture geometryCapture;
        private RenderTexture texture;
        private Camera camera;



        internal RenderTexture Capture(Camera sourceCamera, int width, int height, CommandBuffer command, List<EmissiveSpillLight> sources)
        {
            emitters.Clear();
            GeometryUtility.CalculateFrustumPlanes(sourceCamera, viewPlanes);
            bool hasDraws = false;
            for (int sourceIndex = 0; sourceIndex < sources.Count; ++sourceIndex)
            {
                EmissiveSpillLight source = sources[sourceIndex];
                if (source == null || !source.isActiveAndEnabled || source.Emitters == null)
                    continue;
                Renderer[] renderers = source.Emitters;
                for (int i = 0; i < renderers.Length; ++i)
                {
                    Renderer emitter = renderers[i];
                    if (emitter == null || !emitter.enabled || emitter.forceRenderingOff || !emitter.gameObject.activeInHierarchy || (sourceCamera.cullingMask & (1 << emitter.gameObject.layer)) == 0 || !GeometryUtility.TestPlanesAABB(viewPlanes, emitter.bounds))
                        continue;
                    Vector3 scale = emitter.transform.lossyScale;
                    if (Mathf.Abs(scale.x) < MinimumScale || Mathf.Abs(scale.y) < MinimumScale || Mathf.Abs(scale.z) < MinimumScale)
                        continue;
                    Material material = emitter.sharedMaterial;
                    if (material == null || (source.EmissionShader != null && material.shader != source.EmissionShader) || !material.HasProperty(EmissionIntensityID) || material.GetFloat(EmissionIntensityID) <= 1f)
                        continue;
                    int maskPass = material.FindPass("EmissionMask");
                    int protectionPass = material.FindPass("EmissionProtection");
                    if (maskPass < 0 || protectionPass < 0 || emitters.Contains(emitter))
                        continue;

                    if (!hasDraws)
                    {
                        if (geometryCapture == null || camera != sourceCamera)
                        {
                            Release();
                            camera = sourceCamera;
                            geometryCapture = WorldGeometryCapture.Retain(camera);
                            Captures.Add(this);
                        }
                        RenderTexture geometry = geometryCapture.Capture(width, height);
                        if (geometry == null)
                            return null;
                        bool shouldResize = texture == null || texture.width != width || texture.height != height;
                        if (shouldResize)
                        {
                            Object.Destroy(texture);
                            texture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
                            {
                                name = "Visible Emission and Surface Protection",
                                hideFlags = HideFlags.HideAndDontSave,
                                filterMode = FilterMode.Bilinear,
                                wrapMode = TextureWrapMode.Clamp,
                                antiAliasing = 1
                            };
                            texture.Create();
                        }
                        // Use an explicit depth attachment; the image-effect source has no reusable depth attachment.
                        command.SetRenderTarget(new RenderTargetIdentifier(texture), new RenderTargetIdentifier(geometry));
                        command.ClearRenderTarget(false, true, Color.clear);
                        command.SetViewport(new Rect(0f, 0f, width, height));
                        command.SetViewProjectionMatrices(camera.worldToCameraMatrix, camera.projectionMatrix);
                        hasDraws = true;
                    }
                    emitters.Add(emitter);
                    command.DrawRenderer(emitter, material, 0, maskPass);
                    // Protect the complete source silhouette, including separate eyes and mouth meshes in front of it.
                    command.DrawRenderer(emitter, material, 0, protectionPass);
                }
            }
            if (!hasDraws)
            {
                if (sources.Count == 0)
                    Release();
                else if (texture != null)
                {
                    // Blinks and off-screen sources reuse their allocation without leaving stale emission or protection.
                    command.SetRenderTarget(texture);
                    command.ClearRenderTarget(false, true, Color.clear);
                }
            }
            return hasDraws ? texture : null;
        }

        internal void Release()
        {
            if (geometryCapture != null)
            {
                geometryCapture.Release();
                geometryCapture = null;
            }
            Object.Destroy(texture);
            texture = null;
            camera = null;
            emitters.Clear();
            Captures.Remove(this);
        }

        internal static void ClearAll()
        {
            while (Captures.Count > 0)
                Captures[Captures.Count - 1].Release();
        }
    }
}
