using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class VariantRoot : PrefabBehaviour
    {
#if UNITY_EDITOR
        public IEnumerator FoldCoroutine()
        {
            if (!ToolBox.GetPrefabPath().Contains("Resources"))
            {
                Debug.LogWarning("You can only fold prefabs from Resources folder!");
                yield break;
            }

            List<Transform> toUnpack = new List<Transform>();
            GetComponentsInChildren<Transform>(true).ToList().ForEach(element =>
            {
                if (element == transform)
                    return;

                if (PrefabUtility.IsAnyPrefabInstanceRoot(element.gameObject) &&
                    !toUnpack.Any(element_2 => element.IsChildOf(element_2)))
                {
                    toUnpack.Add(element);
                }
            });
            toUnpack.ForEach(element => PrefabUtility.UnpackPrefabInstance(element.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction));

            List<Transform> toPreserve = new List<Transform>();
            toPreserve.Add(transform);
            toPreserve.AddRange(GetComponentsInChildren<MeshRenderer>().Select(element => element.transform).ToList());
            toPreserve.ForEach(element =>
            {
                if (element == transform || element.name == "Shadow")
                    return;
                element.SetParent(transform);
            });
            GetComponentsInChildren<Transform>(true).ToList().ForEach(element =>
            {
                if (toPreserve.Contains(element) || element == null)
                    return;
                Destroy(element.gameObject);
            });

            List<BaseVariant> variants = GetComponentsInChildren<BaseVariant>(true).ToList();
            variants.ForEach(element => Destroy(element));
            List<VariantRoot> variantRoots = GetComponentsInChildren<VariantRoot>(true).ToList();
            variantRoots.ForEach(element => Destroy(element));
        }
#endif

        public IEnumerator RandomizeCoroutine()
        {
            yield return UpdateVariantsCoroutine(variant =>
            {
                if (!variant.blockRandomize)
                    variant.Randomize();
            });
            yield return UpdateVariantRootsCoroutine(variantRoot => variantRoot.RandomizeCoroutine());
        }

        public IEnumerator DefaultCoroutine()
        {
            yield return UpdateVariantsCoroutine(variant => variant.Default());
            yield return UpdateVariantRootsCoroutine(variantRoot => variantRoot.DefaultCoroutine());
        }

        public IEnumerator RefreshCoroutine()
        {
            yield return UpdateVariantsCoroutine(variant => variant.Refresh());
            yield return UpdateVariantRootsCoroutine(variantRoot => variantRoot.RefreshCoroutine());
        }

        public void Validate()
        {
            UpdateVariants(variant => variant.Validate());
            foreach (VariantRoot variantRoot in GetMyVariantRoots())
                variantRoot.Validate();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

#if UNITY_EDITOR
        [Header("Randomization")]
        [SerializeField] private bool randomize;
        [SerializeField] private bool defaultVariants;
        [SerializeField] private bool refresh;
        [Header("Optimization")]
        [SerializeField] private bool fold;



        void OnValidate()
        {
            if (fold)
            {
                fold = false;
                StartCoroutine(FoldCoroutine());
                ToolBox.DirtyPrefab();
            }

            if (randomize)
            {
                randomize = false;
                StartCoroutine(RandomizeCoroutine());
                ToolBox.DirtyPrefab();
            }

            if (defaultVariants)
            {
                defaultVariants = false;
                StartCoroutine(DefaultCoroutine());
                ToolBox.DirtyPrefab();
            }

            if (refresh)
            {
                refresh = false;
                StartCoroutine(RefreshCoroutine());
                ToolBox.DirtyPrefab();
            }
        }
#endif

        private List<BaseVariant> GetMyVariants()
        {
            return GetComponentsInChildren<BaseVariant>(true)
                   .Where(element => element.GetComponentInParent<VariantRoot>() == this)
                   .ToList();
        }

        private List<VariantRoot> GetMyVariantRoots()
        {
            return GetComponentsInChildren<VariantRoot>(true)
                   .Where(element => element != this)
                   .Where(element => element.transform.parent.GetComponentInParent<VariantRoot>() == this)
                   .ToList();
        }

        private void UpdateVariants(Action<BaseVariant> action)
        {
            List<BaseVariant> updatedVariants = new List<BaseVariant>();
            BaseVariant toUpdate = GetMyVariants().FirstOrDefault(element => !updatedVariants.Contains(element));

            while (toUpdate != null)
            {
                action(toUpdate);
                updatedVariants.Add(toUpdate);
                toUpdate = GetMyVariants().FirstOrDefault(element => !updatedVariants.Contains(element));
            }
        }

        private IEnumerator UpdateVariantsCoroutine(Action<BaseVariant> action, int waitFrames = 10)
        {
            List<BaseVariant> updatedVariants = new List<BaseVariant>();
            BaseVariant toUpdate = GetMyVariants().FirstOrDefault(element => !updatedVariants.Contains(element));

            while (toUpdate != null)
            {
                action(toUpdate);
                yield return ToolBox.WaitForFrames(waitFrames);

                updatedVariants.Add(toUpdate);
                toUpdate = GetMyVariants().FirstOrDefault(element => !updatedVariants.Contains(element));
            }
        }

        private IEnumerator UpdateVariantRootsCoroutine(Func<VariantRoot, IEnumerator> function)
        {
            List<VariantRoot> variantRoots = GetMyVariantRoots();
            int doneCount = 0;

            foreach (VariantRoot variantRoot in variantRoots)
                StartCoroutine(function(variantRoot), () => ++doneCount);

            yield return new WaitUntil(() => doneCount == variantRoots.Count);
        }
    }
}