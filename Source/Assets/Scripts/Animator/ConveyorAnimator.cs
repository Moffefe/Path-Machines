using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class ConveyorAnimator : BaseAnimator
    {
        public MeshRenderer renderer;
        public float        speed;
        public Vector2      axis;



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
            Material material = renderer.material;

            while (true)
            {
                if (tracker == null || tracker.IsNear)
                {
                    Vector2 mainTextureOffset = (speed * axis * Time.deltaTime) + material.mainTextureOffset;
                    mainTextureOffset.x %= 1f;
                    mainTextureOffset.y %= 1f;
                    material.mainTextureOffset = mainTextureOffset;
                }

                yield return null;
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (renderer       == null ||
                    speed          <= 0f   ||
                    axis.magnitude <  1f)
                {
                    throw new System.Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect ConveyorAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}