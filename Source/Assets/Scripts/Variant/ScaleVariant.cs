using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class ScaleVariant : BaseVariant
    {
        public enum Axis
        {
            X, Y, Z,
            XY, XZ, YZ,
            XYZ
        }

        [Serializable]
        public class Scaling
        {
            public Axis  axis;
            public float min;
            public float max;
            public float scale;
        }



        [Header("Randomization")]
        public List<Scaling> scalings;



        public override void Randomize()
        {
            scalings.ForEach(element => element.scale = Mathf.Lerp(element.min, element.max, UnityEngine.Random.value));
            Refresh();
        }

        public override void Default()
        {
            base.Default();

            scalings.ForEach(element => element.scale = Mathf.Lerp(element.min, element.max, 0.5f));
            Refresh();
        }

        public override void Refresh()
        {
            Vector3 newScale = Vector3.one;

            foreach (Scaling scaling in scalings)
            {
                switch (scaling.axis)
                {
                    case Axis.X:
                        newScale.x *= scaling.scale;
                        break;

                    case Axis.Y:
                        newScale.y *= scaling.scale;
                        break;

                    case Axis.Z:
                        newScale.z *= scaling.scale;
                        break;

                    case Axis.XY:
                        newScale.x *= scaling.scale;
                        newScale.y *= scaling.scale;
                        break;

                    case Axis.XZ:
                        newScale.x *= scaling.scale;
                        newScale.z *= scaling.scale;
                        break;

                    case Axis.YZ:
                        newScale.y *= scaling.scale;
                        newScale.z *= scaling.scale;
                        break;

                    case Axis.XYZ:
                        newScale.x *= scaling.scale;
                        newScale.y *= scaling.scale;
                        newScale.z *= scaling.scale;
                        break;
                }
            }

            transform.localScale = newScale;
        }

        public override void Validate()
        {
            if (scalings.Count == 0)
                Debug.LogError($"Incorrect settings in: {GetPath()}");

            foreach (Scaling scaling in scalings)
            {
                if (Mathf.Approximately(0.0f, scaling.min) ||
                    Mathf.Approximately(0.0f, scaling.max) ||
                    Mathf.Sign(scaling.min) != Mathf.Sign(scaling.max))
                {
                    Debug.LogError($"Incorrect settings in: {GetPath()}");
                }
            }
        }
    }
}