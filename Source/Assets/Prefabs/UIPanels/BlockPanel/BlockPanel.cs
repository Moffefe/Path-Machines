using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    public class BlockPanel : Singleton<BlockPanel>
    {
        public bool Interactable
        {
            get { return panelController.Interactable; }
        }



        public void Show(bool toggle, float fadeTime)
        {
            panelController.Show(toggle, fadeTime);
        }

        public void ReShow(float fadeTime)
        {
            Show(true, fadeTime);
        }

        public void ShowImmediate(bool toggle)
        {
            Show(toggle, 0f);
        }

        public void ShowAndHide(float duration)
        {
            ShowImmediate(true);
            ToolBox.StartCoroutineHolder(gameObject, ref showAndHideCoroutine, ShowAndHideCoroutine(duration));
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private PanelController panelController;
        private CoroutineHolder showAndHideCoroutine;



        void OnDisable()
        {
            Revert();
        }

        private void Revert()
        {

        }

        private void Refresh()
        {
            
        }

        private IEnumerator ShowAndHideCoroutine(float duration)
        {
            yield return new WaitForSeconds(duration);
            ShowImmediate(false);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                panelController = GetComponent<PanelController>();
                if (panelController == null)
                    throw new Exception();

                var background = transform.Find("Background");

                Image image         = background.GetComponent<Image>();
                image.sprite        = null;
                image.color         = Color.clear;
                //image.material    = null;
                image.raycastTarget = true;

                ButtonExposed button = background.GetComponent<ButtonExposed>();
                button.interactable  = true;
            }
            catch
            {
                Debug.LogError($"Incorrect BlockPanel: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}
