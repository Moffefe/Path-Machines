using Lean.Pool;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class DecorationSpawn : MonoBehaviour
    {
        [Serializable]
        public struct DecorationWeight
        {
            public string decoration;
            public float  weight;

            public DecorationWeight(string decoration, float weight)
            {
                this.decoration = decoration;
                this.weight     = weight;
            }
        }



        public List<DecorationWeight> decorations;
        public bool                   checkSpace;



        public void SetDecoration()
        {
            if (checkSpace)
            {
                int count = Physics.OverlapSphereNonAlloc(transform.position, 0.1f, hitColliders, LayerMask.GetMask("Default"));
                if (count != 0)
                    return;
            }

            string decorationName = decorations[ToolBox.GetRandomWeightedIndex(weights, DynamicRoad.Instance.Rand)].decoration;
            if (decorationName != "")
            {
                SpawnLink spawn = PoolController.Instances["LevelPool"].Spawn(decorationName, transform.position, transform.rotation);
                spawns.Add(spawn);
            }
        }

        public void UnsetDecoration()
        {
            spawns.ForEach(element => element.Despawn());
            spawns.Clear();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        private List<SpawnLink> spawns;
        private float[]         weights;
        private Collider[]      hitColliders;



        void Awake()
        {
            spawns       = new();
            weights      = decorations.Select(element => element.weight).ToArray();
            hitColliders = new Collider[2];
        }
    }
}