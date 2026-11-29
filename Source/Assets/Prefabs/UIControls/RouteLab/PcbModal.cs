using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Sizes a central desktop window and owns its unscaled transition, focus and input hints.</summary>
    public sealed class PcbModal : MonoBehaviour
    {
        public bool Interactable => isOpen && transition == null && bodyGroup.interactable;

        [SerializeField] private PlayerInputSO playerInputSO;
        [SerializeField] private LocalizationSO localizationSO;
        [SerializeField] private RectTransform body;
        [SerializeField] private RectTransform composition;
        [SerializeField] private CanvasGroup bodyGroup;
        [SerializeField] private InputPrompt submitPrompt;
        [SerializeField] private InputPrompt cancelPrompt;
        [SerializeField] private InputPrompt navigatePrompt;
        [SerializeField] private TMP_Text submitDescription;
        [SerializeField] private TMP_Text cancelDescription;
        [SerializeField] private TMP_Text navigateDescription;
        [SerializeField] private GameObject cancelHint;
        [SerializeField] private GameObject navigationHint;
        [SerializeField] private Button cancelButton;
        [SerializeField] private bool showSubmitHint = true;
        [SerializeField] private bool showNavigationHint = true;
        [SerializeField] private LocalizedString localizedConfirm;
        [SerializeField] private LocalizedString localizedBack;
        [SerializeField] private LocalizedString localizedNavigate;
        [Tooltip("Reference desktop composition, including the hint row.")][SerializeField] private Vector2 preferredSize = new Vector2(1240f, 850f);
        [Tooltip("Width below which the whole composition scales uniformly.")][SerializeField] private float minimumWidth = 1040f;
        [Tooltip("Window margin in canvas units.")][SerializeField] private Vector2 windowMargin = new Vector2(32f, 32f);
        [Tooltip("Decorative objects shown by the default window skin. Leave empty when no alternate skin is needed.")][SerializeField] private GameObject[] defaultDecorations = new GameObject[0];
        [Tooltip("Decorative objects shown by the alternate window skin; contains no interactive controls.")][SerializeField] private GameObject[] alternateDecorations = new GameObject[0];

        private Tween transition;
        private bool isOpen;
        private bool requestedInteractable;
        private bool focusPending;
        private Selectable firstFocus;
        private LocalizedString submitHint;
        private LocalizedString backHint;
        private bool showBack = true;



        #region Event Handlers
        private void OnCancel() => playerInputSO.cancel.Raise();

        private void RefreshHints()
        {
            submitPrompt.Refresh();
            cancelPrompt.Refresh();
            navigatePrompt.Refresh();
            submitDescription.text = (submitHint ?? localizedConfirm).GetLocalizedString();
            cancelDescription.text = (backHint ?? localizedBack).GetLocalizedString();
            navigateDescription.text = localizedNavigate.GetLocalizedString();
            submitDescription.transform.parent.gameObject.SetActive(showSubmitHint);
            cancelHint.SetActive(showBack);
            navigationHint.SetActive(showNavigationHint && !playerInputSO.WasMouseLastUsedInUI());
            if (isOpen && !playerInputSO.WasMouseLastUsedInUI()) focusPending = true;
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            playerInputSO.inputContextChanged.OnRaised += RefreshHints;
            localizationSO.localeChanged.OnRaised += RefreshHints;
            cancelButton.onClick.AddListener(OnCancel);
        }

        private void OnDisable()
        {
            playerInputSO.inputContextChanged.OnRaised -= RefreshHints;
            localizationSO.localeChanged.OnRaised -= RefreshHints;
            cancelButton.onClick.RemoveListener(OnCancel);
            transition?.Kill();
            transition = null;
            isOpen = false;
            requestedInteractable = false;
            focusPending = false;
            firstFocus = null;
            bodyGroup.interactable = false;
            body.localScale = Vector3.one;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (composition == null) return;
            Rect available = ((RectTransform)transform).rect;
            float width = Mathf.Clamp(available.width - windowMargin.x * 2f, minimumWidth, preferredSize.x);
            composition.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            composition.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, preferredSize.y);
            float scale = Mathf.Min(1f, Mathf.Min(Mathf.Max(1f, available.width - windowMargin.x * 2f) / width, Mathf.Max(1f, available.height - windowMargin.y * 2f) / preferredSize.y));
            composition.localScale = Vector3.one * scale;
        }

        private void LateUpdate()
        {
            if (!focusPending || !Interactable || EventSystem.current == null || !EventSystem.current.isActiveAndEnabled) return;
            if (playerInputSO.WasMouseLastUsedInUI())
            {
                focusPending = false;
                return;
            }
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            bool hasSelection = selected != null && selected.transform.IsChildOf(body) && selected.GetComponent<Selectable>() != null && selected.GetComponent<Selectable>().IsInteractable();
            if (!hasSelection && firstFocus != null && firstFocus.IsInteractable())
                EventSystem.current.SetSelectedGameObject(firstFocus.gameObject);
            focusPending = false;
        }
        #endregion

        #region Public Methods
        public void SetAlternateDecoration(bool toggle)
        {
            foreach (GameObject decoration in defaultDecorations) decoration.SetActive(!toggle);
            foreach (GameObject decoration in alternateDecorations) decoration.SetActive(toggle);
        }

        public void Show(bool toggle, float duration, Selectable focus = null)
        {
            bool wasOpen = isOpen;
            transition?.Kill();
            transition = null;
            isOpen = toggle;
            requestedInteractable = toggle;
            firstFocus = focus;
            focusPending = false;
            foreach (ButtonNavigated button in body.GetComponentsInChildren<ButtonNavigated>(true))
                button.isDefault = focus != null && button.gameObject == focus.gameObject;
            bodyGroup.interactable = false;
            OnRectTransformDimensionsChange();
            if (toggle && !wasOpen) body.localScale = Vector3.one * 0.97f;
            RefreshHints();
            if (duration <= 0f)
            {
                body.localScale = Vector3.one;
                bodyGroup.interactable = toggle && requestedInteractable;
                focusPending = toggle;
            }
            else
                transition = body.DOScale(toggle ? 1f : 0.97f, duration).SetEase(toggle ? Ease.OutCubic : Ease.InCubic).SetUpdate(true).OnComplete(() =>
                {
                    transition = null;
                    bodyGroup.interactable = isOpen && requestedInteractable;
                    focusPending = bodyGroup.interactable;
                });
        }

        public void SetInteractable(bool toggle)
        {
            requestedInteractable = toggle;
            bodyGroup.interactable = toggle && isOpen && transition == null;
            focusPending = bodyGroup.interactable;
        }

        public void SetSubmitHint(LocalizedString value)
        {
            submitHint = value;
            RefreshHints();
        }

        public void SetCancelHint(LocalizedString value)
        {
            backHint = value;
            showBack = value != null;
            RefreshHints();
        }
        #endregion
    }
}
