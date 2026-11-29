using DG.Tweening;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Displays a resource value and owns its pulse without depending on an account or panel.</summary>
    public sealed class ResourceCounter : MonoBehaviour
    {
        public RectTransform ValueTarget => amount.rectTransform;
        public RectTransform IconTarget => icon.rectTransform;

        [Tooltip("Value label and destination for text-based reward effects.")][SerializeField] private TMP_Text amount;
        [Tooltip("Resource icon and destination for icon-based reward effects.")][SerializeField] private Image icon;
        [Tooltip("Optional unit appended to the formatted value.")][SerializeField] private string unit = "";

        private Tween pulse;



        #region MonoBehaviour Methods
        private void Reset()
        {
            amount = GetComponentInChildren<TMP_Text>(true);
            icon = GetComponentInChildren<Image>(true);
        }

        private void OnDisable()
        {
            Revert();
        }
        #endregion

        #region Public Methods
        public void Refresh(long value, bool animate = false)
        {
            Revert();
            amount.text = value.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '\u202f') + (string.IsNullOrEmpty(unit) ? "" : " " + unit);
            if (animate && isActiveAndEnabled)
                pulse = amount.rectTransform.DOPunchScale(Vector3.one * 0.06f, 0.22f, 1, 0f).SetUpdate(true);
        }

        public void Revert()
        {
            pulse?.Kill();
            pulse = null;
            amount.rectTransform.localScale = Vector3.one;
        }
        #endregion
    }
}
