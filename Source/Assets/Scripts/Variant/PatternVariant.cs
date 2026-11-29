using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class PatternVariant : BaseVariant
    {
        [Header("Randomization")]
        public List<Transform>                controlPoints;
        public List<ShapeVariant.ShapeWeight> shapeWeights;
        public uint                           count;
        public bool                           same;
        [Header("Current")]
        public List<int>                      shapeIndexes;



        public override void Randomize()
        {
            shapeIndexes.Clear();

            if (shapeWeights.Count > 0)
            {
                for (int i = 0; i < count; ++i)
                    shapeIndexes.Add(ToolBox.GetRandomWeightedIndex(shapeWeights.Select(element => element.weight).ToArray()));
                if (same)
                {
                    for (int i = 1; i < count; ++i)
                        shapeIndexes[i] = shapeIndexes[0];
                }
            }

            Refresh();
        }

        public override void Default()
        {
            base.Default();

            IEnumerator DefaultCoroutine()
            {
                DestroyChildren(transform);
                yield break;
            }
            StartCoroutine(DefaultCoroutine());
        }

        public override void Refresh()
        {
            IEnumerator RefreshCoroutine()
            {
                DestroyChildren(transform, shapeWeights.Count > 0 ? null : new List<Transform>() { transform.GetChild(0) });

                for (int i = 0; i < count; ++i)
                {
                    Transform shape = null;
                    if (shapeWeights.Count > 0)
                    {
                        shape = Instantiate(shapeWeights[shapeIndexes[i]].shape, transform);
                    }
                    else
                    {
                        Transform firstChild = transform.GetChild(0);
                        if (i == 0)
                            shape = firstChild;
                        else
                            shape = Instantiate(firstChild, transform);
                    }

                    shape.name = shape.name.Replace("(Clone)", "");
                    shape.localPosition = transform.InverseTransformPoint(Vector3.Lerp(controlPoints[0].position, controlPoints[1].position, (float)i / (count - 1)));
                    shape.rotation = controlPoints[0].rotation;
                }

                yield break;
            }
            StartCoroutine(RefreshCoroutine());
        }

        public override void Validate()
        {
            if (controlPoints.Count != 2)
                Debug.LogError($"Incorrect settings in: {GetPath()}");

            if (shapeWeights.Count == 0 && transform.childCount == 0)
                Debug.LogError($"Incorrect settings in: {GetPath()}");
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

#if UNITY_EDITOR
        [Header("Helpers")]
        [SerializeField] private string path;
        [SerializeField] private bool addAllShapesInPath;



        void OnValidate()
        {
            if (addAllShapesInPath)
            {
                addAllShapesInPath = false;

                if (path != "")
                {
                    shapeWeights = Resources.LoadAll<Transform>(path).Select(element => new ShapeVariant.ShapeWeight(element, 1.0f)).ToList();
                    path = "";
                    ToolBox.DirtyPrefab();
                }
            }
        }
#endif
    }
}