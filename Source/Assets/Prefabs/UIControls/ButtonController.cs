using UnityEngine.Localization.Components;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    public class ButtonController : MonoBehaviour
    {
        public event System.Action OnInteractableChanged;

        public ButtonExposed ButtonExposed
        {
            get { return buttonExposed; }
        }
        public ButtonEffect ButtonEffect
        {
            get { return buttonEffect; }
        }
        public Graphic Text
        {
            get { return text; }
        }
        public List<Image> Icons
        {
            get { return icons; }
        }



        public void Refresh()
        {
            if (localizedLabel != null)
                localizedLabel.RefreshString();
        }

        public void SetText(string value)
        {
            if (text is TMP_Text tmpText)
                tmpText.text = value;
            else
                ((Text)text).text = value;
        }

        public void SetInteractable(bool toggle)
        {
            buttonExposed.interactable = toggle;

            if (!toggle)
            {
                background.color = new Color(0.4f, 0.4f, 0.4f, 1f);
                foreach (var icon in icons)
                    icon.color = Color.gray;
            }
            else
            {
                for (int i = 0; i < icons.Count; ++i)
                    icons[i].color = originalIconColors[i];
            }

            OnInteractableChanged?.Invoke();
        }

        public void IconBlink(bool toggle, float duration = 0f)
        {
            if (!gameObject.activeInHierarchy)
                return;

            if (toggle)
            {
                ToolBox.StartCoroutineHolder(gameObject, ref iconBlinkCoroutine, IconBlinkCoroutine(duration));
            }
            else
            {
                iconBlinkCoroutine.StopAllCoroutines();
                foreach (var icon in icons)
                    icon.gameObject.SetActive(true);
            }
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Tooltip("Shared Presentation contract.")][SerializeField] private PresentationSO presentationSO;
        private enum ButtonSound
        {
            Normal,
            None,
            Back,
            On,
            Off,
            ScrollRect
        }



        [SerializeField] private ButtonExposed buttonExposed;
        [SerializeField] private ButtonEffect  buttonEffect;
        [Tooltip("Button label rendered with TextMesh Pro or the existing uGUI text component.")][SerializeField] private Graphic text;
        [SerializeField] private Image         background;
        [SerializeField] private List<Image>   icons;
        [Tooltip("Native localization component driving the label, when this button has localized text.")][SerializeField] private LocalizeStringEvent localizedLabel;
        [SerializeField] private ButtonSound   buttonSound;
        [Tooltip("Apply drop shadows to button labels and icons.")][SerializeField] private bool useDropShadows = true;

        [HideInInspector] [SerializeField] private List<Color> originalIconColors;

        private CoroutineHolder iconBlinkCoroutine;



        void Awake()
        {
            ButtonExposed.onPointerDown.AddListener(() =>
            {
                if (!ButtonExposed.interactable)
                {
                    presentationSO.PlaySound(SoundCue.ButtonDownInactive);
                    return;
                }

                switch (buttonSound)
                {
                    case ButtonSound.Normal:
                    case ButtonSound.Back:
                    case ButtonSound.On:
                    case ButtonSound.Off:
                        presentationSO.PlaySound(SoundCue.ButtonDown);
                        break;

                    case ButtonSound.ScrollRect:
                        presentationSO.PlaySound(SoundCue.ButtonDownScrollRect);
                        break;
                }
            });

            ButtonExposed.onPointerUp.AddListener(() =>
            {
                if (!ButtonExposed.interactable)
                    return;

                switch (buttonSound)
                {
                    case ButtonSound.Normal:
                        presentationSO.PlaySound(SoundCue.ButtonUp);
                        break;

                    case ButtonSound.Back:
                        presentationSO.PlaySound(SoundCue.ButtonUpBack);
                        break;

                    case ButtonSound.On:
                        presentationSO.PlaySound(SoundCue.ButtonUpON);
                        break;

                    case ButtonSound.Off:
                        presentationSO.PlaySound(SoundCue.ButtonUpOFF);
                        break;
                }
            });
        }

        void OnDisable()
        {
            Revert();
        }

        private void Revert()
        {
            for (int i = 0; i < icons.Count; ++i)
            {
                icons[i].color = originalIconColors[i];
                icons[i].gameObject.SetActive(true);
            }
        }

        private IEnumerator IconBlinkCoroutine(float duration)
        {
            while (true)
            {
                foreach (var icon in icons)
                    icon.gameObject.SetActive(true);
                yield return new WaitForSeconds(duration * 0.5f);

                foreach (var icon in icons)
                    icon.gameObject.SetActive(false);
                yield return new WaitForSeconds(duration * 0.5f);
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            RectTransform rectTransform = GetComponent<RectTransform>();
            rectTransform.localRotation = Quaternion.identity;
            rectTransform.localScale    = Vector3.one;

            Image image         = GetComponent<Image>();
            image.sprite        = null;
            image.color         = Color.clear;
            //image.material    = null;
            image.raycastTarget = true;

            buttonExposed = GetComponent<ButtonExposed>();
            if (buttonExposed == null)
            {
                Debug.LogError($"Incorrect ButtonController: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
            else
            {
                buttonExposed.interactable = true;
                buttonExposed.transition   = Selectable.Transition.None;
            }

            buttonEffect = GetComponent<ButtonEffect>();
            if (buttonEffect == null)
                Debug.LogError($"Incorrect ButtonController: {ToolBox.GetChildPath(root, toValidate, true)}");

            if (background == null)
                Debug.LogError($"Incorrect ButtonController: {ToolBox.GetChildPath(root, toValidate, true)}");
            if (text == null && icons.Count == 0)
                Debug.LogError($"Incorrect ButtonController: {ToolBox.GetChildPath(root, toValidate, true)}");
            if (text != null)
                text.name = "Text";
            if (background != null)
                background.name = "Background";
            foreach (var icon in icons)
                icon.name = "Icon";

            if (text != null)
            {
                if (!text.transform.IsChildOf(transform))
                    Debug.LogError($"Incorrect ButtonController: {ToolBox.GetChildPath(root, toValidate, true)}");
                text.rectTransform.localRotation = Quaternion.identity;
                text.rectTransform.localScale    = Vector3.one;

                if (text is TMP_Text tmpText)
                {
                    tmpText.richText = true;
                }
                else if (text is Text uiText)
                {
                    uiText.lineSpacing = 1f;
                    uiText.supportRichText = true;
                    uiText.alignment = TextAnchor.MiddleCenter;
                    uiText.alignByGeometry = false;
                    uiText.resizeTextMinSize = 10;
                    uiText.resizeTextMaxSize = 200;
                }
                else
                    Debug.LogError($"Incorrect button label: {ToolBox.GetChildPath(root, toValidate, true)}");

                text.raycastTarget = false;

                Shadow shadow = text.GetComponent<Shadow>();
                if (useDropShadows && text is Text)
                {
                    if (shadow == null)
                        shadow = text.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = Color.black;
                    shadow.useGraphicAlpha = false;
                    if (shadow.effectDistance.magnitude < 5f)
                        Debug.LogError($"Incorrect ButtonController: {ToolBox.GetChildPath(root, toValidate, true)}");
                }
                else if (shadow != null)
                    DestroyImmediate(shadow);

                text.transform.SetAsLastSibling();
            }

            if (background != null)
            {
                if (!background.transform.IsChildOf(transform))
                    Debug.LogError($"Incorrect ButtonController: {ToolBox.GetChildPath(root, toValidate, true)}");
                background.rectTransform.localRotation = Quaternion.identity;
                background.rectTransform.localScale    = Vector3.one;

                //background.material     = null;
                background.raycastTarget  = false;
                background.useSpriteMesh  = false;
                background.preserveAspect = true;

                Shadow shadow = background.GetComponent<Shadow>();
                if (shadow != null)
                    DestroyImmediate(shadow);
            }

            originalIconColors = new List<Color>();
            foreach (var icon in icons)
            {
                if (!icon.transform.IsChildOf(transform))
                    Debug.LogError($"Incorrect ButtonController: {ToolBox.GetChildPath(root, toValidate, true)}");
                icon.rectTransform.localScale = Vector3.one;

                //icon.material     = null;
                icon.raycastTarget  = false;
                icon.type           = Image.Type.Simple;
                icon.useSpriteMesh  = false;
                icon.preserveAspect = true;

                Shadow shadow = icon.GetComponent<Shadow>();
                if (useDropShadows)
                {
                    if (shadow == null)
                    {
                        shadow = icon.gameObject.AddComponent<Shadow>();
                        shadow.effectColor = Color.black;
                    }
                    shadow.useGraphicAlpha = false;
                    if (shadow.effectDistance.magnitude < 5f)
                        Debug.LogError($"Incorrect ButtonController: {ToolBox.GetChildPath(root, toValidate, true)}");
                }
                else if (shadow != null)
                    DestroyImmediate(shadow);

                originalIconColors.Add(icon.color);
            }

        }
#endif
    }
}
