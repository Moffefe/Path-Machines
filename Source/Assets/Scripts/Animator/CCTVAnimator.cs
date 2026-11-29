using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class CCTVAnimator : BaseAnimator
    {
        public Transform axle;



        public override void StartAnimation()
        {
            if (!gameObject.activeInHierarchy)
                return;

            ToolBox.StartCoroutineHolder(gameObject, ref animationCoroutine, AnimationCoroutine());
            base.StartAnimation();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        private Transform player;



        protected override void Awake()
        {
            player = GameObject.Find("Player").transform;
            base.Awake();
        }

        private IEnumerator AnimationCoroutine()
        {
            while (true)
            {
                if (tracker == null || tracker.IsNear)
                    axle.LookAt(player.position + Vector3.up * 3f);

                yield return null;
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (axle == null)
                    throw new System.Exception();
            }
            catch
            {
                Debug.LogError($"Incorrect CCTVAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}