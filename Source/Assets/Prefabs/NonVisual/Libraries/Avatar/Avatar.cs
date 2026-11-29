using UnityEngine.Localization;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Defines avatar content and its native localized presentation.</summary>
    [CreateAssetMenu(menuName = "Craze Path/Avatar")]
    public class Avatar : ScriptableObject
    {
        public string Name => localizedName.GetLocalizedString();
        public LocalizedString NameReference => localizedName;
        public uint price;
        public uint priceNanoCrystal;
        public uint health;
        [Tooltip("Baked menu thumbnail of the actual machine model.")] public Sprite menuPreview;
        public Vector3 positionCorrection;
        public Vector3 positionCorrection_1;
        public DataStore.Keys keys;

        public string Batch => localizedBatch.GetLocalizedString();
        public LocalizedString BatchReference => localizedBatch;
        public string batch;                                                                            // Może, ale nie musi być to nazwa Set'a
        [Header("Localization")]
        [Tooltip("Localized name presentation.")][SerializeField] private LocalizedString localizedName = new LocalizedString();
        [Tooltip("Localized batch presentation.")][SerializeField] private LocalizedString localizedBatch = new LocalizedString();



    }
}
