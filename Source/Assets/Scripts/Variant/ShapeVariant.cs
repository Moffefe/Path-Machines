using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class ShapeVariant : BaseVariant
    {
        [Serializable]
        public struct ShapeWeight
        {
            public Transform shape;
            public float     weight;

            public ShapeWeight(Transform shape, float weight)
            {
                this.shape  = shape;
                this.weight = weight;
            }
        }



        [Header("Randomization")]
        public List<ShapeWeight> shapeWeights;
        [Header("Current")]
        public int               shapeIndex;



        public override void Randomize()
        {
            shapeIndex = ToolBox.GetRandomWeightedIndex(shapeWeights.Select(element => element.weight).ToArray());
            Refresh();
        }

        public override void Default()
        {
            base.Default();

            shapeIndex = 0;
            Refresh();
        }

        public override void Refresh()
        {
            ToolBox.ActivateChildren(transform);
            shapeWeights[shapeIndex].shape.gameObject.SetActive(true);
        }

        public override void Validate()
        {
            if (shapeWeights.Count == 0)
                Debug.LogError($"Incorrect settings in: {GetPath()}");

            foreach (ShapeWeight shapeWeight in shapeWeights)
            {
                if (shapeWeight.shape.parent != transform)
                    Debug.LogError($"Incorrect settings in: {GetPath()}");
            }

            if(shapeWeights.Count != transform.childCount)
                Debug.LogWarning($"Warning in: {GetPath()}");
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

#if UNITY_EDITOR
        [Header("Helpers")]
        [SerializeField] private bool   addAllShapes;



        void OnValidate()
        {
            if (addAllShapes)
            {
                addAllShapes = false;

                shapeWeights.Clear();
                foreach (Transform child in transform)
                    shapeWeights.Add(new ShapeWeight(child, 1.0f));
                ToolBox.DirtyPrefab();
            }
        }
#endif
    }
}