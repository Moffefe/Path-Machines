using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Displays a reusable PCB card with independent category, pointer and navigation states.</summary>
    [RequireComponent(typeof(ButtonController))]
    public sealed class PcbTab : UIBehaviour
    {
        public ButtonExposed ButtonExposed => buttonController.ButtonExposed;
        public ButtonController Controller => buttonController;
        public bool IsActiveTab => activeTab;

        [Tooltip("Shared Presentation contract.")][SerializeField] private PresentationSO presentationSO;
        [SerializeField] private ButtonController buttonController;
        [SerializeField] private PlayerInputSO playerInputSO;
        [SerializeField] private RectTransform card;
        [SerializeField] private Image fill;
        [SerializeField] private Image outline;
        [SerializeField] private Image focus;
        [SerializeField] private Image led;
        [Tooltip("Lift of the active card above its socket, in UI units.")][SerializeField, Min(0f)] private float activeLift = 6f;
        [SerializeField, Min(0f)] private float liftDuration = 0.14f;
        [Header("Surface palette")]
        [SerializeField] private Color surfaceColor = new Color32(29, 66, 72, 255);
        [SerializeField] private Color hoverColor = new Color32(39, 86, 88, 255);
        [SerializeField] private Color pressedColor = new Color32(22, 52, 58, 255);
        [SerializeField] private Color borderColor = new Color32(182, 203, 203, 255);

        private Tween lift;
        private bool activeTab;
        private bool hovered;
        private bool pressed;
        private bool focused;



        #region Event Handlers
        private void OnPointerEnter()
        {
            hovered = true;
            Refresh();
        }

        private void OnPointerExit()
        {
            hovered = false;
            pressed = false;
            Refresh();
            RefreshLift(true);
        }

        private void OnPointerDown()
        {
            pressed = ButtonExposed.IsInteractable();
            Refresh();
            RefreshLift(true);
        }

        private void OnPointerUp()
        {
            pressed = false;
            Refresh();
            RefreshLift(true);
        }

        private void OnSelected()
        {
            focused = true;
            Refresh();
        }

        private void OnDeselected()
        {
            focused = false;
            Refresh();
        }

        private void OnSubmit()
        {
            if (ButtonExposed.IsInteractable())
                presentationSO.PlaySound(SoundCue.ButtonUp);
        }
        #endregion

        #region MonoBehaviour Methods
        protected override void OnEnable()
        {
            base.OnEnable();
            ButtonExposed.onPointerEnter.AddListener(OnPointerEnter);
            ButtonExposed.onPointerExit.AddListener(OnPointerExit);
            ButtonExposed.onPointerDown.AddListener(OnPointerDown);
            ButtonExposed.onPointerUp.AddListener(OnPointerUp);
            ButtonExposed.onSelect.AddListener(OnSelected);
            ButtonExposed.onDeselect.AddListener(OnDeselected);
            ButtonExposed.onSubmit.AddListener(OnSubmit);
            buttonController.OnInteractableChanged += Refresh;
            playerInputSO.inputContextChanged.OnRaised += Refresh;
            focused = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            Refresh();
            RefreshLift(false);
        }

        protected override void OnDisable()
        {
            ButtonExposed.onPointerEnter.RemoveListener(OnPointerEnter);
            ButtonExposed.onPointerExit.RemoveListener(OnPointerExit);
            ButtonExposed.onPointerDown.RemoveListener(OnPointerDown);
            ButtonExposed.onPointerUp.RemoveListener(OnPointerUp);
            ButtonExposed.onSelect.RemoveListener(OnSelected);
            ButtonExposed.onDeselect.RemoveListener(OnDeselected);
            ButtonExposed.onSubmit.RemoveListener(OnSubmit);
            buttonController.OnInteractableChanged -= Refresh;
            playerInputSO.inputContextChanged.OnRaised -= Refresh;
            lift?.Kill();
            lift = null;
            hovered = pressed = focused = false;
            focus.gameObject.SetActive(false);
            card.anchoredPosition = Vector2.zero;
            base.OnDisable();
        }

        protected override void OnCanvasGroupChanged()
        {
            base.OnCanvasGroupChanged();
            if (isActiveAndEnabled)
                Refresh();
        }
        #endregion

        #region Public Methods
        public void SetActiveTab(bool toggle, bool animate = true)
        {
            activeTab = toggle;
            Refresh();
            RefreshLift(animate);
        }

        public void Refresh()
        {
            bool interactable = ButtonExposed.IsInteractable();
            Color surface = hovered ? hoverColor : surfaceColor;
            if (pressed)
                surface = pressedColor;
            fill.color = interactable ? surface : new Color32(31, 48, 53, 255);
            outline.color = activeTab ? new Color32(255, 218, 36, 255) : borderColor;
            if (!interactable)
                outline.color *= new Color(0.6f, 0.6f, 0.6f, 1f);
            buttonController.Text.color = interactable ? new Color32(237, 246, 255, 255) : new Color32(125, 146, 159, 255);
            led.color = activeTab && interactable ? new Color32(255, 218, 36, 255) : new Color32(69, 99, 101, 255);
            focus.gameObject.SetActive(focused && interactable && !playerInputSO.WasMouseLastUsedInUI());
        }
        #endregion

        private void RefreshLift(bool animate)
        {
            lift?.Kill();
            lift = null;
            float height = (activeTab ? activeLift : 0f) - (pressed ? 2f : 0f);
            if (animate && isActiveAndEnabled && liftDuration > 0f && !Mathf.Approximately(card.anchoredPosition.y, height))
                lift = card.DOAnchorPosY(height, liftDuration).SetEase(Ease.OutCubic).SetUpdate(true).OnComplete(() => lift = null);
            else
                card.anchoredPosition = new Vector2(0f, height);
        }
    }
}
