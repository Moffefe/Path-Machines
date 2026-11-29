using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>A reusable boolean rocker with native navigation and a localized state label.</summary>
    public sealed class PcbSettingsSwitch : Selectable, ISubmitHandler, IPointerClickHandler
    {
        public bool Value => value;
        public UnityEvent<bool> onValueChanged = new UnityEvent<bool>();

        [SerializeField] private PlayerInputSO playerInputSO;
        [SerializeField] private PresentationSO presentationSO;
        [SerializeField] private RectTransform thumb;
        [SerializeField] private Image thumbFill;
        [SerializeField] private Image focus;
        [SerializeField] private TMP_Text stateLabel;

        private bool value;
        private bool selected;
        private string onLabel;
        private string offLabel;



        #region Event Handlers
        public void OnSubmit(BaseEventData eventData)
        {
            if (IsActive() && IsInteractable()) SetValue(!value);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && IsActive() && IsInteractable()) SetValue(!value);
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left || eventData.moveDir == MoveDirection.Right)
            {
                if (IsInteractable()) SetValue(eventData.moveDir == MoveDirection.Left);
            }
            else base.OnMove(eventData);
        }

        public override void OnSelect(BaseEventData eventData)
        {
            selected = true;
            base.OnSelect(eventData);
            Refresh();
        }

        public override void OnDeselect(BaseEventData eventData)
        {
            selected = false;
            base.OnDeselect(eventData);
            Refresh();
        }
        #endregion

        #region MonoBehaviour Methods
        protected override void OnEnable()
        {
            base.OnEnable();
            playerInputSO.inputContextChanged.OnRaised += Refresh;
            selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            Refresh();
        }

        protected override void OnDisable()
        {
            playerInputSO.inputContextChanged.OnRaised -= Refresh;
            selected = false;
            focus.gameObject.SetActive(false);
            base.OnDisable();
        }
        #endregion

        #region Public Methods
        public void SetValueWithoutNotify(bool state, string onText, string offText)
        {
            value = state;
            onLabel = onText;
            offLabel = offText;
            Refresh();
        }

        public void Refresh()
        {
            thumb.anchorMin = new Vector2(value ? 0f : 0.5f, 0f);
            thumb.anchorMax = new Vector2(value ? 0.5f : 1f, 1f);
            thumb.offsetMin = new Vector2(2f, 2f);
            thumb.offsetMax = new Vector2(-2f, -2f);
            thumbFill.color = value ? new Color32(0, 172, 165, 255) : new Color32(63, 70, 73, 255);
            stateLabel.text = value ? onLabel : offLabel;
            focus.gameObject.SetActive(selected && IsInteractable() && !playerInputSO.WasMouseLastUsedInUI());
        }
        #endregion

        private void SetValue(bool state)
        {
            if (value == state) return;
            value = state;
            Refresh();
            presentationSO.PlaySound(value ? SoundCue.ButtonUpON : SoundCue.ButtonUpOFF);
            onValueChanged.Invoke(value);
        }
    }
}
