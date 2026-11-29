using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class Road : MonoBehaviour
    {
        [Serializable]
        public class RoadPoint
        {
            public Vector3 position;
            public float   distance;

            public int   pathCount;
            public float pathSpace;
            public float cornerMinRadius;

            public Vector3 cornerCenter;
            public Vector3 cornerCenterAbsolute;
            public bool    rightCorner;
            public float   cornerAngle;



            public RoadPoint(Vector3 position,
                             int     pathCount,
                             float   pathSpace,
                             float   cornerMinRadius)
            {
                this.position        = position;

                this.pathCount       = pathCount;
                this.pathSpace       = pathSpace;
                this.cornerMinRadius = cornerMinRadius;

                cornerCenter         = Vector3.zero;
                cornerCenterAbsolute = Vector3.positiveInfinity;
            }

            public RoadPoint(Vector3 position,
                             int     pathCount,
                             float   pathSpace,
                             float   cornerMinRadius,
                             Vector3 cornerCenter,
                             Vector3 cornerCenterAbsolute,
                             bool    rightCorner,
                             float   cornerAngle)
            : this(position, pathCount, pathSpace, cornerMinRadius)
            {
                this.cornerCenter         = cornerCenter;
                this.cornerCenterAbsolute = cornerCenterAbsolute;
                this.rightCorner          = rightCorner;
                this.cornerAngle          = cornerAngle;
            }
        }



        public OffsetListRoadPoint roadPoints;

        ///////////////////////////////////////////////////////////////////////////////private////////////////
    }
}