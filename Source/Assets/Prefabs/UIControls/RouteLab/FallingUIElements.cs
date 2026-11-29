using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Recycles falling UI sprites while keeping an overlay clear, without consuming gameplay randomness.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class FallingUIElements : MonoBehaviour
    {
        [SerializeField] private Sprite[] sprites;
        [Tooltip("Overlay region that falling sprites must not overlap.")][SerializeField] private RectTransform protectedArea;
        [SerializeField, Min(1)] private int count = 24;
        [Tooltip("Square sprite size range in canvas units, including transparent margins.")][SerializeField] private Vector2 sizeRange = new Vector2(140f, 235f);
        [Tooltip("Downward canvas units per unscaled second.")][SerializeField] private Vector2 speedRange = new Vector2(75f, 140f);
        [Tooltip("Maximum gentle rotation speed in degrees per unscaled second.")][SerializeField, Min(0f)] private float rotationSpeed = 16f;

        private struct Element
        {
            public Image image;
            public Vector2 position;
            public float size;
            public float speed;
            public float spin;
            public float angle;
        }

        private RectTransform area;
        private Element[] elements;
        private System.Random random;
        private Rect bounds;
        private Bounds protectedBounds;



        #region MonoBehaviour Methods
        private void Awake()
        {
            area = (RectTransform)transform;
            random = new System.Random();
            elements = new Element[count];
            for (int i = 0; i < elements.Length; i++)
            {
                var child = new GameObject("FallingElement", typeof(RectTransform), typeof(Image));
                child.layer = gameObject.layer;
                child.transform.SetParent(transform, false);
                Image image = child.GetComponent<Image>();
                image.raycastTarget = false;
                image.maskable = false;
                image.preserveAspect = true;
                elements[i].image = image;
            }
        }

        private void OnEnable()
        {
            RefreshBounds();
            for (int i = 0; i < elements.Length; i++)
            {
                ResetElement(i, true);
                ApplyElement(i);
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (area != null) RefreshBounds();
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            for (int i = 0; i < elements.Length; i++)
            {
                elements[i].position.y -= elements[i].speed * delta;
                elements[i].angle += elements[i].spin * delta;
                if (elements[i].position.y < bounds.yMin - elements[i].size * .72f) ResetElement(i, false);
                ApplyElement(i);
            }
        }
        #endregion

        private void RefreshBounds()
        {
            Rect previous = bounds;
            bounds = area.rect;
            if (elements != null && previous.width > 0f && previous.height > 0f)
                for (int i = 0; i < elements.Length; i++)
                {
                    elements[i].position.x = Mathf.LerpUnclamped(bounds.xMin, bounds.xMax, (elements[i].position.x - previous.xMin) / previous.width);
                    elements[i].position.y = Mathf.LerpUnclamped(bounds.yMin, bounds.yMax, (elements[i].position.y - previous.yMin) / previous.height);
                }
            protectedBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(area, protectedArea);
        }

        private void ResetElement(int index, bool initial)
        {
            Element element = elements[index];
            element.image.sprite = sprites[index % sprites.Length];
            element.size = Mathf.Lerp(sizeRange.x, sizeRange.y, (float)random.NextDouble());
            element.speed = Mathf.Lerp(speedRange.x, speedRange.y, (float)random.NextDouble());
            element.spin = Mathf.Lerp(-rotationSpeed, rotationSpeed, (float)random.NextDouble());
            element.angle = Mathf.Lerp(-30f, 30f, (float)random.NextDouble());
            float x = initial ? (index % 6 + .15f + .7f * (float)random.NextDouble()) / 6f : (float)random.NextDouble();
            // Prewarm the entire loop, including its offscreen sections, so new sprites enter immediately.
            float y = (index + (float)random.NextDouble()) / elements.Length;
            float radius = element.size * .72f;
            element.position.x = Mathf.Lerp(bounds.xMin, bounds.xMax, x);
            element.position.y = initial ? Mathf.Lerp(bounds.yMin - radius, bounds.yMax + radius, y) : bounds.yMax + radius;
            element.image.rectTransform.sizeDelta = Vector2.one * element.size;
            elements[index] = element;
        }

        private void ApplyElement(int index)
        {
            Element element = elements[index];
            element.image.rectTransform.anchoredPosition = element.position;
            element.image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, element.angle);
            float radius = element.size * .72f;
            float x = Mathf.Max(protectedBounds.min.x - element.position.x, element.position.x - protectedBounds.max.x, 0f);
            float y = Mathf.Max(protectedBounds.min.y - element.position.y, element.position.y - protectedBounds.max.y, 0f);
            float alpha = Mathf.InverseLerp(radius, radius + 64f, Mathf.Sqrt(x * x + y * y));
            element.image.color = new Color(1f, 1f, 1f, alpha);
            element.image.enabled = alpha > .001f;
        }
    }
}
