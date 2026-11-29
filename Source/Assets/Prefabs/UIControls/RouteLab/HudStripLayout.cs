using UnityEngine;



namespace CrazePath
{
    /// <summary>Keeps independently faded HUD modules aligned in the same resizable desktop strip.</summary>
    public sealed class HudStripLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform composition;
        [Tooltip("Width at which the HUD reaches its authored size.")][SerializeField, Min(1f)] private float referenceWidth = 1920f;
        [Tooltip("Uniform size of the instruments relative to their authored dimensions.")][SerializeField, Range(0.1f, 1f)] private float contentScale = 0.7f;



        private void OnEnable() => Refresh();

        private void OnRectTransformDimensionsChange()
        {
            if (composition != null) Refresh();
        }

        private void Refresh()
        {
            float width = Mathf.Max(1f, ((RectTransform)transform).rect.width);
            float scale = Mathf.Min(1f, width / referenceWidth) * contentScale;
            composition.localScale = Vector3.one * scale;
            composition.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width / scale);
        }
    }
}
