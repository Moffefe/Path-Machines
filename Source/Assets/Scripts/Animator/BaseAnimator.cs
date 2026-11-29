using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class BaseAnimator : MonoBehaviour
    {
        public bool cull;
        public bool start;
        public bool saveDefaults = true;

        [NonSerialized] public float time;



        public virtual void StartAnimation()
        {
            animationCoroutine.StartCoroutine(TimerCoroutine());
        }

        public void StopAnimation(bool revert = false)
        {
            animationCoroutine?.StopAllCoroutines();
            if (revert)
                defaultValues.ForEach(element => element.Revert());
        }

        public bool IsAnimating()
        {
            return animationCoroutine != null && animationCoroutine.Running;
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        protected class DefaultValue
        {
            private string                       propertyName;
            private object                       component;
            private object                       value;
            private System.Reflection.MethodInfo setter;

            public DefaultValue(string propertyName, object component, object value)
            {
                this.propertyName = propertyName;
                this.component    = component;
                this.value        = value;

                switch (propertyName)
                {
                    case "_EmissionColor":
                        break;

                    default:
                        setter = component.GetType().GetProperty(propertyName).GetSetMethod();
                        break;
                }
            }

            public void Revert()
            {
                switch (propertyName)
                {
                    case "_EmissionColor":
                        ((Material)component).SetColor("_EmissionColor", (Color)value);
                        break;

                    default:
                        setter.Invoke(component, new object[] { value });
                        break;
                }
            }
        }



        protected CoroutineHolder      animationCoroutine;
        protected List<DefaultValue>   defaultValues;
        protected Lerp.DistanceTracker tracker;



        protected virtual void Awake()
        {
            defaultValues = new List<DefaultValue>();
            tracker       = cull ? new Lerp.DistanceTracker(transform, GameObject.Find("Player").transform, 30f) : null;
        }

        protected virtual void OnEnable()
        {
            if (start)
                StartAnimation();
        }

        protected virtual void OnDisable()
        {
            defaultValues.ForEach(element => element.Revert());
        }

        private IEnumerator TimerCoroutine()
        {
            time = 0f;

            while (true)
            {
                tracker?.CheckDistance();
                time += Time.deltaTime;

                if (animationCoroutine.Count == 1)
                    break;

                yield return null;
            }
        }
    }
}