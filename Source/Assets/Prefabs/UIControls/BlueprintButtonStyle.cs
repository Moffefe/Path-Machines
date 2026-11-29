using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Renders independent hover, keyboard focus and primary-action states for technical buttons.</summary>
    [RequireComponent(typeof(ButtonController))]
    public sealed class BlueprintButtonStyle : UIBehaviour
    {
        [Tooltip("Shared Presentation contract.")][SerializeField] private PresentationSO presentationSO;
        private static readonly Color Ink = new Color32(7, 30, 51, 255);
        private static readonly Color Foreground = new Color32(237, 246, 255, 255);
        private static readonly Color Accent = new Color32(255, 218, 36, 255);

        [SerializeField] private ButtonController buttonController;
        [SerializeField] private PlayerInputSO playerInputSO;
        [SerializeField] private Image fill;
        [SerializeField] private Image outline;
        [SerializeField] private Image focus;
        [SerializeField] private bool primary;
        [Tooltip("Preserve full-color sprite materials instead of tinting icons like the label.")][SerializeField] private bool preserveIconColors;
        [Tooltip("Let a composed control own its label color while this component styles its surface and focus.")][SerializeField] private bool preserveLabelColor;

        [Tooltip("Label color on a secondary surface.")][SerializeField] private Color foregroundColor = Foreground;
        [Tooltip("Independent keyboard/gamepad focus color.")][SerializeField] private Color focusColor = new Color32(50, 231, 237, 255);

        [Header("Secondary surface")]
        [Tooltip("Idle fill for a non-primary button.")][SerializeField] private Color surfaceColor = new Color32(9, 36, 57, 245);
        [Tooltip("Pointer hover fill for a non-primary button.")][SerializeField] private Color hoverColor = new Color32(22, 63, 88, 255);
        [Tooltip("Pressed fill for a non-primary button.")][SerializeField] private Color pressedColor = new Color32(29, 81, 108, 255);
        [Tooltip("Frame color for a non-primary button.")][SerializeField] private Color borderColor = new Color32(145, 200, 225, 255);

        private bool hovered;
        private bool pressed;
        private bool selected;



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
        }

        private void OnPointerDown()
        {
            pressed = true;
            Refresh();
        }

        private void OnPointerUp()
        {
            pressed = false;
            Refresh();
        }

        private void OnSelected()
        {
            selected = true;
            Refresh();
        }

        private void OnDeselected()
        {
            selected = false;
            Refresh();
        }

        private void OnSubmit()
        {
            presentationSO.PlaySound(SoundCue.ButtonUp);
        }
        #endregion

        #region MonoBehaviour Methods
        protected override void OnEnable()
        {
            base.OnEnable();
            ButtonExposed button = buttonController.ButtonExposed;
            button.onPointerEnter.AddListener(OnPointerEnter);
            button.onPointerExit.AddListener(OnPointerExit);
            button.onPointerDown.AddListener(OnPointerDown);
            button.onPointerUp.AddListener(OnPointerUp);
            button.onSelect.AddListener(OnSelected);
            button.onDeselect.AddListener(OnDeselected);
            button.onSubmit.AddListener(OnSubmit);
            buttonController.OnInteractableChanged += Refresh;
            playerInputSO.inputContextChanged.OnRaised += Refresh;
            selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            Refresh();
        }

        protected override void OnDisable()
        {
            ButtonExposed button = buttonController.ButtonExposed;
            button.onPointerEnter.RemoveListener(OnPointerEnter);
            button.onPointerExit.RemoveListener(OnPointerExit);
            button.onPointerDown.RemoveListener(OnPointerDown);
            button.onPointerUp.RemoveListener(OnPointerUp);
            button.onSelect.RemoveListener(OnSelected);
            button.onDeselect.RemoveListener(OnDeselected);
            button.onSubmit.RemoveListener(OnSubmit);
            buttonController.OnInteractableChanged -= Refresh;
            playerInputSO.inputContextChanged.OnRaised -= Refresh;
            hovered = false;
            pressed = false;
            selected = false;
            focus.gameObject.SetActive(false);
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
        public void Refresh()
        {
            bool interactable = buttonController.ButtonExposed.IsInteractable();
            bool showFocus = selected && !playerInputSO.WasMouseLastUsedInUI() && interactable;
            Color foreground = primary ? Ink : foregroundColor;
            Color background = primary ? Accent : surfaceColor;
            if (hovered)
                background = primary ? new Color32(255, 231, 102, 255) : hoverColor;
            if (pressed)
                background = primary ? new Color32(226, 185, 21, 255) : pressedColor;
            if (!interactable)
            {
                background = new Color32(29, 50, 64, 240);
                if (!primary)
                    background.a = Mathf.Min(background.a, surfaceColor.a);
                foreground = new Color32(125, 146, 159, 255);
            }

            fill.color = background;
            outline.color = primary ? Ink : borderColor;
            focus.color = focusColor;
            focus.gameObject.SetActive(showFocus);
            if (!preserveLabelColor) buttonController.Text.color = foreground;
            Color iconColor = preserveIconColors ? (interactable ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.65f)) : foreground;
            foreach (Image icon in buttonController.Icons)
                icon.color = iconColor;
        }
        #endregion
    }
}
