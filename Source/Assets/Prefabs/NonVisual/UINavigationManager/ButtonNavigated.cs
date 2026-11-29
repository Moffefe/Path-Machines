using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;



namespace CrazePath
{
    [DisallowMultipleComponent]
    public class ButtonNavigated : MonoBehaviour
    {
        public static event Action<ButtonNavigated> OnSubmit;
        public static event Action<ButtonNavigated> OnSelect;
        public static event Action<ButtonNavigated> OnDeselect;

        public ButtonController ButtonController{ get {LazyInit(); return buttonController; } }
        public RectTransform RectTransform { get { LazyInit(); return rectTransform; } }

        [Tooltip("If set, that button will automatically draw focus when enabled")]
        public bool isDefault;
        [Tooltip("The control provides its own focus outline instead of the shared navigation marker.")]
        public bool hasOwnFocusVisual;
        [Tooltip("Set that if button is part of menu. Like < > buttons on panel top, or up/down buttons in ScrollRect")]
        public DirectionalMenuNavigated directionalMenu;

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        ButtonController buttonController;
        RectTransform rectTransform;



        #region Event Handlers
        void ButtonOnSubmit()
        {
            OnSubmit?.Invoke(this);
        }

        void ButtonOnSelect()
        {
            OnSelect?.Invoke(this);
        }

        void ButtonOnDeselect()
        {
            OnDeselect?.Invoke(this);
        }
        #endregion

        #region MonoBehaviour Events
        void Awake()
        {
            LazyInit();
            buttonController.ButtonExposed.onSubmit.AddListener(ButtonOnSubmit);
            buttonController.ButtonExposed.onSelect.AddListener(ButtonOnSelect);
            buttonController.ButtonExposed.onDeselect.AddListener(ButtonOnDeselect);
        }

        void OnEnable()
        {
            if (isDefault && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(gameObject);
            }
        }
        #endregion

        void LazyInit()
        {
            if (buttonController) return;
            buttonController = GetComponent<ButtonController>();
            rectTransform = GetComponent<RectTransform>();
        }
    }
}
