using UnityEngine.Localization;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Defines challenge content and its native localized presentation.</summary>
    [CreateAssetMenu(menuName = "Craze Path/Challenge")]
    public class Challenge : ScriptableObject
    {
        public string Name => localizedName.GetLocalizedString();
        public LocalizedString NameReference => localizedName;
        public string Description => GetDescription();
        public LocalizedString DescriptionReference => localizedDescription;
        public GameObject arbiter;
        public List<string> compatibleLevels;
        public int minKeys;
        [Header("Localization")]
        [Tooltip("Localized name presentation.")][SerializeField] private LocalizedString localizedName = new LocalizedString();
        [Tooltip("Localized description presentation.")][SerializeField] private LocalizedString localizedDescription = new LocalizedString();



        public string GetDescription(int target = 0)
        {
            return localizedDescription.GetLocalizedString(new { target });
        }
    }
}
