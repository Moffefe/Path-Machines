using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;



namespace CrazePath
{
    public class ClickableImage : MonoBehaviour, IPointerClickHandler
    {
        public Action<ClickableImage> PointerClick;



        #region Event handlers
        public void OnPointerClick(PointerEventData eventData)
        {
            PointerClick?.Invoke(this);
        }
        #endregion
    }
}