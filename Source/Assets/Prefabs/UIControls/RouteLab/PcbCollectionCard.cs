using TMPro;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Presents a collection item with independent inspection, ownership and navigation states.</summary>
    public sealed class PcbCollectionCard : MonoBehaviour
    {
        public ButtonController Controller => controller;

        [SerializeField] private ButtonController controller;
        [SerializeField] private Image preview;
        [SerializeField] private Image selection;
        [SerializeField] private Image caption;
        [SerializeField] private Image currency;
        [SerializeField] private TMP_Text amount;
        [SerializeField] private GameObject price;
        [SerializeField] private GameObject locked;
        [SerializeField] private GameObject equipped;



        #region Public Methods
        public void Refresh(Sprite thumbnail, string label, string cost, Sprite resource, bool isLocked, bool concealed, bool inspected, bool isEquipped, Color? swatch = null, bool previewOnly = false)
        {
            controller.SetText(label);
            preview.sprite = thumbnail;
            preview.color = concealed ? Color.black : swatch ?? Color.white;
            preview.preserveAspect = true;
            selection.gameObject.SetActive(inspected);
            caption.color = inspected ? new Color32(255, 209, 19, 255) : new Color32(25, 29, 30, 235);
            controller.Text.color = inspected ? new Color32(15, 25, 26, 255) : new Color32(240, 241, 233, 255);
            caption.gameObject.SetActive(!previewOnly);
            controller.Text.gameObject.SetActive(!previewOnly);
            price.SetActive(!previewOnly && !string.IsNullOrEmpty(cost));
            TMP_Text text = (TMP_Text)controller.Text;
            caption.rectTransform.anchorMin = new Vector2(0f, 0.19f);
            caption.rectTransform.anchorMax = new Vector2(1f, 0.39f);
            text.rectTransform.anchorMin = caption.rectTransform.anchorMin;
            text.rectTransform.anchorMax = caption.rectTransform.anchorMax;
            text.fontSizeMax = 17f;
            text.fontSizeMin = 10.2f;
            preview.rectTransform.anchorMin = new Vector2(0f, previewOnly ? 0f : 0.42f);
            preview.rectTransform.offsetMin = new Vector2(16f, previewOnly ? 14f : 0f);
            amount.text = cost;
            currency.sprite = resource;
            locked.SetActive(isLocked);
            equipped.SetActive(!previewOnly && isEquipped);
        }
        #endregion
    }
}
