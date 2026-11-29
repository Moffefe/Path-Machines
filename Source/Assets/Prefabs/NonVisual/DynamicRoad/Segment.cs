using Lean.Pool;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class Segment : MonoBehaviour
    {
        [Serializable]
        public class SubsegmentPlan
        {
            public string name;
            public char[] matrix;
            public bool   anchor;

            public SubsegmentPlan(string name, char[] matrix, bool anchor)
            {
                this.name   = name;
                this.matrix = matrix;
                this.anchor = anchor;
            }
        }



        public List<SubsegmentPlan> plans;

        public Road Road
        {
            get;
            private set;
        }



        public void SetSegment(int startIndex, Action onResult)
        {
            IEnumerator SetSegmentCoroutine()
            {
                for (int i = 0; i < plans.Count; ++i)
                {
                    if (plans[i].name == "")
                        continue;

                    SpawnLink spawn = PoolController.Instances["LevelPool"].Spawn(plans[i].name, points.GetChild(i).position, points.GetChild(i).rotation);
                    bool pass = false;
                    spawn.S.GetComponent<Subsegment>().SetSubsegment(this, startIndex, i, () => pass = true);
                    yield return new WaitUntil(() => pass);

                    spawns.Add(spawn);
                    yield return ToolBox.WaitForFrames(2);
                }

                onResult?.Invoke();
            }
            StartCoroutine(SetSegmentCoroutine());
        }

        public void UnsetSegment(Action onResult)
        {
            IEnumerator UnsetSegmentCoroutine()
            {
                foreach (SpawnLink spawn in spawns)
                {
                    bool pass = false;
                    spawn.S.GetComponent<Subsegment>().UnsetSubsegment(() => pass = true);
                    yield return new WaitUntil(() => pass);

                    spawn.Despawn();
                    yield return ToolBox.WaitForFrames(2);
                }

                spawns.Clear();
                onResult?.Invoke();
            }
            StartCoroutine(UnsetSegmentCoroutine());
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        private List<SpawnLink> spawns;
        private Transform       points;



        void Awake()
        {
            Road   = GetComponent<Road>();
            spawns = new();
            points = transform.Find("Points");
        }
    }
}