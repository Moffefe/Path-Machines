using DG.Tweening;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Keeps a visible navigation frame above selection graphics and gently breathes its edges inward.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class NavigationFocusPulse : MonoBehaviour
    {
        [Tooltip("Maximum inward travel of each edge, in UI units. The frame never expands outside its resting bounds.")][SerializeField, Min(0f)] private float inset = 2f;
        [Tooltip("Unscaled duration of one half of the breathing cycle.")][SerializeField, Min(0.1f)] private float halfDuration = 0.9f;

        private RectTransform frame;
        private Vector2 restingSize;
        private Tween pulse;



        #region MonoBehaviour Methods
        private void Awake()
        {
            frame = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            restingSize = frame.sizeDelta;
            frame.SetAsLastSibling();
            pulse = frame.DOSizeDelta(restingSize - Vector2.one * (inset * 2f), halfDuration).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
        }

        private void OnDisable()
        {
            pulse?.Kill();
            pulse = null;
            frame.sizeDelta = restingSize;
        }
        #endregion
    }
}
