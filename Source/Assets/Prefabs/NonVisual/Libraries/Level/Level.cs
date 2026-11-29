using UnityEngine.Localization;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Defines level content and its native localized presentation.</summary>
    [CreateAssetMenu(menuName = "Craze Path/Level")]
    public class Level : ScriptableObject
    {
        public string Name => localizedName.GetLocalizedString();
        public LocalizedString NameReference => localizedName;

        public string Set => localizedSet.GetLocalizedString();
        public LocalizedString SetReference => localizedSet;
        public string set;

        public string nameShort;

        [Tooltip("Complete shared rendering profile; local effects remain on the level prefabs.")] public VisualEnvironmentProfile visualEnvironment;
        public string miniature;
        [Tooltip("Menu cartridge preview rendered from the existing miniature.")] public Sprite menuPreview;
        public Color uiColor;
        public Color lockColor = new Color(0.3f, 0.3f, 0.3f, 1f);
        public DataStore.Keys keys;
        [Header("Localization")]
        [Tooltip("Localized name presentation.")][SerializeField] private LocalizedString localizedName = new LocalizedString();
        [Tooltip("Localized set presentation.")][SerializeField] private LocalizedString localizedSet = new LocalizedString();



    }
}
