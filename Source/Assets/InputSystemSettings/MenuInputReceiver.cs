using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;



namespace CrazePath
{
    /// <summary>Shares UI input with uGUI and routes each physical menu command to one active context.</summary>
    [RequireComponent(typeof(PlayerInput), typeof(InputDeviceReceiver))]
    public class MenuInputReceiver : MonoBehaviour
    {
        [Tooltip("Shared MenuState contract.")][SerializeField] private MenuStateSO menuStateSO;
        [Tooltip("Shared SOAP input state.")][SerializeField] private PlayerInputSO playerInputSO;

        private readonly HashSet<InputControl> heldCommands = new HashSet<InputControl>();
        private PlayerInput playerInput;
        private InputDeviceReceiver inputDeviceReceiver;
        private InputActionMap ui;
        private InputAction navigate;
        private InputAction cancel;
        private InputAction pause;



        #region Event Handlers
        private void OnUIAction(InputAction.CallbackContext context)
        {
            if (context.action == navigate)
                playerInputSO.navigate.Value = context.ReadValue<Vector2>();

            bool isCommand = context.action == cancel || context.action == pause;
            if (isCommand && context.canceled && !context.control.IsActuated())
                heldCommands.Remove(context.control);

            if (!context.performed)
                return;

            inputDeviceReceiver.RecordInput(context);
            if (!isCommand)
                return;

            // Escape and B belong to both commands, but a physical press is handled only once.
            if (!context.ReadValueAsButton() || !heldCommands.Add(context.control) || IsBlocked())
                return;

            if (menuStateSO.CanGoBack)
                playerInputSO.cancel.Raise();
            else if (menuStateSO.isWorldPaused.Value || menuStateSO.gameplayAllowed.Value)
                playerInputSO.pause.Raise();
        }
        #endregion

        #region MonoBehaviour Methods
        private void Awake()
        {
            playerInput = GetComponent<PlayerInput>();
            inputDeviceReceiver = GetComponent<InputDeviceReceiver>();
            ui = playerInput.actions.FindActionMap("UI", true);
            navigate = ui.FindAction("Navigate", true);
            cancel = ui.FindAction("Cancel", true);
            pause = ui.FindAction("Pause", true);
        }

        private void OnEnable()
        {
            ui.actionTriggered += OnUIAction;
            ui.Enable();
            SuppressHeldCommands();
        }

        private void OnDisable()
        {
            ui.actionTriggered -= OnUIAction;
            ui.Disable();
            heldCommands.Clear();
            playerInputSO.navigate.Value = Vector2.zero;
        }

        private void Update()
        {
            heldCommands.RemoveWhere(control => !control.device.added || !control.IsActuated());

            EventSystem eventSystem = EventSystem.current;
            if (eventSystem != null)
            {
                InputSystemUIInputModule module = eventSystem.GetComponent<InputSystemUIInputModule>();
                if (playerInput.uiInputModule != module)
                    playerInput.uiInputModule = module;
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            SuppressHeldCommands();
            playerInputSO.navigate.Value = Vector2.zero;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            SuppressHeldCommands();
            playerInputSO.navigate.Value = Vector2.zero;
        }
        #endregion

        #region Private Methods
        private bool IsBlocked() => menuStateSO.IsBlocked;

        private void SuppressHeldCommands()
        {
            foreach (InputAction action in new[] { cancel, pause })
                foreach (InputControl control in action.controls)
                    if (control.IsActuated())
                        heldCommands.Add(control);
        }
        #endregion
    }
}
