using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Keeps navigation inside the active UI context while preserving pointer interaction.</summary>
    public class UINavigationManager : SingletonPersistent<UINavigationManager>
    {
        public static EventSystem EventSystem
        {
            get
            {
                if (UnityEngine.EventSystems.EventSystem.current != null)
                    eventSystem = UnityEngine.EventSystems.EventSystem.current;
                else if (eventSystem == null)
                    eventSystem = FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
                return eventSystem;
            }
        }
        public bool IsBlocked => !BlockPanel.InstanceExists || BlockPanel.Instance.Interactable || (LoadingPanel.InstanceExists && LoadingPanel.Instance.Interactable);

        [Tooltip("Shared navigation input and last used device.")][SerializeField] private PlayerInputSO playerInputSO;
        [Tooltip("Unscaled delay between directional menu actions.")][SerializeField] private float directionalDelay;

        private static EventSystem eventSystem;
        private GameObject lastSelected;
        private DirectionalMenuNavigated directionalMenu;
        private PanelController currentPanel;
        private float directionalTimer;
        private bool wasLastInput;
        private bool waitForSubmitRelease;



        #region Event Handlers
        private void OnButtonSelected(ButtonNavigated button)
        {
            lastSelected = button.gameObject;
            directionalMenu = button.directionalMenu;
            directionalTimer = 0f;
            wasLastInput = true;
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            ButtonNavigated.OnSelect += OnButtonSelected;
        }

        private void OnDisable()
        {
            ButtonNavigated.OnSelect -= OnButtonSelected;
        }

        private void Update()
        {
            EventSystem eventSystem = EventSystem;
            if (eventSystem == null)
                return;

            eventSystem.enabled = !IsBlocked;
            if (IsBlocked)
                return;

            InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
            inputModule.deselectOnBackgroundClick = playerInputSO.WasMouseLastUsedInUI();
            bool isGameplay = HUDPanel.InstanceExists && HUDPanel.Instance.Interactable;
            if (isGameplay)
            {
                eventSystem.sendNavigationEvents = false;
                eventSystem.SetSelectedGameObject(null);
                lastSelected = null;
                directionalMenu = null;
                currentPanel = null;
                return;
            }

            PanelController panel = CanvasController.InstanceExists ? CanvasController.Instance.CurrentPanel : null;
            if (PausePanel.InstanceExists && PausePanel.Instance.Interactable)
                panel = PausePanel.Instance.GetComponent<PanelController>();
            else if (GameOverPanel.InstanceExists && GameOverPanel.Instance.Interactable)
                panel = GameOverPanel.Instance.GetComponent<PanelController>();

            if (currentPanel != panel)
            {
                currentPanel = panel;
                waitForSubmitRelease = inputModule.submit.action.IsPressed();
                directionalMenu = null;
                directionalTimer = 0f;
            }
            waitForSubmitRelease &= inputModule.submit.action.IsPressed();
            eventSystem.sendNavigationEvents = !waitForSubmitRelease;

            PreventDeselection();
            if (!waitForSubmitRelease)
                HandleDirections();
        }
        #endregion

        #region Private Methods
        private bool IsValidSelection(GameObject selected)
        {
            if (selected == null || !selected.activeInHierarchy)
                return false;

            Selectable selectable = selected.GetComponent<Selectable>();
            PanelController panel = selected.GetComponentInParent<PanelController>();
            bool isInScope = currentPanel == null || selected.transform.IsChildOf(currentPanel.transform);
            return selectable != null && selectable.IsInteractable() && (panel == null || panel.Interactable) && isInScope;
        }

        private void PreventDeselection()
        {
            GameObject selected = EventSystem.currentSelectedGameObject;
            if (IsValidSelection(selected))
            {
                lastSelected = selected;
                ButtonNavigated button = selected.GetComponent<ButtonNavigated>();
                directionalMenu = button != null ? button.directionalMenu : null;
                return;
            }

            EventSystem.SetSelectedGameObject(null);
            directionalMenu = null;
            if (playerInputSO.WasMouseLastUsedInUI())
                return;

            if (!IsValidSelection(lastSelected))
            {
                ButtonNavigated[] buttons = FindObjectsByType<ButtonNavigated>(FindObjectsSortMode.None).Where(button => IsValidSelection(button.gameObject)).ToArray();
                ButtonNavigated first = buttons.FirstOrDefault(button => button.isDefault) ?? buttons.FirstOrDefault();
                lastSelected = first != null ? first.gameObject : null;
            }
            EventSystem.SetSelectedGameObject(lastSelected);
        }

        private void HandleDirections()
        {
            if (!directionalMenu)
                return;

            directionalTimer += Time.unscaledDeltaTime;
            if (wasLastInput && directionalTimer < directionalDelay)
                return;

            Vector2 axes = playerInputSO.navigate.Value;
            bool isInput = Mathf.Abs(axes.x) > 0.5f || Mathf.Abs(axes.y) > 0.5f;
            if (axes.y > 0.5f)
                directionalMenu.Up();
            else if (axes.y < -0.5f)
                directionalMenu.Down();
            else if (axes.x < -0.5f)
                directionalMenu.Left();
            else if (axes.x > 0.5f)
                directionalMenu.Right();

            if (isInput)
                directionalTimer = 0f;
            wasLastInput = isInput;
        }
        #endregion
    }
}
