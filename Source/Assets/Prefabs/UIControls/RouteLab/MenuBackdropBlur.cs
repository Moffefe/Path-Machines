using UnityEngine;



namespace CrazePath
{
    /// <summary>Owns a temporary world-camera blur while its menu is visible; overlay UI stays sharp.</summary>
    [DisallowMultipleComponent]
    public sealed class MenuBackdropBlur : MonoBehaviour
    {
        [SerializeField] private CameraStateSO cameraSO;
        [SerializeField] private Shader blurShader;
        [SerializeField, Range(0.5f, 2f)] private float radius = 1.2f;

        private Camera boundCamera;
        private MenuBackdropBlurEffect effect;



        #region MonoBehaviour Methods
        private void LateUpdate()
        {
            if (boundCamera == cameraSO.Camera && effect != null) return;
            Clear();
            boundCamera = cameraSO.Camera;
            if (boundCamera != null)
            {
                effect = boundCamera.gameObject.AddComponent<MenuBackdropBlurEffect>();
                effect.Configure(blurShader, radius);
            }
        }

        private void OnDisable()
        {
            Clear();
        }
        #endregion

        private void Clear()
        {
            if (effect != null)
            {
                effect.enabled = false;
                Destroy(effect);
            }
            effect = null;
            boundCamera = null;
        }
    }
}
