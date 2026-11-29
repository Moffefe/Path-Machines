using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class DynamicRoad : Singleton<DynamicRoad>
    {
        public static event Action<DynamicRoad, Segment> OnSegmentSpawn;
        public static event Action<DynamicRoad, Segment> OnSegmentUnspawn;

        public string Level
        {
            get;
            private set;
        }
        public System.Random Rand
        {
            get;
            private set;
        }
        public Road Road
        {
            get;
            private set;
        }
        public List<Path> Paths
        {
            get;
            private set;
        }
        public PathFollower PathFollower
        {
            get;
            private set;
        }



        public void Begin(string level, int? seed, Action onResult)
        {
            IEnumerator BeginCoroutine()
            {
                bool pass = false;
                End(() => pass = true);
                yield return new WaitUntil(() => pass);

                Level = level;
                Rand = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
                spawnedPlanner = PoolController.Instances["LevelPool"].Spawn(Level + "Planner");
                yield return SpawnSegment(LevelPlanner.Instance.GetNextSegment());

                onResult?.Invoke();
            }
            StartCoroutine(BeginCoroutine());
        }

        public void End(Action onResult)
        {
            IEnumerator EndCoroutine()
            {
                followCoroutineStop = true;
                yield return new WaitUntil(() => followCoroutine == null || !followCoroutine.Running);

                PathFollower = null;

                while (mergedSegments.Count > 0)
                    yield return UnspawnSegment(mergedSegments[0]);

                foreach (Path path in Paths)
                    Destroy(path.gameObject);
                Paths.Clear();

                spawnedPlanner?.Despawn();
                spawnedPlanner = null;

                Road.roadPoints.Clear();
                Rand = null;
                Level = "";
                onResult?.Invoke();
            }
            StartCoroutine(EndCoroutine());
        }

        public void Follow(PathFollower pathFollower)
        {
            PathFollower = pathFollower;
            ToolBox.StartCoroutineHolder(gameObject, ref followCoroutine, FollowCoroutine());
        }

        public void GetSegment(int index, out Segment segment, out int startIndex)
        {
            segment    = null;
            startIndex = -1;
            int currentIndex = mergedSegments.FindIndex(element => element.startIndex <= index && element.endIndex > index);
            if (currentIndex != -1)
            {
                segment    = mergedSegments[currentIndex].segment;
                startIndex = mergedSegments[currentIndex].startIndex;
            }
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        private struct MergedSegment
        {
            public SpawnLink spawn;
            public Segment   segment;
            public int       startIndex;
            public int       endIndex;

            public MergedSegment(SpawnLink spawn, Segment segment, int startIndex, int endIndex)
            {
                this.spawn      = spawn;
                this.segment    = segment;
                this.startIndex = startIndex;
                this.endIndex   = endIndex;
            }
        }



        [SerializeField] private Path pathPrefab;
        [SerializeField] [Min(10f)] [Tooltip("Minimum generated road distance ahead of the player for the landscape perspective camera.")] private float generationDistance = 50f;
        [SerializeField] [Min(0f)] [Tooltip("Road distance retained behind the player before returning segments to the pool.")] private float retentionDistance = 60f;
        private List<MergedSegment>   mergedSegments;
        private SpawnLink spawnedPlanner;

        private CoroutineHolder followCoroutine;
        private bool            followCoroutineStop;



        protected override void Awake()
        {
            base.Awake();
            Road           = GetComponent<Road>();
            Paths          = new List<Path>();
            mergedSegments = new List<MergedSegment>();
        }

        private void MergeSegment(SpawnLink spawn, Segment segment)
        {
            bool startSegment = Road.roadPoints.Count == 0;
            int startIndex    = startSegment ? 0 : Road.roadPoints.Count - 1;
            float distance    = startSegment ? 0.0f : Road.roadPoints.Last().distance;

            if (startSegment)
            {
                segment.transform.position = Vector3.zero;
                segment.transform.rotation = Quaternion.identity;
            }
            else
            {
                Transform points = mergedSegments.Last().segment.transform.Find("Points");
                Transform lastPoint = points.GetChild(points.childCount - 1);
                segment.transform.position = lastPoint.position;
                segment.transform.rotation = lastPoint.rotation;
            }

            var segmentRoadPoints = segment.GetComponent<Road>().roadPoints;
            int segmentRoadPointsCount = segmentRoadPoints.Count;
            for (int i = startSegment ? 0 : 1; i < segmentRoadPointsCount; ++i)
            {
                var roadPoint = new Road.RoadPoint(segment.transform.TransformPoint(segmentRoadPoints[i].position),
                                                   segmentRoadPoints[i].pathCount,
                                                   segmentRoadPoints[i].pathSpace,
                                                   segmentRoadPoints[i].cornerMinRadius,
                                                   segment.transform.TransformDirection(segmentRoadPoints[i].cornerCenter),
                                                   segment.transform.TransformPoint(segmentRoadPoints[i].cornerCenterAbsolute),
                                                   segmentRoadPoints[i].rightCorner,
                                                   segmentRoadPoints[i].cornerAngle);

                roadPoint.distance = segmentRoadPoints[i].distance + distance;
                Road.roadPoints.Add(roadPoint);
            }

            foreach (Path segmentPath in segment.GetComponentsInChildren<Path>())
            {
                Path path = Paths.Find(element => element.name == segmentPath.name);
                if (path == null)
                {
                    path = Instantiate(pathPrefab, transform.Find("Paths"));
                    path.name = segmentPath.name;
                    Paths.Add(path);
                }

                for (int i = startSegment ? 0 : 1; i < segmentPath.Points.Count; ++i)
                    path.Points.Add(segment.transform.TransformPoint(segmentPath.Points[i]));

                Transform pathColliders = path.transform.Find("Colliders");
                List<Transform> colliders = new List<Transform>();
                foreach (Transform collider in segmentPath.transform.Find("Colliders"))
                    colliders.Add(collider);
                for (int i = 0; i < colliders.Count; ++i)
                {
                    colliders[i].GetComponent<PathCollider>().index = i + startIndex;
                    colliders[i].SetParent(pathColliders);
                }
            }

            mergedSegments.Add(new MergedSegment(spawn, segment, startIndex, Road.roadPoints.Count - 1));
        }

        private void UnmergeSegment(MergedSegment mergedSegment)
        {
            foreach (Path segmentPath in mergedSegment.segment.GetComponentsInChildren<Path>())
            {
                Path path = Paths.Find(element => element.name == segmentPath.name);

                Transform segmentPathColliders = segmentPath.transform.Find("Colliders");
                List<Transform> colliders = new List<Transform>();
                foreach (Transform collider in path.transform.Find("Colliders"))
                {
                    int index = collider.GetComponent<PathCollider>().index;
                    if (index >= mergedSegment.startIndex && index < mergedSegment.endIndex)
                        colliders.Add(collider);
                }

                for (int i = 0; i < colliders.Count; ++i)
                    colliders[i].SetParent(segmentPathColliders);
            }

            mergedSegments.Remove(mergedSegment);
        }

        private IEnumerator SpawnSegment(string name)
        {
            SpawnLink spawn = PoolController.Instances["LevelPool"].Spawn(name);
            Segment segment = spawn.S.GetComponent<Segment>();
            OnSegmentSpawn?.Invoke(this, segment);
            MergeSegment(spawn, segment);

            bool pass = false;
            segment.SetSegment(mergedSegments.Last().startIndex, () => pass = true);
            yield return new WaitUntil(() => pass);
        }

        private IEnumerator UnspawnSegment(MergedSegment mergedSegment)
        {
            OnSegmentUnspawn?.Invoke(this, mergedSegment.segment);

            bool pass = false;
            mergedSegment.segment.UnsetSegment(() => pass = true);
            yield return new WaitUntil(() => pass);

            UnmergeSegment(mergedSegment);
            mergedSegment.spawn.Despawn();
        }

        private IEnumerator FollowCoroutine()
        {
            followCoroutineStop = false;

            while (true)
            {
                if (followCoroutineStop)
                    break;

                int firstRetainedIndex = Math.Min(PathFollower.index - 1, mergedSegments[0].startIndex - 1);
                if (Road.roadPoints.list.Count >= 40 && Road.roadPoints.offset + 10 <= firstRetainedIndex)
                {
                    Road.roadPoints.MoveOffset(10);
                    foreach (Path path in Paths)
                        path.Points.MoveOffset(10);
                }

                int currentIndex = mergedSegments.FindIndex(element => element.startIndex <= PathFollower.index && element.endIndex > PathFollower.index);
                if (currentIndex == -1)
                {
                    while (mergedSegments.Count > 1)
                        yield return UnspawnSegment(mergedSegments[0]);
                    yield return SpawnSegment(LevelPlanner.Instance.GetNextSegment(mergedSegments.Last().segment));
                }
                else
                {
                    float distanceAhead = Road.roadPoints[Road.roadPoints.Count - 1].distance - PathFollower.Distance;
                    // Distant basement shafts reach into the frame before their source floor.
                    float preparedDistance = Level == "Basement" ? Mathf.Max(generationDistance, 95f) : generationDistance;
                    bool shouldGenerate = distanceAhead < preparedDistance + PathFollower.speed * 0.5f;
                    bool canUnspawn = currentIndex > 0 && PathFollower.Distance - Road.roadPoints[mergedSegments[0].endIndex].distance > retentionDistance;

                    if (shouldGenerate)
                    {
                        yield return SpawnSegment(LevelPlanner.Instance.GetNextSegment(mergedSegments.Last().segment));
                    }
                    else if (canUnspawn)
                    {
                        yield return UnspawnSegment(mergedSegments[0]);
                    }
                }
                yield return new WaitForSeconds(0.3f);
            }
        }
    }
}
