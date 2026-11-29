using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class ColorObstacle : MonoBehaviour
    {
        [SerializeField] private Color[]      colors;
        [SerializeField] private float[]      weights;
        [SerializeField] private MeshRenderer meshRenderer;



        void OnEnable()
        {
            meshRenderer.material.color = colors[ToolBox.GetRandomWeightedIndex(weights)];
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (colors.Length == 0              ||
                    colors.Length != weights.Length ||
                    meshRenderer  == null)
                    throw new Exception();

                if (colors.Any(element => element.a != 1f) ||
                    weights.Any(element => element <= 0f))
                    throw new Exception();
            }
            catch
            {
                Debug.LogError($"Incorrect ColorObstacle: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}