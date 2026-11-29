using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class RevertAnimator : BaseAnimator
    {
        public float duration;



        public override void StartAnimation()
        {
            if (!gameObject.activeInHierarchy)
                return;

            ToolBox.StartCoroutineHolder(gameObject, ref animationCoroutine, AnimationCoroutine());
            base.StartAnimation();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        private Vector3    localPosition;
        private Quaternion localRotation;
        private Vector3    localScale;

        protected override void Awake()
        {
            base.Awake();

            localPosition = transform.localPosition;
            localRotation = transform.localRotation;
            localScale    = transform.localScale;
        }

        private IEnumerator AnimationCoroutine()
        {
            animationCoroutine.StartCoroutine(Lerp.Transform_localPosition(transform,
                                                                           transform.localPosition,
                                                                           localPosition,
                                                                           duration));
            animationCoroutine.StartCoroutine(Lerp.Transform_localRotation(transform,
                                                                           transform.localRotation,
                                                                           localRotation,
                                                                           duration));
            animationCoroutine.StartCoroutine(Lerp.Transform_localScale(transform,
                                                                        transform.localScale,
                                                                        localScale,
                                                                        duration));
            yield break;
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (duration <= 0f)
                    throw new System.Exception();
            }
            catch
            {
                Debug.LogError($"Incorrect RevertAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}