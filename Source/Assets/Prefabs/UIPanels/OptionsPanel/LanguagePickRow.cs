using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Shows a native locale name, confirmed selection and a separate navigation focus.</summary>
    public sealed class LanguagePickRow : MonoBehaviour
    {
        public event Action<string> Chosen;
        public string LocaleCode => localeCode;
        public string NativeName => nativeName;
        public ButtonController Button => button;

        [SerializeField] private string localeCode;
        [SerializeField] private string nativeName;
        [SerializeField] private ButtonController button;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image selectedFrame;
        [SerializeField] private GameObject check;



        #region Event Handlers
        private void OnClick() => Chosen?.Invoke(LocaleCode);

        private void OnSelected()
        {
            var scroll = GetComponentInParent<ScrollRect>();
            RectTransform row = (RectTransform)transform;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, row);
            float shift = bounds.max.y > scroll.viewport.rect.yMax ? bounds.max.y - scroll.viewport.rect.yMax : bounds.min.y < scroll.viewport.rect.yMin ? bounds.min.y - scroll.viewport.rect.yMin : 0f;
            if (!Mathf.Approximately(shift, 0f))
            {
                scroll.StopMovement();
                scroll.content.anchoredPosition -= new Vector2(0f, shift);
            }
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            label.text = nativeName;
            button.ButtonExposed.onClick.AddListener(OnClick);
            button.ButtonExposed.onSelect.AddListener(OnSelected);
        }

        private void OnDisable()
        {
            button.ButtonExposed.onClick.RemoveListener(OnClick);
            button.ButtonExposed.onSelect.RemoveListener(OnSelected);
        }
        #endregion

        #region Public Methods
        public void Bind(string code, string nativeName)
        {
            localeCode = code;
            this.nativeName = nativeName;
            label.text = nativeName;
        }

        public void Refresh(bool selected)
        {
            selectedFrame.gameObject.SetActive(selected);
            check.SetActive(selected);
        }
        #endregion
    }
}
