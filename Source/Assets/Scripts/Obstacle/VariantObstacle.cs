using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class VariantObstacle : MonoBehaviour
    {
        [SerializeField] private Transform[] variants;
        [SerializeField] private float[]     weights;



        void OnEnable()
        {
            foreach (Transform variant in variants)
                variant.gameObject.SetActive(false);
            variants[ToolBox.GetRandomWeightedIndex(weights)].gameObject.SetActive(true);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (variants.Length == 0              ||
                    variants.Length != weights.Length ||
                    variants.Distinct().Count() != variants.Length)
                    throw new Exception();

                if (variants.Any(element => element == null) ||
                    weights.Any(element => element <= 0f))
                    throw new Exception();
            }
            catch
            {
                Debug.LogError($"Incorrect VariantObstacle: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}