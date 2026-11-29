using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class StrobeLightAnimator : BaseAnimator
    {
        public List<GameObject> strobe_0_ON;
        public List<GameObject> strobe_0_OFF;
        public Light            strobe_0_Light;

        public List<GameObject> strobe_1_ON;
        public List<GameObject> strobe_1_OFF;
        public Light            strobe_1_Light;

        public float duration;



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
            void ON(List<GameObject> strobes)
            {
                foreach (var strobe in strobes)
                    strobe.SetActive(true);
            }
            void OFF(List<GameObject> strobes)
            {
                foreach (var strobe in strobes)
                    strobe.SetActive(false);
            }



            while (true)
            {
                if (tracker == null || tracker.IsNear)
                {
                    ON(strobe_0_ON);
                    OFF(strobe_0_OFF);
                    if (strobe_0_Light != null)
                        strobe_0_Light.gameObject.SetActive(true);

                    OFF(strobe_1_ON);
                    ON(strobe_1_OFF);
                    if (strobe_1_Light != null)
                        strobe_1_Light.gameObject.SetActive(false);
                }
                yield return new WaitForSeconds(duration * 0.5f);

                if (tracker == null || tracker.IsNear)
                {
                    OFF(strobe_0_ON);
                    ON(strobe_0_OFF);
                    if (strobe_0_Light != null)
                        strobe_0_Light.gameObject.SetActive(false);

                    ON(strobe_1_ON);
                    OFF(strobe_1_OFF);
                    if (strobe_1_Light != null)
                        strobe_1_Light.gameObject.SetActive(true);
                }
                yield return new WaitForSeconds(duration * 0.5f);
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (strobe_0_ON.Count < 1                                 ||
                    strobe_0_ON.Distinct().Count() != strobe_0_ON.Count   ||
                    strobe_0_ON.Any(element => element == null)           ||
                    strobe_0_OFF.Count < 1                                ||
                    strobe_0_OFF.Distinct().Count() != strobe_0_OFF.Count ||
                    strobe_0_OFF.Any(element => element == null)          ||
                    strobe_1_ON.Count < 1                                 ||
                    strobe_1_ON.Distinct().Count() != strobe_1_ON.Count   ||
                    strobe_1_ON.Any(element => element == null)           ||
                    strobe_1_OFF.Count < 1                                ||
                    strobe_1_OFF.Distinct().Count() != strobe_1_OFF.Count ||
                    strobe_1_OFF.Any(element => element == null)          ||
                    duration <= 0f)
                {
                    throw new System.Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect StrobeLightAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}