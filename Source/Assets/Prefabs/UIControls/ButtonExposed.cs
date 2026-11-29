using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;



namespace CrazePath
{
    public class ButtonExposed : Button
    {
        public UnityEvent onSubmit;
        public UnityEvent onPointerDown;
        public UnityEvent onPointerUp;
        public UnityEvent onSelect;
        public UnityEvent onDeselect;
        public UnityEvent onPointerEnter;
        public UnityEvent onPointerExit;



        // Submit
        public override void OnSubmit(BaseEventData eventData)
        {
            base.OnSubmit(eventData);
            onSubmit?.Invoke();
        }

        // Down/Up
        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            onPointerDown?.Invoke();
        }
        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            onPointerUp?.Invoke();
        }

        // Select/Deselect
        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            onSelect?.Invoke();
        }
        public override void OnDeselect(BaseEventData eventData)
        {
            base.OnDeselect(eventData);
            onDeselect?.Invoke();
        }

        // Enter/Exit
        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            onPointerEnter?.Invoke();
        }
        public override void OnPointerExit(PointerEventData eventData)
        {
            base.OnPointerExit(eventData);
            onPointerExit?.Invoke();
        }
    }
}