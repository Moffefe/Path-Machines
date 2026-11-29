using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;



namespace CrazePath
{
    /// <summary>
    /// Frames the desktop landscape view and anticipates bends along the player's road.
    /// </summary>
    public class CameraController : MonoBehaviour
    {

        public int Width
        {
            get;
            private set;
        }
        public int Height
        {
            get;
            private set;
        }
        public float Ratio
        {
            get;
            private set;
        }
        public Transform Target
        {
            get;
            private set;
        }
        public Rigidbody TargetRB
        {
            get;
            private set;
        }
        public bool OnPath
        {
            get;
            private set;
        }
        public Camera Camera
        {
            get { return camera; }
        }



        #region
        public void OnSplashBegin(GameFlowSO gc)
        {
            if (screenFitCoroutine == null)
                screenFitCoroutine = StartCoroutine(ScreenFitCoroutine());
        }
        public void OnPathChange(PathFollower pathFollower, Path fromPath, Path toPath)
        {
            ScreenFit(false, true, false);
        }
        #endregion

        public void Follow(Transform target, bool onPath, FramingSettings framing = null)
        {
            CancelFocus();
            pivot_1.localPosition = Vector3.zero;

            cameraSO.Target = target;
            cameraSO.OnPath = onPath;
            cameraSO.TargetRB = target != null ? target.GetComponent<Rigidbody>() : null;
            Target = target;
            OnPath = onPath;
            fixedFraming = framing;
            TargetRB = target != null ? target.GetComponent<Rigidbody>() : null;
            pathFollower = null;
            road = null;

            if (OnPath)
            {
                pathFollower = target.GetComponent<PathFollower>();
                road         = pathFollower.path.GetComponentInParent<Road>();
            }

            ScreenFit(true, true, true);
            if (Target != null)
                transform.position = Target.position;

            cameraSO.projectionChanged.Raise(cameraSO);
        }

        public void Focus(bool toggle)
        {
            CancelFocus();
            bool canFocus = isActiveAndEnabled && OnPath && Target != null && Target.gameObject.activeInHierarchy && pathFollower != null && pathFollower.path != null;
            if (!canFocus)
            {
                pivot_1.localPosition = Vector3.zero;
                return;
            }

            Vector3 to = Vector3.zero;
            if (toggle)
            {
                OffsetListVector3 points = pathFollower.path.Points;
                int index = pathFollower.index;
                if (points == null || index < points.offset || index >= points.Count)
                {
                    pivot_1.localPosition = Vector3.zero;
                    return;
                }

                Vector3 a = index > points.offset ? points[index - 1] : Target.position;
                Vector3 b = points[index];
                to = transform.InverseTransformDirection((a - b).normalized * 5f);
            }
            focusCoroutine = StartCoroutine(FocusCoroutine(to));
        }

        public void Shake(float duration = 0f)
        {
            if (shakeAnimator.IsAnimating())
                return;

            shakeAnimator.duration = duration;
            shakeAnimator.StartAnimation();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Serializable]
        public class FramingSettings
        {
            [Tooltip("Camera pivot offset used to capture the baked background.")] public Vector3 position;
            [Tooltip("Pitch and yaw of the reference camera, in degrees.")] public Vector2 angles;
            [Range(15f, 60f)] [Tooltip("Vertical field of view of the reference image.")] public float fieldOfView = 38f;
            [Min(0.1f)] [Tooltip("Reference image width divided by height. Wider screens crop vertically; narrower screens crop horizontally.")] public float aspect = 2.4f;
        }

        [Tooltip("Shared GameFlow contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared CameraState contract.")][SerializeField] private CameraStateSO cameraSO;
        [Serializable]
        private class PivotSet
        {
            public float ratio;
            [FormerlySerializedAs("size")] [Range(15f, 60f)] public float fieldOfView;

            public float   rotation_1;
            public float   rotation_1_R;
            public float   rotation_2;
            public Vector3 position;

            public AnimationCurve rotationCurveLeft;
            public AnimationCurve rotationCurveRight;
            public AnimationCurve centeringCurve;

            public float[] centeringLeft;
            public float[] centeringRight;



            public PivotSet(PivotSet from, PivotSet to, float ratio)
            {
                float t = Mathf.InverseLerp(from.ratio, to.ratio, ratio);

                this.ratio = ratio;
                fieldOfView = Mathf.Lerp(from.fieldOfView, to.fieldOfView, t);

                rotation_1   = Mathf.Lerp(  from.rotation_1,   to.rotation_1, t);
                rotation_1_R = Mathf.Lerp(from.rotation_1_R, to.rotation_1_R, t);
                rotation_2   = Mathf.Lerp(  from.rotation_2,   to.rotation_2, t);
                position     = Vector3.Lerp(  from.position,     to.position, t);

                rotationCurveLeft  = ToolBox.Lerp(from.rotationCurveLeft,  to.rotationCurveLeft,  t);
                rotationCurveRight = ToolBox.Lerp(from.rotationCurveRight, to.rotationCurveRight, t);
                centeringCurve     = ToolBox.Lerp(from.centeringCurve,     to.centeringCurve,     t);

                centeringLeft  = from.centeringLeft.Zip( to.centeringLeft,  (element_1, element_2) => Mathf.Lerp(element_1, element_2, t)).ToArray();
                centeringRight = from.centeringRight.Zip(to.centeringRight, (element_1, element_2) => Mathf.Lerp(element_1, element_2, t)).ToArray();
            }
        }

        private class CachedSettings
        {
            public PivotSet   pivotSet;
            public int        index;
            public float      rotationOverride;
            public Vector3    positionOverride;
        }



        [Header("Off Path")]
        [SerializeField] private PivotSet[] offPathH;

        [Header("On Path")]
        [SerializeField] private PivotSet[] pivotSetsPerspectiveHorizontal;
        [SerializeField] private float      cornerDetectDistance;
        [SerializeField] [Range(0f, 0.4f)] [Tooltip("Minimum horizontal viewport margin around the player, including during bends.")] private float playerHorizontalMargin = 0.18f;

        [Header("References")]
        [SerializeField] private Transform  pivot_1;
        [SerializeField] private Transform  pivot_2;
        [SerializeField] private new Camera camera;

        private PathFollower   pathFollower;
        private Road           road;
        private CachedSettings cachedSettings;
        private FramingSettings fixedFraming;

        private ShakeAnimator   shakeAnimator;
        private Coroutine focusCoroutine;
        private Coroutine screenFitCoroutine;



        private void Awake()
        {
            cameraSO.Camera = camera;
            cameraSO.Rig = transform;
            shakeAnimator = GetComponentInChildren<ShakeAnimator>();
            MeasureScreen();
            cameraSO.Width = Width;
            cameraSO.Height = Height;
            cameraSO.Ratio = Ratio;
            ScreenFit(true, true, true);

        }

        void OnEnable()
        {
            cameraSO.Camera = camera;
            cameraSO.Rig = transform;
            cameraSO.requestFollow.OnRaised += OnFollowRequested;
            cameraSO.requestFocus.OnRaised += Focus;
            cameraSO.requestShake.OnRaised += Shake;
            gameFlowSO.splashBegun.OnRaised += OnSplashBegin;
            gameFlowSO.menuEntered.OnRaised        += OnSplashBegin;
            PathFollower.OnPathChange    += OnPathChange;
        }

        void OnDisable()
        {
            cameraSO.requestFollow.OnRaised -= OnFollowRequested;
            cameraSO.requestFocus.OnRaised -= Focus;
            cameraSO.requestShake.OnRaised -= Shake;
            gameFlowSO.splashBegun.OnRaised -= OnSplashBegin;
            gameFlowSO.menuEntered.OnRaised        -= OnSplashBegin;
            PathFollower.OnPathChange    -= OnPathChange;
            CancelFocus();
            pivot_1.localPosition = Vector3.zero;
            if (screenFitCoroutine != null)
                StopCoroutine(screenFitCoroutine);
            screenFitCoroutine = null;
            if (cameraSO.Camera == camera)
            {
                cameraSO.Camera = null;
                cameraSO.Rig = null;
                cameraSO.Target = null;
                cameraSO.TargetRB = null;
                cameraSO.OnPath = false;
            }
        }

        void LateUpdate()
        {
            ScreenFit();

            Vector3 targetPosition      = transform.position;
            Quaternion targetRotation   = Quaternion.Euler(0.0f, cachedSettings.rotationOverride, 0.0f);
            Vector3 targetPositionPivot = cachedSettings.positionOverride;

            if (Target != null)
            {
                targetPosition = TargetRB != null ? TargetRB.position : Target.position;

                if (OnPath)
                    GetPivotTransformsFromRoad(ref targetRotation, ref targetPositionPivot);
            }

            var deltaTime = Time.timeScale > 0f ? Time.smoothDeltaTime : Time.unscaledDeltaTime;
            transform.position    = Vector3.Lerp(   transform.position,    targetPosition,      deltaTime * (!OnPath ? 5.0f : pathFollower.speed * 0.5f));
            pivot_1.localRotation = Quaternion.Lerp(pivot_1.localRotation, targetRotation,      deltaTime * (!OnPath ? 2.0f : pathFollower.speed * 0.2f));
            pivot_2.localPosition = Vector3.Lerp(   pivot_2.localPosition, targetPositionPivot, deltaTime * (!OnPath ? 1.0f : pathFollower.speed * 0.1f));
        }

        private void PublishViewSize()
        {
            cameraSO.Width = Width;
            cameraSO.Height = Height;
            cameraSO.Ratio = Ratio;
            cameraSO.screenSizeChanged.Raise(cameraSO);
        }

        private void OnFollowRequested(CameraFollowRequest request) => Follow(request.target, request.onPath, request.framing);

        private void MeasureScreen()
        {
            Width      = Mathf.Max(1, Screen.height);
            Height     = Mathf.Max(1, Screen.width);
            Ratio      = (float)Height / Width;
        }

        private void ScreenFit(bool force_0 = false, bool force_1 = false, bool resetPivots = false)
        {
            UpdateCachedSettings(force_0);
            UpdateOverride(force_1);

            if (resetPivots)
            {
                Quaternion targetRotation   = Quaternion.Euler(0.0f, cachedSettings.rotationOverride, 0.0f);
                Vector3 targetPositionPivot = cachedSettings.positionOverride;
                if (OnPath)
                    GetPivotTransformsFromRoad(ref targetRotation, ref targetPositionPivot);

                pivot_1.localRotation = targetRotation;
                pivot_2.localRotation = Quaternion.Euler(cachedSettings.pivotSet.rotation_2, 0.0f, 0.0f);
                pivot_2.localPosition = targetPositionPivot;
            }
        }

        private void UpdateCachedSettings(bool force)
        {
            if (!force && cachedSettings != null)
                return;

            PivotSet[] pivotSets = OnPath ? pivotSetsPerspectiveHorizontal : offPathH;

            if (cachedSettings == null)
                cachedSettings = new CachedSettings();
            cachedSettings.pivotSet = new PivotSet(pivotSets[0], pivotSets[1], Ratio);
            if (fixedFraming != null && !OnPath)
            {
                float coverage = Mathf.Min(1f, fixedFraming.aspect / Ratio);
                cachedSettings.pivotSet.position = fixedFraming.position;
                cachedSettings.pivotSet.rotation_1 = fixedFraming.angles.y;
                cachedSettings.pivotSet.rotation_2 = fixedFraming.angles.x;
                cachedSettings.pivotSet.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(fixedFraming.fieldOfView * Mathf.Deg2Rad * 0.5f) * coverage) * Mathf.Rad2Deg;
            }

            camera.orthographic = false;
            camera.fieldOfView = cachedSettings.pivotSet.fieldOfView;
        }

        private void UpdateOverride(bool force)
        {
            if (!force               &&
                pathFollower != null &&
                cachedSettings.index == pathFollower.index)
                return;

            cachedSettings.index            = pathFollower != null ? pathFollower.index : -1;
            cachedSettings.rotationOverride = cachedSettings.pivotSet.rotation_1;
            cachedSettings.positionOverride = cachedSettings.pivotSet.position;

            if (OnPath)
            {
                int left      = ToolBoxPath.GetPathCountToWall(pathFollower.index, pathFollower.path.transform.GetSiblingIndex(), false);
                int right     = ToolBoxPath.GetPathCountToWall(pathFollower.index, pathFollower.path.transform.GetSiblingIndex());
                int pathCount = left + right + 1;

                if (left > 1)
                {
                    cachedSettings.positionOverride = new Vector3(Mathf.Lerp(cachedSettings.pivotSet.position.x, cachedSettings.pivotSet.position.x * 0.4f, left / 3f),
                                                                  cachedSettings.pivotSet.position.y,
                                                                  cachedSettings.pivotSet.position.z);
                }

                cachedSettings.rotationOverride = Mathf.Lerp(cachedSettings.pivotSet.rotation_1, cachedSettings.pivotSet.rotation_1_R, pathCount > 1 ? left / (pathCount - 1f) : 0.5f);
            }
            else
            {
                cachedSettings.rotationOverride = cachedSettings.pivotSet.rotation_1;
                cachedSettings.positionOverride = new Vector3(fixedFraming != null ? cachedSettings.pivotSet.position.x : 0f, cachedSettings.pivotSet.position.y, cachedSettings.pivotSet.position.z);
            }
        }

        void GetPivotTransformsFromRoad(ref Quaternion targetRotation, ref Vector3 targetPositionPivot)
        {
            Vector3 forward = Vector3.zero;
            if (pathFollower.index > 0)
            {
                int inCornerIndex = pathFollower.index;
                int lastIndex = pathFollower.path.Points.Count - 1;
                while (inCornerIndex < lastIndex && road.roadPoints[inCornerIndex].cornerCenter == Vector3.zero)
                    ++inCornerIndex;
                if (road.roadPoints[inCornerIndex].cornerCenter != Vector3.zero)
                {
                    ToolBox.FindCornerIndexes(out int firstCornerIndex, out int lastCornerIndex, road, inCornerIndex);

                    float lerpingDistance = road.roadPoints[lastCornerIndex].distance - road.roadPoints[firstCornerIndex].distance;
                    lerpingDistance += cornerDetectDistance;
                    float currentDistance = road.roadPoints[lastCornerIndex].distance - pathFollower.Distance;
                    float t = Mathf.InverseLerp(lerpingDistance, 0.0f, currentDistance);
                    
                    Vector3 enter = pathFollower.path.Points[firstCornerIndex]    - pathFollower.path.Points[firstCornerIndex - 1];
                    Vector3 exit  = pathFollower.path.Points[lastCornerIndex + 1] - pathFollower.path.Points[lastCornerIndex];
                    forward = Vector3.Slerp(enter, exit, road.roadPoints[inCornerIndex].rightCorner ? cachedSettings.pivotSet.rotationCurveRight.Evaluate(t) : cachedSettings.pivotSet.rotationCurveLeft.Evaluate(t));

                    if (road.roadPoints[inCornerIndex].cornerAngle > 30.0f)
                    {
                        int offset = (road.roadPoints[pathFollower.index].pathCount - 4) / 2;
                        int index = Mathf.Clamp(pathFollower.path.transform.GetSiblingIndex() - offset, 0, 3);
                        float x = Mathf.Lerp(Math.Abs(cachedSettings.pivotSet.position.x),
                                             -Math.Abs(cachedSettings.pivotSet.position.x),
                                             road.roadPoints[inCornerIndex].rightCorner ? cachedSettings.pivotSet.centeringRight[index] : cachedSettings.pivotSet.centeringLeft[index]);
                        targetPositionPivot = new Vector3(Mathf.Lerp(cachedSettings.positionOverride.x, x, cachedSettings.pivotSet.centeringCurve.Evaluate(t)),
                                                          cachedSettings.positionOverride.y,
                                                          cachedSettings.positionOverride.z);
                    }
                }
            }

            if (forward == Vector3.zero)
            {
                if (pathFollower.index > 0)
                    forward = pathFollower.path.Points[pathFollower.index] - pathFollower.path.Points[pathFollower.index - 1];
                else
                    forward = pathFollower.path.Points[pathFollower.index] - Target.position;
            }

            forward = Math3d.ProjectVectorOnPlane(pivot_1.parent.up, forward);
            forward = Quaternion.AngleAxis(cachedSettings.rotationOverride, pivot_1.parent.up) * forward;
            targetRotation = Quaternion.LookRotation(forward, pivot_1.parent.up);

            float pitch = cachedSettings.pivotSet.rotation_2 * Mathf.Deg2Rad;
            float depth = targetPositionPivot.y * Mathf.Sin(pitch) - targetPositionPivot.z * Mathf.Cos(pitch);
            float halfWidth = depth * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * camera.aspect;
            float maxOffset = halfWidth * (1f - playerHorizontalMargin * 2f);
            targetPositionPivot.x = Mathf.Clamp(targetPositionPivot.x, -maxOffset, maxOffset);
        }

        private IEnumerator ScreenFitCoroutine()
        {
            bool CheckSize(Vector2 size)
            {
                return size.x == Screen.width && size.y == Screen.height;
            }



            Vector2 screenSize = new Vector2(Screen.width, Screen.height);
            while (true)
            {
                yield return null;

                if (!CheckSize(screenSize))
                {
                    Vector2 newScreenSize = new Vector2(Screen.width, Screen.height);

                    bool match = true;
                    for (int i = 0; i < 3; ++i)
                    {
                        yield return null;

                        if (!CheckSize(newScreenSize))
                        {
                            match = false;
                            break;
                        }
                    }

                    if (match)
                    {
                        screenSize = newScreenSize;
                        MeasureScreen();
                        ScreenFit(true, true, true);
                        PublishViewSize();
                    }
                }
            }
        }

        private void CancelFocus()
        {
            if (focusCoroutine != null)
                StopCoroutine(focusCoroutine);
            focusCoroutine = null;
        }

        private IEnumerator FocusCoroutine(Vector3 to)
        {
            yield return Lerp.Transform_localPosition(pivot_1,
                                                      pivot_1.localPosition,
                                                      to,
                                                      1f,
                                                      EasingFunction.Ease.EaseOutCubic);
            focusCoroutine = null;
        }
    }
}
