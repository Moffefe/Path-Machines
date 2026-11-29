using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class FanAnimator : BaseAnimator
    {
        public List<Transform> fans;
        public float           speed;
        public Vector3         axis;
        public bool            randomize;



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
            void AnimateFan(Transform fan)
            {
                fan.Rotate(axis, speed * Time.deltaTime);
            }



            if (randomize)
                fans.ForEach(fan => fan.Rotate(axis, Random.value * 360f));

            while (true)
            {
                if (tracker == null || tracker.IsNear)
                    fans.ForEach(element => AnimateFan(element));
                yield return null;
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (fans.Count < 1                        ||
                    fans.Distinct().Count() != fans.Count ||
                    fans.Any(element => element == null)  ||
                    speed <= 0f                           ||
                    axis.magnitude < 1f)
                {
                    throw new System.Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect FanAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}