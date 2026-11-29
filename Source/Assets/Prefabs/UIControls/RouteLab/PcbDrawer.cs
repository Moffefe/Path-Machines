using UnityEngine.Localization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Animates a reusable desktop drawer and presents device-aware input hints.</summary>
    public sealed class PcbDrawer : MonoBehaviour
    {
        public float OpenDuration => openDuration;
        public float CloseDuration => closeDuration;
        public bool Interactable => isOpen && transition == null && bodyGroup.interactable;
        public bool IsOpen => isOpen;
        public ButtonController CloseButton => close;

        [Tooltip("Shared GameFlow contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared confirmed localization state.")][SerializeField] private LocalizationSO localizationSO;
        [Tooltip("Localized text: MainMenu.Navigate.")][SerializeField] private LocalizedString localizedMainMenuNavigate;
        [Tooltip("Localized text: UI.Back.")][SerializeField] private LocalizedString localizedUIBack;
        [Tooltip("Localized text: MainMenu.Select.")][SerializeField] private LocalizedString localizedMainMenuSelect;
        [Tooltip("Localized text: UI.Claim.")][SerializeField] private LocalizedString localizedUIClaim;

        [SerializeField] private RectTransform body;
        [SerializeField] private CanvasGroup bodyGroup;
        [Tooltip("Optional close control; drawers using only the shared Back command leave this empty.")][SerializeField] private ButtonController close;
        [Tooltip("Mouse hit area for the shared Back hint.")][SerializeField] private Button cancelButton;
        [SerializeField] private PlayerInputSO playerInputSO;
        [SerializeField] private InputPrompt submitPrompt;
        [SerializeField] private InputPrompt navigatePrompt;
        [SerializeField] private InputPrompt cancelPrompt;
        [SerializeField] private TMP_Text submitDescription;
        [SerializeField] private TMP_Text navigateDescription;
        [SerializeField] private TMP_Text cancelDescription;
        [SerializeField] private GameObject navigationHint;
        [Tooltip("Preferred width in the height-based desktop canvas.")][SerializeField] private float preferredWidth = 860f;
        [Tooltip("Maximum share of the available window width.")][SerializeField, Range(0.3f, 1f)] private float maximumWidthRatio = 0.49f;
        [SerializeField, Min(0f)] private float openDuration = 0.35f;
        [SerializeField, Min(0f)] private float closeDuration = 0.24f;
        [Tooltip("Horizontal margin reserved on both sides of the open drawer.")][SerializeField, Min(0f)] private float openOffset;

        private Tween transition;
        private bool isOpen;
        private Selectable firstFocus;
        private LocalizedString submitHint;
        private bool focusPending;



        #region Event Handlers
        private void OnClose()
        {
            playerInputSO.cancel.Raise();
        }

        private void RefreshHints()
        {
            submitPrompt.Refresh();
            navigatePrompt.Refresh();
            cancelPrompt.Refresh();
            submitDescription.text = (playerInputSO.WasMouseLastUsedInUI() ? localizedMainMenuSelect : submitHint ?? localizedUIClaim).GetLocalizedString();
            navigateDescription.text = localizedMainMenuNavigate.GetLocalizedString();
            cancelDescription.text = localizedUIBack.GetLocalizedString();
            navigationHint.SetActive(!playerInputSO.WasMouseLastUsedInUI());
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
            if (close != null) close.ButtonExposed.onClick.AddListener(OnClose);
            cancelButton.onClick.AddListener(OnClose);
            playerInputSO.inputContextChanged.OnRaised += RefreshHints;
        }

        private void OnDisable()
        {
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            if (close != null) close.ButtonExposed.onClick.RemoveListener(OnClose);
            cancelButton.onClick.RemoveListener(OnClose);
            playerInputSO.inputContextChanged.OnRaised -= RefreshHints;
            transition?.Kill();
            transition = null;
            isOpen = false;
            firstFocus = null;
            focusPending = false;
            bodyGroup.interactable = false;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (body != null)
                RefreshLayout();
        }

        private void LateUpdate()
        {
            if (!focusPending) return;
            if (!isOpen || playerInputSO.WasMouseLastUsedInUI())
            {
                focusPending = false;
                return;
            }
            // BlockPanel temporarily disables the EventSystem during the slide.
            if (EventSystem.current == null) return;
            focusPending = false;
            Selectable target = firstFocus != null && firstFocus.IsInteractable() ? firstFocus : close != null ? close.ButtonExposed : null;
            EventSystem.current.SetSelectedGameObject(target != null ? target.gameObject : null);
        }
        #endregion

        #region Public Methods
        public void Show(bool toggle, bool animate, Selectable focus = null)
        {
            bool wasOpen = isOpen;
            transition?.Kill();
            transition = null;
            isOpen = toggle;
            firstFocus = focus;
            focusPending = false;
            foreach (var button in body.GetComponentsInChildren<ButtonNavigated>(true))
                button.isDefault = focus != null && button.gameObject == focus.gameObject;
            RefreshLayout();
            if (toggle && !wasOpen)
                body.anchoredPosition = new Vector2(-body.rect.width - 24f, body.anchoredPosition.y);

            bodyGroup.interactable = false;
            float destination = toggle ? openOffset : -body.rect.width - 24f;
            float duration = animate ? (toggle ? openDuration : closeDuration) : 0f;
            RefreshHints();
            if (duration <= 0f)
            {
                body.anchoredPosition = new Vector2(destination, body.anchoredPosition.y);
                FinishTransition();
            }
            else
                transition = body.DOAnchorPosX(destination, duration).SetEase(toggle ? Ease.OutCubic : Ease.InCubic).SetUpdate(true).OnComplete(FinishTransition);
        }

        public void SetSubmitHint(LocalizedString value)
        {
            submitHint = value;
            RefreshHints();
        }

        /// <summary>Suspends drawer input during a coordinated child transition and restores its initial focus afterwards.</summary>
        public void SetInteractable(bool toggle)
        {
            bodyGroup.interactable = toggle && isOpen && transition == null;
            focusPending = bodyGroup.interactable && !playerInputSO.WasMouseLastUsedInUI();
        }
        #endregion

        private void FinishTransition()
        {
            transition = null;
            bodyGroup.interactable = isOpen;
            focusPending = isOpen && !playerInputSO.WasMouseLastUsedInUI();
        }

        private void RefreshLayout()
        {
            float availableWidth = Mathf.Max(0f, ((RectTransform)transform).rect.width - openOffset * 2f);
            float width = Mathf.Min(preferredWidth, availableWidth * maximumWidthRatio);
            body.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            if (!isOpen && transition == null)
                body.anchoredPosition = new Vector2(-width - 24f, body.anchoredPosition.y);
        }
        private void OnLocaleChanged()
        {
            if (localizationSO.isReady.Value && gameFlowSO.WasSaveLoaded)
                RefreshHints();
        }

    }
}
