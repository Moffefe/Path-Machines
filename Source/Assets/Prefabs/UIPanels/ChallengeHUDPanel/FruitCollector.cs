using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath.ChallengeSubpanels
{
    /// <summary>Displays a challenge target, its real progress and its completed state.</summary>
    [Serializable]
    public class FruitCollector
    {
        [SerializeField] private Transform transform;
        [Tooltip("Normal challenge background, separate from its contents.")][SerializeField] private Transform bg;
        [Tooltip("Completed background and check mark, separate from its contents.")][SerializeField] private Transform bg_check;
        [Tooltip("Existing named target icons used by collect and dodge arbiters.")][SerializeField] private Transform images;
        [SerializeField] private TMP_Text text_0;
        [Tooltip("Horizontal filled image showing current progress divided by the target.")][SerializeField] private Image progressFill;

        private int current;
        private int target;
        private bool completed;



        #region Public Methods
        public void Show(bool toggle, string imageName = null)
        {
            transform.gameObject.SetActive(toggle);
            if (toggle)
            {
                current = 0;
                target = 0;
                completed = false;
                ToolBox.ActivateChildren(images, false);
                ToolBox.ActivateChildren(images, true, imageName);
                Refresh();
            }
        }

        public void UpdateCounterText(int value)
        {
            current = value;
            target = 0;
            Refresh();
        }

        public void UpdateCounterText(int value_0, int value_1)
        {
            current = value_0;
            target = value_1;
            Refresh();
        }

        public void UpdateBG(bool check)
        {
            completed = check;
            Refresh();
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            ToolBox.CheckPanelReferences(toValidate, transform, bg, bg_check, images, text_0, progressFill);
            if (images.childCount < 1 || progressFill.type != Image.Type.Filled || progressFill.fillMethod != Image.FillMethod.Horizontal)
                Debug.LogError($"Incorrect challenge progress display: {ToolBox.GetChildPath(root, toValidate, true)}");
        }
#endif
        #endregion

        private void Refresh()
        {
            text_0.text = target > 0 ? $"{FormatValue(current)} / {FormatValue(target)}" : FormatValue(current);
            progressFill.fillAmount = target > 0 ? Mathf.Clamp01((float)current / target) : 0f;
            bg.gameObject.SetActive(!completed);
            bg_check.gameObject.SetActive(completed);
        }

        private static string FormatValue(int value) => value.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '\u202f');
    }
}
