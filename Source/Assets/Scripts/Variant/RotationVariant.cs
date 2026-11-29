using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class RotationVariant : BaseVariant
    {
        [Serializable]
        public class Rotation
        {
            public ScaleVariant.Axis axis;
            public float             min;
            public float             max;
            public float             step;
            public float             rotation;
        }



        [Header("Randomization")]
        public List<Rotation> rotations;



        public override void Randomize()
        {
            rotations.ForEach(element => element.rotation = ToolBox.SnapToStep(Mathf.Lerp(element.min, element.max, UnityEngine.Random.value), element.step));
            Refresh();
        }

        public override void Default()
        {
            base.Default();

            rotations.ForEach(element => element.rotation = ToolBox.SnapToStep(Mathf.Lerp(element.min, element.max, 0.5f), element.step));
            Refresh();
        }

        public override void Refresh()
        {
            Vector3 newRotation = Vector3.zero;

            foreach (Rotation rotation in rotations)
            {
                switch (rotation.axis)
                {
                    case ScaleVariant.Axis.X:
                        newRotation.x = rotation.rotation;
                        break;

                    case ScaleVariant.Axis.Y:
                        newRotation.y = rotation.rotation;
                        break;

                    case ScaleVariant.Axis.Z:
                        newRotation.z = rotation.rotation;
                        break;

                    case ScaleVariant.Axis.XY:
                        newRotation.x = rotation.rotation;
                        newRotation.y = rotation.rotation;
                        break;

                    case ScaleVariant.Axis.XZ:
                        newRotation.x = rotation.rotation;
                        newRotation.z = rotation.rotation;
                        break;

                    case ScaleVariant.Axis.YZ:
                        newRotation.y = rotation.rotation;
                        newRotation.z = rotation.rotation;
                        break;

                    case ScaleVariant.Axis.XYZ:
                        newRotation.x = rotation.rotation;
                        newRotation.y = rotation.rotation;
                        newRotation.z = rotation.rotation;
                        break;
                }
            }

            transform.localRotation = Quaternion.Euler(newRotation);
        }

        public override void Validate()
        {
            if (rotations.Count == 0)
                Debug.LogError($"Incorrect settings in: {GetPath()}");
        }
    }
}