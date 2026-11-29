using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class PointTravelAnimator : BaseAnimator
    {
        public float               duration;
        public List<Transform>     points;
        public EasingFunction.Ease ease;
        public bool                randomize;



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
            int index = randomize ? Random.Range(0, points.Count) : 0;

            while (true)
            {
                int nextIndex = index == points.Count - 1 ? 0 : index + 1;

                Vector3 a = transform.parent.InverseTransformPoint(points[index].position);
                Vector3 b = transform.parent.InverseTransformPoint(points[nextIndex].position);
                yield return Lerp.Transform_localPosition(transform, a, b, duration, ease, 0f, tracker);

                index = nextIndex;
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (duration <= 0f                            ||
                    points.Count < 2                          ||
                    points.Distinct().Count() != points.Count ||
                    points.Any(element => element == null))
                {
                    throw new System.Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect PointTravelAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}