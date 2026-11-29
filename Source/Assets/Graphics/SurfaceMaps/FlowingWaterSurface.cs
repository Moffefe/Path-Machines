using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Requests opaque scene depth for water without per-surface cameras, material instances or update loops.</summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Renderer))]
    public sealed class FlowingWaterSurface : MonoBehaviour
    {
        private static readonly List<FlowingWaterSurface> Surfaces = new List<FlowingWaterSurface>(32);
        private static readonly int DepthAvailableID = Shader.PropertyToID("_WaterDepthAvailable");
        private Renderer targetRenderer;
        private MaterialPropertyBlock properties;



        #region Event Handlers
        private static void OnCameraPreCull(Camera camera)
        {
            bool isWorldCamera = camera.cameraType == CameraType.Game || camera.cameraType == CameraType.SceneView || camera.cameraType == CameraType.Reflection;
            if (!isWorldCamera)
                return;

            for (int i = 0; i < Surfaces.Count; ++i)
            {
                Renderer renderer = Surfaces[i].targetRenderer;
                if (renderer != null && renderer.enabled && !renderer.forceRenderingOff && (camera.cullingMask & (1 << renderer.gameObject.layer)) != 0)
                {
                    camera.depthTextureMode |= DepthTextureMode.Depth;
                    break;
                }
            }
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            targetRenderer = GetComponent<Renderer>();
            if (properties == null)
                properties = new MaterialPropertyBlock();
            targetRenderer.GetPropertyBlock(properties);
            properties.SetFloat(DepthAvailableID, 1f);
            targetRenderer.SetPropertyBlock(properties);
            if (Surfaces.Count == 0)
                Camera.onPreCull += OnCameraPreCull;
            if (!Surfaces.Contains(this))
                Surfaces.Add(this);
        }

        private void OnDisable()
        {
            Surfaces.Remove(this);
            if (Surfaces.Count == 0)
                Camera.onPreCull -= OnCameraPreCull;
            if (targetRenderer != null)
            {
                targetRenderer.GetPropertyBlock(properties);
                properties.SetFloat(DepthAvailableID, 0f);
                targetRenderer.SetPropertyBlock(properties);
            }
        }
        #endregion
    }
}
