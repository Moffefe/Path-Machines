using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    [Serializable]
    public abstract class ScrollRectRow : MonoBehaviour
    {
        public abstract RectTransform RectTransform
        {
            get;
        }
        public abstract bool IsSelected
        {
            get;
        }
        public virtual bool IsSelectable => true;                // Gets a value indicating whether this row can be selected in the scroll rect and become highlighted.

        public abstract void Show(params object[] parameters);
        public abstract void Select();
    }
}