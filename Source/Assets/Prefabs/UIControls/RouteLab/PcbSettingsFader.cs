using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>A material fader using native slider navigation and dragging, with optional step buttons.</summary>
    public sealed class PcbSettingsFader : Slider
    {
        [SerializeField] private PlayerInputSO playerInputSO;
        [SerializeField] private TMP_Text valueLabel;
        [SerializeField] private Image focus;
        [SerializeField] private ButtonController minus;
        [SerializeField] private ButtonController plus;

        private bool selected;



        #region Event Handlers
        private void OnMinus() { value -= 1f; Select(); }
        private void OnPlus() { value += 1f; Select(); }
        private void OnValueChanged(float _) => Refresh();
        #endregion

        #region MonoBehaviour Methods
        protected override void OnEnable()
        {
            base.OnEnable();
            onValueChanged.AddListener(OnValueChanged);
            minus.ButtonExposed.onClick.AddListener(OnMinus);
            plus.ButtonExposed.onClick.AddListener(OnPlus);
            playerInputSO.inputContextChanged.OnRaised += Refresh;
            selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            Refresh();
        }

        protected override void OnDisable()
        {
            onValueChanged.RemoveListener(OnValueChanged);
            minus.ButtonExposed.onClick.RemoveListener(OnMinus);
            plus.ButtonExposed.onClick.RemoveListener(OnPlus);
            playerInputSO.inputContextChanged.OnRaised -= Refresh;
            selected = false;
            focus.gameObject.SetActive(false);
            base.OnDisable();
        }

        protected override void OnCanvasGroupChanged()
        {
            base.OnCanvasGroupChanged();
            if (isActiveAndEnabled) Refresh();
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

        #region Public Methods
        public void Refresh()
        {
            valueLabel.text = Mathf.RoundToInt(normalizedValue * 100f) + "%";
            focus.gameObject.SetActive(selected && IsInteractable() && !playerInputSO.WasMouseLastUsedInUI());
            minus.SetInteractable(IsInteractable() && value > minValue);
            plus.SetInteractable(IsInteractable() && value < maxValue);
        }
        #endregion
    }
}
