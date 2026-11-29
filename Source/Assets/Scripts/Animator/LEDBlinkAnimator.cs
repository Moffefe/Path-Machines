using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class LEDBlinkAnimator : BaseAnimator
    {
        public List<GameObject> eyesON;
        public List<GameObject> eyesOFF;
        public float            duration;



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
                if (tracker == null || tracker.IsNear)
                {
                    foreach (var eye in eyesON)
                        eye.SetActive(true);
                    foreach (var eye in eyesOFF)
                        eye.SetActive(false);
                }
                yield return new WaitForSeconds(duration * 0.5f);

                if (tracker == null || tracker.IsNear)
                {
                    foreach (var eye in eyesON)
                        eye.SetActive(false);
                    foreach (var eye in eyesOFF)
                        eye.SetActive(true);
                }
                yield return new WaitForSeconds(duration * 0.5f);
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (eyesON.Count < 1                            ||
                    eyesON.Distinct().Count() != eyesON.Count   ||
                    eyesON.Any(element => element == null)      ||
                    eyesOFF.Count < 1                           ||
                    eyesOFF.Distinct().Count() != eyesOFF.Count ||
                    eyesOFF.Any(element => element == null)     ||
                    duration <= 0f)
                {
                    throw new System.Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect LEDBlinkAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}