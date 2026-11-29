using UnityEngine;



namespace CrazePath
{
    /// <summary>Blurs only its camera output at quarter resolution with two separable Gaussian passes.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class MenuBackdropBlurEffect : MonoBehaviour
    {
        private Material material;
        private float radius;



        #region MonoBehaviour Methods
        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null)
            {
                Graphics.Blit(source, destination);
                return;
            }
            var a = RenderTexture.GetTemporary(Mathf.Max(1, source.width / 4), Mathf.Max(1, source.height / 4), 0, source.format);
            var b = RenderTexture.GetTemporary(a.width, a.height, 0, source.format);
            try
            {
                a.filterMode = b.filterMode = FilterMode.Bilinear;
                Graphics.Blit(source, a);
                for (int i = 0; i < 3; i++)
                {
                    material.SetVector("_Direction", new Vector4(radius / a.width, 0f, 0f, 0f));
                    Graphics.Blit(a, b, material);
                    material.SetVector("_Direction", new Vector4(0f, radius / a.height, 0f, 0f));
                    Graphics.Blit(b, a, material);
                }
                Graphics.Blit(a, destination);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(a);
                RenderTexture.ReleaseTemporary(b);
            }
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
        #endregion

        #region Public Methods
        public void Configure(Shader shader, float amount)
        {
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            radius = amount;
        }
        #endregion
    }
}
