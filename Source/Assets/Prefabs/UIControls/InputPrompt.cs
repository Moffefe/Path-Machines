using TMPro;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Renders a SOAP input prompt without reading devices or actions from the UI.</summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class InputPrompt : MonoBehaviour
    {
        public enum Command { Submit, Navigate, Cancel }

        [Tooltip("Shared device and resolved binding context.")][SerializeField] private PlayerInputSO playerInputSO;
        [Tooltip("Physical control to TMP icon mapping.")][SerializeField] private InputPromptLibrary library;
        [Tooltip("Prompt supplied by the input receiver.")][SerializeField] private Command command;
        [SerializeField] private TMP_Text label;



        #region MonoBehaviour Methods
        private void OnEnable()
        {
            playerInputSO.inputContextChanged.OnRaised += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            playerInputSO.inputContextChanged.OnRaised -= Refresh;
        }

        private void Reset()
        {
            label = GetComponent<TMP_Text>();
        }
        #endregion

        #region Public Methods
        public void Refresh()
        {
            string path = command == Command.Submit ? playerInputSO.submitControlPath.Value : command == Command.Navigate ? playerInputSO.navigationControlPath.Value : playerInputSO.cancelControlPath.Value;
            string displayName = command == Command.Submit ? playerInputSO.submitDisplayName.Value : command == Command.Navigate ? playerInputSO.navigationDisplayName.Value : playerInputSO.cancelDisplayName.Value;
            label.spriteAsset = library.SpriteAsset;
            label.text = library.GetText(playerInputSO.lastDeviceUsedInUI.Value, path, displayName);
        }
        #endregion
    }
}
