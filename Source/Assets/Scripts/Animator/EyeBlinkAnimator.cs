using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class EyeBlinkAnimator : BaseAnimator
    {
        public List<Transform> eyes;
        public float           duration;
        public AnimationCurve  blinkCurve;
        public Vector3         axis;



        public override void StartAnimation()
        {
            if (!gameObject.activeInHierarchy)
                return;

            ToolBox.StartCoroutineHolder(gameObject, ref animationCoroutine, AnimationCoroutine());
            base.StartAnimation();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        private IEnumerator AnimationCoroutine()
        {
            while (true)
            {
                foreach (var eye in eyes)
                {
                    animationCoroutine.StartCoroutine(Lerp.Transform_localScale(eye,
                                                                                new Vector3(axis.x == 1 ? 0 : 1, axis.y == 1 ? 0 : 1, axis.z == 1 ? 0 : 1),
                                                                                Vector3.one,
                                                                                duration,
                                                                                blinkCurve));
                }

                yield return new WaitWhile(() => animationCoroutine.Count > 2);
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (eyes.Count < 1                        ||
                    eyes.Distinct().Count() != eyes.Count ||
                    eyes.Any(element => element == null)  ||
                    duration <= 0f                        ||
                    blinkCurve.length < 2                 ||
                    axis.magnitude < 1f)
                {
                    throw new System.Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect EyeBlinkAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}