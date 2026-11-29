using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>
    /// Controlls markers that show focus on UI elements
    /// </summary>
    public class UINavigationMarker : Singleton<UINavigationMarker>
    {
        public void Select(ButtonNavigated buttonNavigated)
        {
            bool IsNotAssigned(ButtonNavigated bn)
            {
                return bn != buttonNavigated_0 &&
                       bn != buttonNavigated_1;
            }
            ButtonNavigated FindNext()
            {
                ButtonNavigated result = null;
                var dm = buttonNavigated.directionalMenu;
                if (dm)
                {
                    if (dm.up && IsNotAssigned(dm.up))
                        result = dm.up;
                    else if (dm.down && IsNotAssigned(dm.down))
                        result = dm.down;
                    else if (dm.left && IsNotAssigned(dm.left))
                        result = dm.left;
                    else if (dm.right && IsNotAssigned(dm.right))
                        result = dm.right;
                }
                return result;
            }

            Deselect();
            buttonNavigated_0 = buttonNavigated;
            buttonNavigated_1 = FindNext();
            mask = buttonNavigated_0.GetComponentInParent<RectMask2D>();
            maskableImage = buttonNavigated_0.GetComponentsInChildren<Image>().FirstOrDefault(element => element.maskable);
        }

        public void Deselect()
        {
            square_0.gameObject.SetActive(false);
            square_1.gameObject.SetActive(false);
            buttonNavigated_0 = null;
            buttonNavigated_1 = null;
            mask = null;
            maskableImage = null;
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] RectTransform square_0;
        [SerializeField] RectTransform square_1;
        [SerializeField] Vector2 sizeOffset;
        [SerializeField] Vector2 sizeMin;

        ButtonNavigated buttonNavigated_0;
        ButtonNavigated buttonNavigated_1;
        RectMask2D mask;
        Image maskableImage;

        Vector3 lastButtonPosition;



        #region Event Handlers
        void ButtonNavigated_OnSelect(ButtonNavigated buttonNavigated)
        {
            if (buttonNavigated.hasOwnFocusVisual)
                Deselect();
            else
                Select(buttonNavigated);
        }
        #endregion

        #region MonoBehaviour Events
        protected override void Awake()
        {
            base.Awake();
            Deselect();
        }

        void OnEnable()
        {
            ButtonNavigated.OnSelect += ButtonNavigated_OnSelect;
        }

        private void OnDisable()
        {
            ButtonNavigated.OnSelect -= ButtonNavigated_OnSelect;
        }

        void Update()
        {
            if (ShowWhenStaticAndVisible())
            {
                PlaceMarker(buttonNavigated_0, square_0);
                PlaceMarker(buttonNavigated_1, square_1);
            }
        }
        #endregion

        bool ShowWhenStaticAndVisible()
        {
            bool result = false;

            if (buttonNavigated_0)
            {
                var delta = buttonNavigated_0.RectTransform.position - lastButtonPosition;
                lastButtonPosition = buttonNavigated_0.RectTransform.position;

                var isStatic = delta.magnitude < 0.001f;
                var isNotMasked = true;

                if (mask != null && maskableImage != null)
                {
                    // Check if the center point of the button is inside the mask rectangle
                    if (!RectTransformUtility.RectangleContainsScreenPoint(mask.rectTransform, ToolBoxUI.GetWorldCenter(buttonNavigated_0.RectTransform)))
                        isNotMasked = false;
                }

                result = isStatic && isNotMasked;
                square_0.gameObject.SetActive(result);
                square_1.gameObject.SetActive(result);
            }

            return result;
        }

        void PlaceMarker(ButtonNavigated buttonNavigated, RectTransform marker)
        {
            if (!buttonNavigated || !buttonNavigated.gameObject.activeInHierarchy)
            {
                marker.gameObject.SetActive(false);
                return;
            }

            marker.gameObject.SetActive(true);
            marker.position = ToolBoxUI.GetWorldCenter(buttonNavigated.RectTransform);

            var size = buttonNavigated.RectTransform.rect.size + sizeOffset;
            size.x = Mathf.Max(sizeMin.x, size.x);
            size.y = Mathf.Max(sizeMin.y, size.y);
            marker.sizeDelta = size;
        }
    }
}
