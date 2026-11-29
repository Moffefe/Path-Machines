using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class ToolBoxUI
    {
        /// <summary>Scrolls a layout-driven card into the visible viewport without changing its layout position.</summary>
        public static void RevealCard(UnityEngine.UI.ScrollRect scroll, RectTransform card)
        {
            Canvas.ForceUpdateCanvases();
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, card);
            Vector2 offset = scroll.content.anchoredPosition;
            if (scroll.horizontal)
            {
                if (bounds.min.x < scroll.viewport.rect.xMin) offset.x += scroll.viewport.rect.xMin - bounds.min.x;
                if (bounds.max.x > scroll.viewport.rect.xMax) offset.x -= bounds.max.x - scroll.viewport.rect.xMax;
            }
            if (scroll.vertical)
            {
                if (bounds.max.y > scroll.viewport.rect.yMax) offset.y -= bounds.max.y - scroll.viewport.rect.yMax;
                if (bounds.min.y < scroll.viewport.rect.yMin) offset.y += scroll.viewport.rect.yMin - bounds.min.y;
            }
            scroll.StopMovement();
            scroll.content.anchoredPosition = offset;
        }

        public static bool IsMenuVisible(MenuStateSO menuStateSO) => menuStateSO.IsMenuVisible;

        public static bool IsFreeSpot(MenuStateSO menuStateSO) => menuStateSO.IsFreeSpot;

        /// <summary>
        /// Retrieves the center of a RectTransform in world space. Useful when the origin of the RectTransform is not at its center.
        /// </summary>
        public static Vector3 GetWorldCenter(RectTransform rectTransform)
        {
            var corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);
            var result = Vector3.zero;

            foreach (Vector3 corner in corners)
                result += corner;

            return result / 4f;
        }
    }
}
