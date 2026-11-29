using DG.Tweening;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Presents the hand-painted title artwork without preview models or legacy animators.</summary>
    public class SplashPanel : Singleton<SplashPanel>
    {
        public bool Interactable => panelController.Interactable;

        [SerializeField] private PanelController panelController;
        [Tooltip("Aspect-preserved full-screen title artwork.")][SerializeField] private RectTransform artwork;

        private Tween reveal;



        #region MonoBehaviour Methods
        private void OnDisable() => Revert();
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime)
        {
            panelController.Show(toggle, fadeTime);
            if (toggle) Refresh();
            else Revert();
        }

        public void ReShow(float fadeTime) => Show(true, fadeTime);

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, artwork);
        }
#endif
        #endregion

        private void Refresh()
        {
            Revert();
            artwork.localScale = Vector3.one * 1.025f;
            reveal = artwork.DOScale(1f, 1.2f).SetEase(Ease.OutSine).SetUpdate(true);
        }

        private void Revert()
        {
            reveal?.Kill();
            reveal = null;
            artwork.localScale = Vector3.one;
        }
    }
}
