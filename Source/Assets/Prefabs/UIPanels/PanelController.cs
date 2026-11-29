using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    public class PanelController : MonoBehaviour
    {
        public bool CanGoBack => onBack != null;

        public bool Interactable
        {
            get { return gameObject.activeInHierarchy && fadingGroup.currentFade != Fade.Out; }
        }



        public void Show(bool toggle, float fadeTime)
        {
            fadingGroup.StartFade(toggle ? Fade.In : Fade.Out, fadeTime, () =>
            {
                if (!toggle)
                    gameObject.SetActive(false);
            });

            menuStateSO.SetPanelState(gameObject.name, toggle, CanGoBack);
        }

        public void SetBackAction(Action action) => onBack = action;

        public void GoBack()
        {
            if (Interactable) onBack?.Invoke();
        }

        [Tooltip("Shared MenuState contract.")][SerializeField] private MenuStateSO menuStateSO;
        private void OnDisable() => menuStateSO.SetPanelState(gameObject.name, false);

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private FadingGroup fadingGroup;
        private Action onBack;



#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            RectTransform rectTransform = GetComponent<RectTransform>();
            rectTransform.localRotation = Quaternion.identity;
            rectTransform.localScale    = Vector3.one;

            if (GetComponent<Image>() != null)
                Debug.LogError($"Unnecessary image in PanelController: {ToolBox.GetChildPath(root, toValidate, true)}");

            CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                Debug.LogError($"Incorrect PanelController: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
            else
            {
                canvasGroup.alpha              = 1f;
                canvasGroup.interactable       = true;
                canvasGroup.blocksRaycasts     = true;
                canvasGroup.ignoreParentGroups = false;
            }

            fadingGroup = GetComponent<FadingGroup>();
            if (fadingGroup == null)
                Debug.LogError($"Missing FadingGroup in PanelController: {ToolBox.GetChildPath(root, toValidate, true)}");

            foreach (var image in GetComponentsInChildren<Image>())
            {
                if (image.GetComponentInParent<ButtonController>() != null ||
                    image.GetComponentInParent<Selectable>()       != null)
                    continue;

                //image.material = null;
                image.raycastTarget = false;
            }

            try
            {
                Component panelLogic = gameObject.GetComponents<Component>().First(element => element != this && element.GetType().GetMethod("Show") != null);

                if (panelLogic.GetType().GetProperty("Interactable", BindingFlags.Public | BindingFlags.Instance) == null)
                    throw new Exception();

                var show = panelLogic.GetType().GetMethod("Show", BindingFlags.Public | BindingFlags.Instance);
                if (show.GetParameters()[0].Name != "toggle" ||
                    show.GetParameters()[1].Name != "fadeTime")
                {
                    throw new Exception();
                }

                var reShow = panelLogic.GetType().GetMethod("ReShow", BindingFlags.Public | BindingFlags.Instance);
                if (reShow.GetParameters().Length  != 1 ||
                    reShow.GetParameters()[0].Name != "fadeTime")
                {
                    throw new Exception();
                }

                if (panelLogic.GetType().GetMethod("OnDisable", BindingFlags.NonPublic | BindingFlags.Instance) == null ||
                    panelLogic.GetType().GetMethod("Revert",    BindingFlags.NonPublic | BindingFlags.Instance) == null ||
                    panelLogic.GetType().GetMethod("Refresh",   BindingFlags.NonPublic | BindingFlags.Instance) == null)
                {
                    throw new Exception();
                }

                panelLogic.GetType().GetMethod("Validate", BindingFlags.Public | BindingFlags.Instance).Invoke(panelLogic, new object[] { root, toValidate });
            }
            catch
            {
                Debug.LogError($"Incorrect panel-logic in: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}
