using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Shares gameplay input and UI commands through SOAP sub-assets.</summary>
    [CreateAssetMenu(fileName = "PlayerInput", menuName = "Path Machines/Player Input")]
    public class PlayerInputSO : ScriptableObject
    {
        [Header("Gameplay")]
        [Tooltip("Signed steering input. Negative turns left and positive turns right.")][SubAsset] public FloatVariable steer;
        [Tooltip("One jump request for each press.")][SubAsset] public ScriptableEventNoParam jump;

        [Header("UI")]
        [SubAsset] public Vector2Variable navigate;
        [SubAsset] public ScriptableEventNoParam cancel;
        [SubAsset] public ScriptableEventNoParam pause;
        [SubAsset] public StringVariable lastDeviceUsedInUI;
        [Tooltip("Runtime Input System ID of the active device; zero means no device.")][SubAsset] public IntVariable activeDeviceId;
        [Tooltip("Reported controller family: None, Generic, Xbox, PlayStation or NintendoSwitch.")][SubAsset] public StringVariable gamepadFamily;
        [Tooltip("Raised after all device and prompt values have been updated.")][SubAsset] public ScriptableEventNoParam inputContextChanged;
        [Tooltip("Device-relative control paths for the current submit or pointer click binding.")][SubAsset] public StringVariable submitControlPath;
        [Tooltip("Display name of the submit control on the current UI device.")][SubAsset] public StringVariable submitDisplayName;
        [Tooltip("Device-relative control paths for the current navigation binding; composite parts are separated by |.")][SubAsset] public StringVariable navigationControlPath;
        [Tooltip("Display names used when navigation controls have no matching icon.")][SubAsset] public StringVariable navigationDisplayName;
        [Tooltip("Device-relative path of the current cancel binding.")][SubAsset] public StringVariable cancelControlPath;
        [Tooltip("Display name used when the cancel binding has no icon.")][SubAsset] public StringVariable cancelDisplayName;



        #region Public Methods
        public void ResetGameplay()
        {
            steer.Value = 0f;
        }

        public void SetDeviceContext(int deviceId, string deviceType, string family, string submitPath, string submitName, string navigationPath, string navigationName, string cancelPath, string cancelName)
        {
            bool hasChanged = activeDeviceId.Value != deviceId || lastDeviceUsedInUI.Value != deviceType || gamepadFamily.Value != family || submitControlPath.Value != submitPath || submitDisplayName.Value != submitName || navigationControlPath.Value != navigationPath || navigationDisplayName.Value != navigationName || cancelControlPath.Value != cancelPath || cancelDisplayName.Value != cancelName;
            activeDeviceId.SetValueWithoutNotify(deviceId);
            lastDeviceUsedInUI.SetValueWithoutNotify(deviceType);
            gamepadFamily.SetValueWithoutNotify(family);
            submitControlPath.SetValueWithoutNotify(submitPath);
            submitDisplayName.SetValueWithoutNotify(submitName);
            navigationControlPath.SetValueWithoutNotify(navigationPath);
            navigationDisplayName.SetValueWithoutNotify(navigationName);
            cancelControlPath.SetValueWithoutNotify(cancelPath);
            cancelDisplayName.SetValueWithoutNotify(cancelName);
            if (hasChanged)
                inputContextChanged.Raise();
        }

        public bool WasMouseLastUsedInUI()
        {
            return lastDeviceUsedInUI.Value == "Mouse";
        }
        #endregion
    }
}
