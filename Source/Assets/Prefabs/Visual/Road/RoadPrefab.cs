using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class RoadPrefab : PrefabBehaviour
    {
#if UNITY_EDITOR
        [SerializeField] private PathPrefab pathPrefab;

        [SerializeField] private int   pathCount       = 3;
        [SerializeField] private float pathSpace       = 3.0f;
        [SerializeField] private float cornerMinRadius = 3.0f;
        [SerializeField] private float smoothingAngle  = 20.0f;
        [SerializeField] private bool  updatePaths;



        void OnValidate()
        {
            if (updatePaths)
            {
                updatePaths = false;
                Debug.Log("Update Paths");
                EditorCoroutines.Execute(UpdatePaths());
            }
        }

        public IEnumerator UpdatePaths()
        {
            Transform temp = AddObjectIfMissing("Temp");
            DestroyChildren(temp);

            List<Vector3> positions = new List<Vector3>();
            foreach (Transform child in transform.Find("Points"))
            {
                child.name = $"Point_{child.GetSiblingIndex()}";
                positions.Add(child.position);
            }

            List<Road.RoadPoint> roadPoints = new List<Road.RoadPoint>();

            List<List<Vector3>> pathsPositions = new List<List<Vector3>>();
            for (int i = 0; i < pathCount; ++i)
                pathsPositions.Add(new List<Vector3>());
            for (int i = 0; i < positions.Count - 1; ++i)
            {
                Vector3 currentDirection  = positions[i + 1] - positions[i];
                Vector3 previousDirection = i > 0                   ? positions[i] - positions[i - 1]     : currentDirection;
                Vector3 nextDirection     = i < positions.Count - 2 ? positions[i + 2] - positions[i + 1] : currentDirection;

                Vector3 perpendicular      = Vector3.Cross(currentDirection, Vector3.up).normalized;
                Vector3 perpendicularStart = Vector3.Cross(previousDirection, Vector3.up).normalized + perpendicular;
                Vector3 perpendicularEnd   = Vector3.Cross(nextDirection, Vector3.up).normalized     + perpendicular;

                void AddPositions(Vector3 position, Vector3 direction_1, Vector3 direction_2, Vector3 perpendicularSide)
                {
                    float cornerAngle = Vector3.SignedAngle(direction_1, direction_2, Vector3.up);
                    bool rightCorner = cornerAngle > 0.0f;
                    cornerAngle = Mathf.Abs(cornerAngle);
                    float counterAngleHalf = (180.0f - cornerAngle) * 0.5f;

                    Vector3 cornerCenter = rightCorner ? -perpendicularSide.normalized : perpendicularSide.normalized;
                    cornerCenter *= cornerMinRadius / Mathf.Sin(counterAngleHalf * Mathf.Deg2Rad);
                    cornerCenter = Math3d.AddVectorLength(cornerCenter, (pathCount * 0.5f - 0.5f) * (pathSpace / Mathf.Sin(counterAngleHalf * Mathf.Deg2Rad)));
                    Vector3 cornerCenterAbsolute = cornerCenter + position;

                    void AddPositionsToPath(int pathsPositionsIndex = -1)
                    {
                        Vector3 offset;
                        if (pathsPositionsIndex != -1)
                            offset = position + (perpendicular * (pathSpace * (pathCount - 1)) * 0.5f) + -perpendicular.normalized * (pathSpace * pathsPositionsIndex);
                        else
                            offset = position;

                        Math3d.LineLineIntersection(out Vector3 begin,
                                                    offset,
                                                    currentDirection,
                                                    position,
                                                    perpendicularSide);

                        Math3d.LineLineIntersection(out Vector3 to,
                                                    begin,
                                                    currentDirection,
                                                    cornerCenterAbsolute,
                                                    perpendicular);
                        Vector3 from = cornerCenterAbsolute + -cornerCenter.normalized * (to - cornerCenterAbsolute).magnitude;
                        if (ToolBox.CloseEnough(position, positions[i + 1]))
                            ToolBox.SwitchValues(ref from, ref to);

                        int middleCount = Mathf.FloorToInt(cornerAngle / smoothingAngle * 0.5f);
                        float angleStep = Vector3.SignedAngle(from - cornerCenterAbsolute, to - cornerCenterAbsolute, Vector3.up) / (middleCount + 1);
                        List<Vector3> middles = new List<Vector3>();
                        for (int j = 1; j <= middleCount; ++j)
                            middles.Add(cornerCenterAbsolute + Quaternion.AngleAxis(angleStep * j, Vector3.up) * (from - cornerCenterAbsolute));

                        if (pathsPositionsIndex != -1)
                        {
                            pathsPositions[pathsPositionsIndex].Add(from);
                            pathsPositions[pathsPositionsIndex].AddRange(middles);
                            pathsPositions[pathsPositionsIndex].Add(to);
                        }
                        else
                        {
                            void AddRoadPoint(Vector3 position_2, bool corner)
                            {
                                if (corner)
                                    roadPoints.Add(new Road.RoadPoint(position_2, pathCount, pathSpace, cornerMinRadius, cornerCenter, cornerCenterAbsolute, rightCorner, cornerAngle));
                                else
                                    roadPoints.Add(new Road.RoadPoint(position_2, pathCount, pathSpace, cornerMinRadius));
                            }
                            AddRoadPoint(from, !(i == 0 || ToolBox.CloseEnough(position, positions[i + 1])));
                            foreach (Vector3 middle in middles)
                                AddRoadPoint(middle, true);
                            AddRoadPoint(to, true);
                        }
                    }
                    for (int j = 0; j < pathCount; ++j)
                        AddPositionsToPath(j);
                    AddPositionsToPath();
                }
                AddPositions(positions[i],     previousDirection, currentDirection, perpendicularStart);
                AddPositions(positions[i + 1], currentDirection,  nextDirection,    perpendicularEnd);
            }

            for (int i = 0; i < pathsPositions.Count; ++i)
                pathsPositions[i] = ToolBox.RemoveOverlapingPoints(pathsPositions[i]);

            Transform paths = AddObjectIfMissing("Paths");
            DestroyChildren(paths);
            for (int i = 0; i < pathCount; ++i)
            {
                PathPrefab path = Instantiate(pathPrefab, paths);
                path.name = $"Path_{i}";
                DestroyChildren(path.transform.Find("Points"));

                foreach (Vector3 position in pathsPositions[i])
                {
                    Transform point = new GameObject("Point").GetComponent<Transform>();
                    point.SetParent(path.transform.Find("Points"));
                    point.position = position;
                }

                yield return path.UpdatePositions();
            }

            List<Road.RoadPoint> roadPointsNoOverlap = new List<Road.RoadPoint>();
            roadPointsNoOverlap.Add(roadPoints[0]);
            for (int i = 1; i < roadPoints.Count; ++i)
            {
                if (!ToolBox.CloseEnough(roadPoints[i].position, roadPointsNoOverlap.Last().position))
                {
                    roadPointsNoOverlap.Add(roadPoints[i]);
                }
                else
                {
                    if (roadPoints[i].cornerCenterAbsolute == Vector3.positiveInfinity)
                        roadPointsNoOverlap[roadPointsNoOverlap.Count - 1] = roadPoints[i];
                }
            }
            roadPoints = roadPointsNoOverlap;
            float distanceSum = 0.0f;
            for (int i = 1; i < roadPoints.Count; ++i)
            {
                distanceSum += Vector3.Distance(roadPoints[i].position, roadPoints[i - 1].position);
                roadPoints[i].distance = distanceSum;
            }
            GetComponent<Road>().roadPoints = new OffsetListRoadPoint(roadPoints);

            ToolBox.DirtyPrefab();
        }
#endif
    }
}