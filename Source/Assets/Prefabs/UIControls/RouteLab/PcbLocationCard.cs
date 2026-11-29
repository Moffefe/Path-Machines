using TMPro;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Presents a reusable preview cartridge without owning selection, purchases or game data.</summary>
    public sealed class PcbLocationCard : MonoBehaviour
    {
        public ButtonController Controller => controller;

        [SerializeField] private ButtonController controller;
        [SerializeField] private Image preview;
        [SerializeField] private Image selectedFrame;
        [SerializeField] private GameObject locked;
        [SerializeField] private GameObject price;
        [SerializeField] private TMP_Text amount;



        #region Public Methods
        public void Refresh(Sprite thumbnail, string label, bool isLocked, long cost, bool selected)
        {
            preview.sprite = thumbnail;
            preview.color = isLocked ? new Color(0.5f, 0.5f, 0.5f, 1f) : Color.white;
            controller.SetText(label);
            locked.SetActive(isLocked);
            price.SetActive(isLocked);
            amount.text = cost.ToString();
            selectedFrame.gameObject.SetActive(selected);
        }
        #endregion
    }
}
