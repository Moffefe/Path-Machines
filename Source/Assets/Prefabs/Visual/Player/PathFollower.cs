using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class PathFollower : MonoBehaviour
    {
        public static event Action<PathFollower, Path, Path> OnPathChange;

        public float      speed = 10.0f;
        public BaseJumper jumper;
        public Path       path;
        public int        index;

        public bool IsFollowing
        {
            get;
            private set;
        }
        public float Distance
        {
            get;
            private set;
        }



        public void Follow(bool toggle, bool immediate = false)
        {
            IsFollowing = toggle;
            rigidbody.drag = IsFollowing ? originalDrag : originalDrag * 3.0f;
            SetAnticheat(0);

            if (immediate)
            {
                if (IsFollowing)
                    rigidbody.velocity = Math3d.SetVectorLength(path.Points[index] - transform.position, speed * 0.7f);
                else
                    rigidbody.Sleep();
            }
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            rigidbody.position = position;
            transform.Find("Pivot").rotation = rotation;
        }

        public void SetJumper(Path fromPath, Vector3 fromPosition, int fromIndex, Path toPath)
        {
            jumpers.RemoveAll(element => element == null);
            BaseJumper jumper = jumpers.FirstOrDefault(element => element.fromPath == fromPath && Vector3.Distance(element.fromPosition, fromPosition) < closeDistanceJumper);
            if (jumper != null)
            {
                jumpers.Remove(jumper);
                jumper.UnsetJumper();
            }
            else
            {
                jumper = Instantiate(this.jumper);
                jumper.SetJumper(fromPath, fromPosition, fromIndex, toPath);
                jumpers.Add(jumper);
            }
        }

        public void SetPath(Path path)
        {
            if (this.path == path)
                return;

            Path previousPath = this.path;
            this.path = path;
            OnPathChange?.Invoke(this, previousPath, path);
        }

        public void SetAnticheat(int anticheat)
        {
            this.anticheat = anticheat;
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        private float closeDistance       = 1.0f;
        private float closeDistanceJumper = 1.7f;

        private new Rigidbody    rigidbody;
        private float            originalDrag;
        private List<BaseJumper> jumpers;

        private int anticheat;



        void Awake()
        {
            rigidbody    = GetComponent<Rigidbody>();
            originalDrag = rigidbody.drag;
            jumpers      = new List<BaseJumper>();
            Follow(false);
        }

        void FixedUpdate()
        {
            if (IsFollowing)
            {
                if (Vector3.Distance(path.Points[index], transform.position) < closeDistance)
                {
                    if (index < path.Points.Count - 1)
                    {
                        ++index;
                    }
                    else
                    {
                        //Follow(false);
                        return;
                    }
                }
                else
                {
                    if (index < path.Points.Count - 1 &&
                        !ToolBox.CloseEnough(path.Points[index], Math3d.ProjectPointOnLineSegment(path.Points[index], path.Points[index + 1], transform.position)))
                    {
                        ++index;
                    }
                }

                jumpers.RemoveAll(element => element == null);
                BaseJumper jumper = jumpers.FirstOrDefault(element => element.fromPath == path && Vector3.Distance(element.fromPosition, transform.position) < closeDistanceJumper);
                if (jumper != null)
                {
                    path = jumper.toPath;
                    OnPathChange?.Invoke(this, jumper.fromPath, jumper.toPath);
                }

                Vector3 followForce = path.Points[index] - transform.position;
                followForce = Math3d.SetVectorLength(followForce, speed);

                Vector3 correctForce = Vector3.zero;
                if (index > 0)
                {
                    Vector3 alongPath         = (path.Points[index] - path.Points[index - 1]).normalized;
                    Vector3 toPath            = Math3d.ProjectPointOnLine(path.Points[index], alongPath, transform.position) - transform.position;
                    float toPathMagnitude     = toPath.magnitude;

                    float velocityDot         = 0;
                    Vector3 velocityProjected = Vector3.zero;
                    if (toPathMagnitude > 0.001f)
                    {
                        velocityDot       = Vector3.Dot(toPath.normalized, rigidbody.velocity.normalized);
                        velocityProjected = Vector3.Project(rigidbody.velocity, toPath);
                    }

                    Vector3 toPathForce = Vector3.zero;
                    if (velocityProjected.magnitude < speed * 1.0f)
                        toPathForce = toPath;

                    Vector3 antiEscapeForce = Vector3.zero;
                    if (velocityDot < 0.0f)
                        antiEscapeForce = -velocityProjected;
                    else
                        antiEscapeForce = -velocityProjected * Mathf.Max(0.0f, 1.4f - toPathMagnitude);

                    correctForce = toPathForce * speed * 4f + antiEscapeForce * Mathf.Pow(antiEscapeForce.magnitude, 1.4f);
                    correctForce = Vector3.ClampMagnitude(correctForce, 500.0f);

                    if (toPathMagnitude >= 0.5f)
                    {
                        float alongPathSpeed = Vector3.Project(rigidbody.velocity, alongPath).magnitude;
                        if (path.Road.roadPoints[index].cornerCenter == Vector3.zero)
                        {
                            if (anticheat <= 2)
                            {
                                float speedLimit = speed * 0.3f;
                                if (alongPathSpeed > speedLimit)
                                    followForce *= ToolBox.Map(speed, speedLimit, -2f, 0f, alongPathSpeed);
                            }
                            else
                            {
                                followForce *= ToolBox.Map(0f, speed, 8f, 1f, rigidbody.velocity.magnitude);
                            }
                        }
                        else
                        {
                            if (alongPathSpeed > speed * 0.6f)
                                followForce *= 0f;
                        }
                    }
                    else
                    {
                        followForce *= ToolBox.Map(0f, speed, 5f, 1f, rigidbody.velocity.magnitude);
                    }
                }

                Vector3 force = followForce + correctForce;
                rigidbody.AddForce(force, ForceMode.Acceleration);

                ComputeDistance();
            }
        }

        private void ComputeDistance()
        {
            float distance = 0.0f;
            if (index > 0)
                distance = path.GetDistanceFromPosition(index, transform.position);

            Distance = distance;
        }
    }
}