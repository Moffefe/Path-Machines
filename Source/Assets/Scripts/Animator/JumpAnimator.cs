using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class JumpAnimator : BaseAnimator
    {
        public float          height;
        public float          duration;
        public AnimationCurve jumpCurve;
        public AnimationCurve scaleCurve;



        public override void StartAnimation()
        {
            if (!gameObject.activeInHierarchy)
                return;

            ToolBox.StartCoroutineHolder(gameObject, ref animationCoroutine, AnimationCoroutine());
            base.StartAnimation();
        }

        public void StartAnimation(float time)
        {
            if (!gameObject.activeInHierarchy)
                return;

            ToolBox.StartCoroutineHolder(gameObject, ref animationCoroutine, AnimationCoroutine(time));
            base.StartAnimation();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        private Vector3 localPosition;
        private Vector3 localScale;



        protected override void Awake()
        {
            localPosition = transform.localPosition;
            localScale    = transform.localScale;

            base.Awake();
        }

        private IEnumerator AnimationCoroutine(float time = 0f)
        {
            animationCoroutine.StartCoroutine(Lerp.Transform_localPosition(transform,
                                                                           localPosition,
                                                                           localPosition + transform.up * height,
                                                                           duration,
                                                                           jumpCurve,
                                                                           time,
                                                                           tracker));
            yield return Lerp.Transform_localScale(transform,
                                                   localScale,
                                                   new Vector3(localScale.x * 1.3f, localScale.y * 0.6f, localScale.z * 1.3f),
                                                   duration,
                                                   scaleCurve,
                                                   time,
                                                   tracker);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (height <= 0f         ||
                    duration <= 0f       ||
                    jumpCurve.length < 2 ||
                    scaleCurve.length < 2)
                {
                    throw new System.Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect JumpAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}