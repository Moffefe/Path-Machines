using System;
using DG.Tweening;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Transitions the machine consoles while preserving the visible stage and its layout.</summary>
    public sealed class MachineConsoleMotion : MonoBehaviour
    {
        [SerializeField] private PcbDrawer drawer;
        [SerializeField] private RectTransform console;
        [Tooltip("Optional collection tray; modification consoles leave this empty.")][SerializeField] private RectTransform collection;
        [Tooltip("Matching pedestal, contact shadow and preview slot, in that order.")][SerializeField] private RectTransform[] stageParts;
        [Tooltip("Stage title and preview lights hidden with the outgoing stage.")][SerializeField] private GameObject[] stageAccessories;
        [Tooltip("Unscaled duration of a complete console transition.")][SerializeField, Min(.1f)] private float duration = .46f;

        private Sequence transition;
        private MachineConsoleMotion outgoing;
        private Action hideOutgoing;
        private Vector2 consolePosition;
        private Vector2 collectionPosition;
        private Vector2[] stagePositions;
        private Vector2[] stageSizes;



        #region MonoBehaviour Methods
        private void Awake() => CaptureLayout();
        private void OnDisable() => Revert();
        #endregion

        #region Public Methods
        public void PlayFrom(MachineConsoleMotion source, Action updatePreview, Action hideSource)
        {
            Revert();
            outgoing = source;
            hideOutgoing = hideSource;
            source.drawer.SetInteractable(false);
            drawer.SetInteractable(false);
            source.SetStageVisible(false);
            for (int i = 0; i < stageParts.Length; i++)
            {
                stageParts[i].anchoredPosition = source.stageParts[i].anchoredPosition;
                stageParts[i].sizeDelta = source.stageParts[i].sizeDelta;
            }

            console.anchoredPosition = consolePosition + Vector2.right * OffscreenDistance(console, true);
            if (collection != null) collection.anchoredPosition = collectionPosition + Vector2.down * OffscreenDistance(collection, false);
            transition = DOTween.Sequence().SetUpdate(true);
            transition.Insert(0f, source.console.DOAnchorPosX(source.consolePosition.x + source.OffscreenDistance(source.console, true), duration * .4f).SetEase(Ease.InCubic));
            if (source.collection != null)
                transition.Insert(0f, source.collection.DOAnchorPosY(source.collectionPosition.y - source.OffscreenDistance(source.collection, false), duration * .6f).SetEase(Ease.InCubic));
            transition.Insert(duration * .3f, console.DOAnchorPos(consolePosition, duration * .7f).SetEase(Ease.OutCubic));
            if (collection != null)
                transition.Insert(duration * .3f, collection.DOAnchorPos(collectionPosition, duration * .7f).SetEase(Ease.OutCubic));
            for (int i = 0; i < stageParts.Length; i++)
            {
                transition.Insert(0f, stageParts[i].DOAnchorPos(stagePositions[i], duration).SetEase(Ease.InOutCubic));
                transition.Insert(0f, stageParts[i].DOSizeDelta(stageSizes[i], duration).SetEase(Ease.InOutCubic));
            }
            transition.OnUpdate(() => updatePreview());
            transition.OnComplete(() =>
            {
                transition = null;
                FinishOutgoing();
                updatePreview();
                drawer.SetInteractable(true);
            });
        }

        public void Revert()
        {
            transition?.Kill();
            transition = null;
            FinishOutgoing();
            if (stagePositions == null) CaptureLayout();
            console.anchoredPosition = consolePosition;
            if (collection != null) collection.anchoredPosition = collectionPosition;
            for (int i = 0; i < stageParts.Length; i++)
            {
                stageParts[i].anchoredPosition = stagePositions[i];
                stageParts[i].sizeDelta = stageSizes[i];
            }
            SetStageVisible(true);
        }
        #endregion

        private void CaptureLayout()
        {
            consolePosition = console.anchoredPosition;
            if (collection != null) collectionPosition = collection.anchoredPosition;
            stagePositions = new Vector2[stageParts.Length];
            stageSizes = new Vector2[stageParts.Length];
            for (int i = 0; i < stageParts.Length; i++)
            {
                stagePositions[i] = stageParts[i].anchoredPosition;
                stageSizes[i] = stageParts[i].sizeDelta;
            }
        }

        private void FinishOutgoing()
        {
            MachineConsoleMotion source = outgoing;
            Action hide = hideOutgoing;
            outgoing = null;
            hideOutgoing = null;
            if (source != null && source.gameObject.activeInHierarchy)
            {
                hide();
                source.gameObject.SetActive(false);
            }
        }

        private void SetStageVisible(bool toggle)
        {
            foreach (RectTransform part in stageParts) part.gameObject.SetActive(toggle);
            foreach (GameObject accessory in stageAccessories) accessory.SetActive(toggle);
        }

        private float OffscreenDistance(RectTransform part, bool right)
        {
            RectTransform viewport = (RectTransform)transform;
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, part);
            return right ? viewport.rect.xMax - bounds.min.x + 24f : bounds.max.y - viewport.rect.yMin + 24f;
        }
    }
}
