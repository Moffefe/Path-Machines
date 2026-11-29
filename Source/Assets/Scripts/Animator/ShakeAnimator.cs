using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class ShakeAnimator : BaseAnimator
    {
        public float          amplitude;
        public float          duration;
        public AnimationCurve shakeCurve;
        public Vector3        direction;
        public bool           loop;
        public bool           randomize;



        public override void StartAnimation()
        {
            if (!gameObject.activeInHierarchy)
                return;

            ToolBox.StartCoroutineHolder(gameObject, ref animationCoroutine, AnimationCoroutine());
            base.StartAnimation();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        protected override void Awake()
        {
            base.Awake();

            if (!saveDefaults)
                return;

            defaultValues.Add(new DefaultValue("localPosition", transform, transform.localPosition));
        }

        private IEnumerator AnimationCoroutine()
        {
            yield return Lerp.Transform_localPosition(transform,
                                                      transform.localPosition,
                                                      transform.localPosition + direction * amplitude,
                                                      duration,
                                                      shakeCurve,
                                                      randomize ? Random.value : 0f,
                                                      tracker);

            if (loop)
            {
                while (true)
                {
                    yield return Lerp.Transform_localPosition(transform,
                                                              transform.localPosition,
                                                              transform.localPosition + direction * amplitude,
                                                              duration,
                                                              shakeCurve,
                                                              0f,
                                                              tracker);
                }
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (amplitude           <= 0f ||
                    duration            <= 0f ||
                    shakeCurve.length   <  2  ||
                    direction.magnitude <  1f)
                {
                    throw new System.Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect ShakeAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}