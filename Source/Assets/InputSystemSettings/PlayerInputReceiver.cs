using UnityEngine;
using UnityEngine.InputSystem;



namespace CrazePath
{
    /// <summary>Publishes gameplay actions and clears held input whenever gameplay loses control.</summary>
    [RequireComponent(typeof(PlayerInput), typeof(InputDeviceReceiver))]
    public class PlayerInputReceiver : MonoBehaviour
    {
        [Tooltip("Shared MenuState contract.")][SerializeField] private MenuStateSO menuStateSO;
        [Tooltip("Shared SOAP input state.")][SerializeField] private PlayerInputSO playerInputSO;

        private PlayerInput playerInput;
        private InputDeviceReceiver inputDeviceReceiver;
        private InputActionMap gameplay;
        private InputAction steer;
        private InputAction jump;



        #region Event Handlers
        private void OnSteer(InputAction.CallbackContext context)
        {
            playerInputSO.steer.Value = CanProcessGameplay() ? context.ReadValue<float>() : 0f;
            if (context.performed && CanProcessGameplay())
                inputDeviceReceiver.RecordInput(context);
        }

        private void OnJump(InputAction.CallbackContext context)
        {
            if (CanProcessGameplay())
            {
                inputDeviceReceiver.RecordInput(context);
                playerInputSO.jump.Raise();
            }
        }

        private void OnDeviceChanged(PlayerInput input)
        {
            ResetInput();
        }
        #endregion

        #region MonoBehaviour Methods
        private void Awake()
        {
            playerInput = GetComponent<PlayerInput>();
            inputDeviceReceiver = GetComponent<InputDeviceReceiver>();
            gameplay = playerInput.actions.FindActionMap("Gameplay", true);
            steer = gameplay.FindAction("Steer", true);
            jump = gameplay.FindAction("Jump", true);
        }

        private void OnEnable()
        {
            steer.performed += OnSteer;
            steer.canceled += OnSteer;
            jump.performed += OnJump;
            playerInput.onDeviceLost += OnDeviceChanged;
            playerInput.onDeviceRegained += OnDeviceChanged;
            ResetInput();
        }

        private void OnDisable()
        {
            steer.performed -= OnSteer;
            steer.canceled -= OnSteer;
            jump.performed -= OnJump;
            playerInput.onDeviceLost -= OnDeviceChanged;
            playerInput.onDeviceRegained -= OnDeviceChanged;
            ResetInput();
        }

        private void Update()
        {
            if (!CanProcessGameplay())
                ResetInput();
            else if (!gameplay.enabled)
            {
                // A menu navigation press must be released before it can steer the next run.
                bool isHeld = false;
                foreach (InputAction action in gameplay.actions)
                    foreach (InputControl control in action.controls)
                        isHeld |= control.IsActuated(0.5f);

                if (!isHeld)
                    gameplay.Enable();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            ResetInput();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            ResetInput();
        }
        #endregion

        #region Private Methods
        private bool CanProcessGameplay()
        {
            return menuStateSO.gameplayAllowed.Value;
        }

        private void ResetInput()
        {
            gameplay.Disable();
            playerInputSO.ResetGameplay();
        }
        #endregion
    }
}
