using System;
using System.Linq;
using TMPro;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Maps device-relative input controls to the installed neutral and desktop TMP icons.</summary>
    [CreateAssetMenu(fileName = "InputPrompts", menuName = "Path Machines/UI/Input Prompts")]
    public class InputPromptLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string deviceType;
            public string controlPath;
            public string[] spriteNames;
        }

        public TMP_SpriteAsset SpriteAsset => spriteAsset;

        [Tooltip("Default TMP sprite asset with neutral gamepad and keyboard/mouse fallbacks.")][SerializeField] private TMP_SpriteAsset spriteAsset;
        [Tooltip("Icons for physical controls, independent of the action or panel using them.")][SerializeField] private Entry[] entries = Array.Empty<Entry>();



        #region Public Methods
        public string GetText(string deviceType, string controlPath, string displayName)
        {
            Entry entry = entries.FirstOrDefault(item => item.deviceType == deviceType && string.Equals(item.controlPath, controlPath, StringComparison.OrdinalIgnoreCase));
            if (entry != null)
                return string.Join(" ", entry.spriteNames.Select(name => "<sprite name=\"" + name + "\">"));

            string[] parts = controlPath.Split('|');
            var matches = parts.Select(part => entries.FirstOrDefault(item => item.deviceType == deviceType && string.Equals(item.controlPath, part, StringComparison.OrdinalIgnoreCase))).ToArray();
            if (matches.Length > 0 && matches.All(item => item != null))
                return string.Join(" ", matches.SelectMany(item => item.spriteNames).Select(name => "<sprite name=\"" + name + "\">"));

            return string.IsNullOrEmpty(displayName) ? string.Empty : "<noparse>" + displayName + "</noparse>";
        }
        #endregion
    }
}
