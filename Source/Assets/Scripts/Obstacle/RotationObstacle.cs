using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class RotationObstacle : MonoBehaviour
    {
        public List<Transform> fans;
        public Vector3         axis;



        void OnEnable()
        {
            fans.ForEach(fan => fan.Rotate(axis, Random.value * 360f));
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (fans.Count < 1                        ||
                    fans.Distinct().Count() != fans.Count ||
                    fans.Any(element => element == null)  ||
                    axis.magnitude < 1f)
                {
                    throw new System.Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect RotationObstacle: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}