using System;
using UnityEngine;



namespace CrazePath
{
    public abstract class StartSegment : Multiton<StartSegment>
    {
        public static event Action<StartSegment> OnSet;
        public static event Action<StartSegment> OnGo;



        public abstract void Set(Action onResult);

        public abstract void Go(Action onResult);

        protected virtual void OnSetRaise()
        {
            OnSet?.Invoke(this);
        }

        protected virtual void OnGoRaise()
        {
            OnGo?.Invoke(this);
        }

#if UNITY_EDITOR
        public abstract void Validate(Transform root, Transform toValidate);
#endif
    }
}