using UnityEngine.Localization;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Defines achievement content and its native localized presentation.</summary>
    [CreateAssetMenu(menuName = "Craze Path/Achievement")]
    public class Achievement : ScriptableObject
    {
        public enum Section
        {
            General,
            Level,
            Avatar
        }


        public string Description => localizedDescription.GetLocalizedString();
        public LocalizedString DescriptionReference => localizedDescription;
        public string Title => localizedTitle.GetLocalizedString();
        public LocalizedString TitleReference => localizedTitle;
        public GameObject arbiter;
        public Section section;
        public Sprite icon;
        [Header("Localization")]
        [Tooltip("Localized description presentation.")][SerializeField] private LocalizedString localizedDescription = new LocalizedString();
        [Tooltip("Localized title presentation.")][SerializeField] private LocalizedString localizedTitle = new LocalizedString();



    }
}
