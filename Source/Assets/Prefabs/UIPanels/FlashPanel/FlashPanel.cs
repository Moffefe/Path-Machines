using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    public class FlashPanel : Singleton<FlashPanel>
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

        public void ShowAndHide(float duration)
        {
            Show(true, duration * 0.5f);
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
            yield return new WaitForSeconds(duration * 0.5f);
            Show(false, duration * 0.5f);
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
                //image.material    = null;
                image.raycastTarget = false;
            }
            catch
            {
                Debug.LogError($"Incorrect FlashPanel: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}