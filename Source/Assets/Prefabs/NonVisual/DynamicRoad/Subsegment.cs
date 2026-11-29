using Lean.Pool;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class Subsegment : MonoBehaviour
    {
        public void SetSubsegment(Segment segment, int startIndex, int index, Action onResult)
        {
            IEnumerator SetSubsegmentCoroutine()
            {
                Road road       = segment.Road;
                int pathCount   = road.roadPoints[index].pathCount;
                float pathSpace = road.roadPoints[index].pathSpace;
                Vector3 start   = -transform.right * ((pathCount - 1) * pathSpace / 2.0f) + transform.position;
                Vector3 step    = transform.right * pathSpace;

                LevelPlanner.Instance.GetDynamics(segment, startIndex, index, out List<string> dynamics, out List<int> paths);
                for (int i = 0; i < dynamics.Count; ++i)
                {
                    SpawnLink spawn = PoolController.Instances["LevelPool"].Spawn(dynamics[i], start + (step * paths[i]), transform.rotation);
                    spawns.Add(spawn);
                }
                yield return ToolBox.WaitForFrames(1);

                foreach (DecorationSpawn decorationSpawn in decorationSpawns)
                    decorationSpawn.SetDecoration();
                yield return ToolBox.WaitForFrames(1);

                onResult?.Invoke();
            }
            StartCoroutine(SetSubsegmentCoroutine());
        }

        public void UnsetSubsegment(Action onResult)
        {
            IEnumerator UnsetSubsegmentCoroutine()
            {
                foreach (DecorationSpawn decorationSpawn in decorationSpawns)
                    decorationSpawn.UnsetDecoration();
                yield return ToolBox.WaitForFrames(1);

                spawns.ForEach(element => element.Despawn());
                spawns.Clear();
                yield return ToolBox.WaitForFrames(1);

                onResult?.Invoke();
            }
            StartCoroutine(UnsetSubsegmentCoroutine());
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        private List<SpawnLink> spawns;
        private DecorationSpawn[] decorationSpawns;



        void Awake()
        {
            spawns = new();
            decorationSpawns = GetComponentsInChildren<DecorationSpawn>();
        }
    }
}