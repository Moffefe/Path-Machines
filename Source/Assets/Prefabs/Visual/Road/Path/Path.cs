using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class Path : MonoBehaviour
    {
        public Road Road
        {
            get;
            private set;
        }
        public OffsetListVector3 Points
        {
            get;
            private set;
        }



        public float GetDistanceFromPosition(int index, Vector3 position)
        {
            float result;

            Road.RoadPoint next = Road.roadPoints[index];
            if (next.cornerCenter == Vector3.zero)
            {
                Vector3 from = Road.roadPoints[index - 1].position;
                Vector3 to   = Road.roadPoints[index].position;
                position = Math3d.ProjectPointOnLine(from, (to - from).normalized, position);
                result = next.distance - Vector3.Distance(to, position);
            }
            else
            {
                ToolBox.FindCornerIndexes(out int firstCornerIndex, out int lastCornerIndex, Road, index);
                Vector3 from = Road.roadPoints[firstCornerIndex].position - next.cornerCenterAbsolute;
                Vector3 to   = position                                   - next.cornerCenterAbsolute;
                float angle = Vector3.SignedAngle(from, to, Vector3.up);
                if (!next.rightCorner)
                    angle = -angle;

                result = (Road.roadPoints[lastCornerIndex].distance - Road.roadPoints[firstCornerIndex].distance) * (angle / next.cornerAngle);
                result += Road.roadPoints[firstCornerIndex].distance;
            }

            return result;
        }

        public int GetIndexFromDistance(float distance)
        {
            int result = Road.roadPoints.FindIndex(element => element.distance > distance);
            if (result == -1)
                result = Road.roadPoints.Count - 1;

            return result;
        }

        public Vector3 GetPositionFromDistance(float distance, bool onRoad = false)
        {
            Vector3 result;

            int index = GetIndexFromDistance(distance);
            if (index == 0)
            {
                result = onRoad ? Road.roadPoints[index].position : Points[index];
            }
            else
            { 
                Road.RoadPoint next = Road.roadPoints[index];
                if (next.cornerCenter == Vector3.zero)
                {
                    Vector3 from = onRoad ? Road.roadPoints[index - 1].position : Points[index - 1];
                    Vector3 to   = onRoad ? Road.roadPoints[index].position     : Points[index];
                    result = Vector3.Lerp(from, to, Mathf.InverseLerp(Road.roadPoints[index - 1].distance, Road.roadPoints[index].distance, distance));
                }
                else
                {
                    ToolBox.FindCornerIndexes(out int firstCornerIndex, out int lastCornerIndex, Road, index);
                    Vector3 from = (onRoad ? Road.roadPoints[firstCornerIndex].position : Points[firstCornerIndex]) - next.cornerCenterAbsolute;
                    Vector3 to   = (onRoad ? Road.roadPoints[lastCornerIndex].position  : Points[lastCornerIndex])  - next.cornerCenterAbsolute;
                    result = Vector3.Slerp(from, to, Mathf.InverseLerp(Road.roadPoints[firstCornerIndex].distance, Road.roadPoints[lastCornerIndex].distance, distance)) + next.cornerCenterAbsolute;
                }
            }

            return result;
        }

        public Vector3 GetPositionFromPosition(int index, Vector3 position, bool onRoad = false)
        {
            float distance = GetDistanceFromPosition(index, position);
            return GetPositionFromDistance(distance, onRoad);
        }

        public int GetNeighbourCount(bool right = true)
        {
            int result;

            if (right)
                result = transform.parent.Cast<Transform>().Count(element => element.GetSiblingIndex() > transform.GetSiblingIndex());
            else
                result = transform.parent.Cast<Transform>().Count(element => element.GetSiblingIndex() < transform.GetSiblingIndex());

            return result;
        }

        public List<Path> GetNeighbourPaths(bool right = true)
        {
            List<Path> result = new List<Path>();

            if (right)
            {
                result = transform.parent.Cast<Transform>().Where(element => element.GetSiblingIndex() > transform.GetSiblingIndex())
                                                           .OrderBy(element => element.transform.GetSiblingIndex())
                                                           .Select(element => element.GetComponent<Path>())
                                                           .ToList();
            }
            else
            {
                result = transform.parent.Cast<Transform>().Where(element => element.GetSiblingIndex() < transform.GetSiblingIndex())
                                                           .OrderByDescending(element => element.transform.GetSiblingIndex())
                                                           .Select(element => element.GetComponent<Path>())
                                                           .ToList();
            }

            return result;
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        void Awake()
        {
            Road = GetComponentInParent<Road>();
            Points = new OffsetListVector3();
            foreach (Transform child in transform.Find("Points"))
                Points.Add(child.position);
        }
    }
}