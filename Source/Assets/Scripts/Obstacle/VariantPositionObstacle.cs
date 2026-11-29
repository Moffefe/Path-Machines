using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class VariantPositionObstacle : MonoBehaviour
    {
        [SerializeField] Transform   obstacle;
        [SerializeField] string[]    variants;
        [SerializeField] float[]     weights;
        [SerializeField] Transform[] spawnParents;

        List<SpawnLink> spawns;



        void Awake()
        {
            spawns = new();
        }

        void OnEnable()
        {
            var obstacleParent = spawnParents[UnityEngine.Random.Range(0, spawnParents.Length)];
            obstacle.SetPositionAndRotation(obstacleParent.position, obstacleParent.rotation);

            foreach (var spawnParent in spawnParents)
            {
                if (spawnParent == obstacleParent)
                    continue;

                string variant = variants[ToolBox.GetRandomWeightedIndex(weights)];
                if (variant != "")
                {
                    SpawnLink spawn = PoolController.Instances["LevelPool"].Spawn(variant, Vector3.zero, Quaternion.identity, spawnParent, false);
                    spawns.Add(spawn);
                }
            }
        }

        void OnDisable()
        {
            spawns.ForEach(element => element.Despawn());
            spawns.Clear();
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate, string path, List<string> paths)
        {
            try
            {
                if (obstacle == null                                       ||
                    variants.Length == 0                                   ||
                    variants.Length != weights.Length                      ||
                    variants.Distinct().Count() != variants.Length         ||
                    weights.Any(element => element <= 0f)                  ||
                    spawnParents.Length == 0                               ||
                    spawnParents.Distinct().Count() != spawnParents.Length ||
                    spawnParents.Any(element => element == null)           ||
                    spawnParents.Any(element => element.parent != transform))
                {
                    throw new Exception();
                }

                foreach (var spawnParent in spawnParents)
                {
                    Vector3 scaleOld = spawnParent.localScale;

                    spawnParent.localScale = Vector3.one;
                    Vector3 scaleNew = new Vector3(1f / spawnParent.lossyScale.x,
                                                   1f / spawnParent.lossyScale.y,
                                                   1f / spawnParent.lossyScale.z);

                    spawnParent.localScale = ToolBox.CloseEnough(scaleOld, scaleNew) ? scaleOld : scaleNew;
                }

                foreach (var variant in variants)
                {
                    if (variant == "")
                        continue;

                    var splits    = path.Split('/');
                    var assetPath = paths.Find(element => element.StartsWith($"Assets/Prefabs/Visual/Sets/{splits[4]}/{splits[5]}/Obstacles") && element.EndsWith($"{variant}.prefab"));
                    var asset     = AssetDatabase.LoadAssetAtPath<Transform>(assetPath);
                    if (asset == null)
                        throw new Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect VariantPositionObstacle: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}