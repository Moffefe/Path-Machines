using UnityEngine.Localization;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Defines upgrade content and its native localized presentation.</summary>
    [CreateAssetMenu(menuName = "Craze Path/Upgrade")]
    public class Upgrade : ScriptableObject
    {
        public string Name => localizedName.IsEmpty ? string.Empty : localizedName.GetLocalizedString();
        public LocalizedString NameReference => localizedName;
        public uint price;
        public uint priceNanoCrystal;
        public string hook;
        [Tooltip("Baked menu thumbnail of the actual accessory or module.")] public Sprite menuPreview;
        public string[] extraData;
        public DataStore.Keys keys;
        [Header("Localization")]
        [Tooltip("Localized name presentation.")][SerializeField] private LocalizedString localizedName = new LocalizedString();



    }
}
