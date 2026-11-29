using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Switch;
using UnityEngine.InputSystem.XInput;



namespace CrazePath
{
    /// <summary>Publishes one coherent device and prompt context for gameplay and menu input.</summary>
    [RequireComponent(typeof(PlayerInput))]
    public class InputDeviceReceiver : MonoBehaviour
    {
        [Tooltip("Shared SOAP input state.")][SerializeField] private PlayerInputSO playerInputSO;
        [Tooltip("Minimum processed analog magnitude that can select an input device.")][SerializeField, Range(0.1f, 1f)] private float analogThreshold = 0.5f;
        [Tooltip("Minimum mouse movement in pixels per input update that can select pointer input.")][SerializeField, Min(1f)] private float mouseMovementThreshold = 2f;

        private PlayerInput playerInput;
        private InputAction submit;
        private InputAction navigate;
        private InputAction click;
        private InputAction point;
        private InputAction cancel;
        private InputDevice activeDevice;
        private InputControl preferredSubmit;
        private InputControl preferredNavigation;
        private bool started;
        private bool refreshPending;
        private bool hasFocus = true;
        private bool isPaused;



        #region Event Handlers
        private void OnControlsChanged(PlayerInput input)
        {
            refreshPending = true;
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (activeDevice == null || device == activeDevice)
                refreshPending = true;
        }

        private void OnAfterInputUpdate()
        {
            if (started && refreshPending)
                Refresh();
        }
        #endregion

        #region MonoBehaviour Methods
        private void Awake()
        {
            playerInput = GetComponent<PlayerInput>();
            InputActionMap ui = playerInput.actions.FindActionMap("UI", true);
            submit = ui.FindAction("Submit", true);
            navigate = ui.FindAction("Navigate", true);
            click = ui.FindAction("Click", true);
            point = ui.FindAction("Point", true);
            cancel = ui.FindAction("Cancel", true);
        }

        private void OnEnable()
        {
            playerInput.onControlsChanged += OnControlsChanged;
            InputSystem.onDeviceChange += OnDeviceChange;
            InputSystem.onAfterUpdate += OnAfterInputUpdate;
            refreshPending = true;
        }

        private void Start()
        {
            activeDevice = playerInput.devices.FirstOrDefault(device => device.added && device.enabled && (device is Keyboard || device is Mouse || device is Gamepad)) ?? FindFallbackDevice();
            started = true;
            Refresh();
        }

        private void OnDisable()
        {
            playerInput.onControlsChanged -= OnControlsChanged;
            InputSystem.onDeviceChange -= OnDeviceChange;
            InputSystem.onAfterUpdate -= OnAfterInputUpdate;
            activeDevice = null;
            preferredSubmit = null;
            preferredNavigation = null;
        }

        private void OnApplicationFocus(bool value)
        {
            hasFocus = value;
            refreshPending = true;
        }

        private void OnApplicationPause(bool value)
        {
            isPaused = value;
            refreshPending = true;
        }
        #endregion

        #region Public Methods
        public void RecordInput(InputAction.CallbackContext context)
        {
            if (!isActiveAndEnabled || !started || !context.performed || !hasFocus || isPaused)
                return;

            InputControl control = context.control;
            InputDevice device = control.device;
            bool isSupported = device is Mouse || device is Keyboard || device is Gamepad;
            bool isMeaningful = context.action == point && device is Mouse mouse ? mouse.delta.ReadValue().sqrMagnitude >= mouseMovementThreshold * mouseMovementThreshold : control.IsActuated(analogThreshold);
            if (!isSupported || !device.added || !device.enabled || !isMeaningful)
                return;

            bool hasNewDevice = activeDevice != device;
            bool hasNewSubmit = (context.action == submit || context.action == click) && preferredSubmit != control;
            bool hasNewNavigation = context.action == navigate && preferredNavigation != control;
            if (!hasNewDevice && !hasNewSubmit && !hasNewNavigation && !refreshPending)
                return;
            if (hasNewDevice)
            {
                preferredSubmit = null;
                preferredNavigation = null;
            }
            activeDevice = device;
            if (context.action == submit || context.action == click)
                preferredSubmit = control;
            if (context.action == navigate)
                preferredNavigation = control;
            Refresh();
        }

        public static string IdentifyGamepadFamily(InputDevice device)
        {
            string family = "None";
            if (device is Gamepad)
            {
                family = "Generic";
                if (device is XInputController || InputSystem.IsFirstLayoutBasedOnSecond(device.layout, "XInputController"))
                    family = "Xbox";
                else if (device is DualShockGamepad || InputSystem.IsFirstLayoutBasedOnSecond(device.layout, "DualShockGamepad"))
                    family = "PlayStation";
                else if (device is SwitchProControllerHID || InputSystem.IsFirstLayoutBasedOnSecond(device.layout, "SwitchProControllerHID"))
                    family = "NintendoSwitch";
            }
            return family;
        }
        #endregion

        #region Private Methods
        private void Refresh()
        {
            refreshPending = false;
            if (activeDevice == null || !activeDevice.added || !activeDevice.enabled)
            {
                activeDevice = FindFallbackDevice();
                preferredSubmit = null;
                preferredNavigation = null;
            }

            string deviceType = activeDevice is Mouse ? "Mouse" : activeDevice is Keyboard ? "Keyboard" : activeDevice is Gamepad ? "Gamepad" : "None";
            ResolvePrompt(deviceType == "Mouse" ? click : submit, activeDevice, preferredSubmit, out string submitPath, out string submitName);
            ResolvePrompt(navigate, activeDevice, preferredNavigation, out string navigationPath, out string navigationName);
            InputDevice cancelDevice = activeDevice is Mouse ? FindFallbackDevice() : activeDevice;
            ResolvePrompt(cancel, cancelDevice, null, out string cancelPath, out string cancelName);
            playerInputSO.SetDeviceContext(activeDevice != null ? activeDevice.deviceId : 0, deviceType, IdentifyGamepadFamily(activeDevice), submitPath, submitName, navigationPath, navigationName, cancelPath, cancelName);
        }

        private InputDevice FindFallbackDevice()
        {
            return InputSystem.devices.FirstOrDefault(device => device is Keyboard && device.added && device.enabled)
                ?? InputSystem.devices.FirstOrDefault(device => device is Mouse && device.added && device.enabled)
                ?? InputSystem.devices.FirstOrDefault(device => device is Gamepad && device.added && device.enabled);
        }

        private static void ResolvePrompt(InputAction action, InputDevice device, InputControl preferred, out string path, out string displayName)
        {
            path = string.Empty;
            displayName = string.Empty;
            if (device == null)
                return;

            int selected = -1;
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding binding = action.bindings[i];
                if (binding.isComposite || string.IsNullOrEmpty(binding.effectivePath))
                    continue;
                InputControl control = InputControlPath.TryFindControl(device, binding.effectivePath);
                if (control == null)
                    continue;
                if (selected < 0)
                    selected = i;
                if (preferred != null && (preferred == control || preferred.path.StartsWith(control.path + "/", StringComparison.Ordinal)))
                {
                    selected = i;
                    break;
                }
            }
            if (selected < 0)
                return;

            var controls = new List<InputControl>();
            if (action.bindings[selected].isPartOfComposite)
            {
                int first = selected;
                while (first > 0 && action.bindings[first - 1].isPartOfComposite)
                    first--;
                for (int i = first; i < action.bindings.Count && action.bindings[i].isPartOfComposite; i++)
                {
                    InputControl control = InputControlPath.TryFindControl(device, action.bindings[i].effectivePath);
                    if (control != null)
                        controls.Add(control);
                }
            }
            else
                controls.Add(InputControlPath.TryFindControl(device, action.bindings[selected].effectivePath));

            path = string.Join("|", controls.Select(control => control.path.Substring(device.path.Length + 1)).Distinct().OrderBy(value => value, StringComparer.OrdinalIgnoreCase));
            displayName = string.Join(" / ", controls.Select(control => string.IsNullOrEmpty(control.shortDisplayName) ? control.displayName : control.shortDisplayName).Distinct());
        }
        #endregion
    }
}
