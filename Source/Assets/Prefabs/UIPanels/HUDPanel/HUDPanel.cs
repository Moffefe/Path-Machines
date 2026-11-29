using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class HUDPanel : Singleton<HUDPanel>
    {
        public bool Interactable
        {
            get { return panelController.Interactable; }
        }
        public PathFollower PathFollower
        {
            get;
            private set;
        }
        public PlayerAnimator PlayerAnimator
        {
            get;
            private set;
        }
        public bool PathFollowerSteerable
        {
            get { return PathFollower != null && PathFollower.IsFollowing && PathFollower.index > 0; }
        }



        #region
        public void OnUpClick()
        {
            if (!PathFollowerSteerable) return;
            PlayerAnimator.Jump();
        }

        public bool OnLeftClick()
        {
            if (!PathFollowerSteerable) return false;
            UpdateAnticheat(-1f);

            Vector3 direction = Quaternion.AngleAxis(-90.0f, Vector3.up) * (PathFollower.path.Points[PathFollower.index] - PathFollower.path.Points[PathFollower.index - 1]);
            direction.Normalize();
            if (RaycastPath(out Path path, direction))
            {
                PathFollower.SetPath(path);
                return true;
            }
            else
            {
                return false;
            }
        }

        public bool OnRightClick()
        {
            if (!PathFollowerSteerable) return false;
            UpdateAnticheat(1f);

            Vector3 direction = Quaternion.AngleAxis(90.0f, Vector3.up) * (PathFollower.path.Points[PathFollower.index] - PathFollower.path.Points[PathFollower.index - 1]);
            direction.Normalize();
            if (RaycastPath(out Path path, direction))
            {
                PathFollower.SetPath(path);
                return true;
            }
            else
            {
                return false;
            }
        }
        #endregion

        public void Show(bool toggle, float fadeTime, PathFollower pathFollower = null)
        {
            panelController.Show(toggle, fadeTime);

            if (toggle)
            {
                PathFollower   = pathFollower;
                PlayerAnimator = pathFollower.GetComponent<PlayerAnimator>();

                Revert();
                ToolBox.StartCoroutineHolder(gameObject, ref buttonHoldCoroutine, ButtonHoldCoroutine());
            }
            else
            {
                buttonLeft  = false;
                buttonRight = false;
                buttonHistory.Clear();
                //PlayerAnimator = null;
                //PathFollower   = null;
            }
        }

        public void ReShow(float fadeTime)
        {
            Show(true, fadeTime, PathFollower);
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private PanelController panelController;
        [Tooltip("Shared steering state and jump command.")][SerializeField] private PlayerInputSO playerInputSO;

        private RaycastHit[]  raycastHits;
        private bool          buttonLeft;
        private bool          buttonRight;
        private float         buttonDuration;
        private List<Vector2> buttonHistory;

        private CoroutineHolder buttonHoldCoroutine;



        protected override void Awake()
        {
            raycastHits   = new RaycastHit[20];
            buttonLeft    = false;
            buttonRight   = false;
            buttonHistory = new List<Vector2>();


            base.Awake();
        }

        void OnEnable()
        {
            playerInputSO.steer.OnValueChanged += OnSteerChanged;
            playerInputSO.jump.OnRaised += OnUpClick;
        }

        void OnDisable()
        {
            playerInputSO.steer.OnValueChanged -= OnSteerChanged;
            playerInputSO.jump.OnRaised -= OnUpClick;
            Revert();
        }

        private void OnSteerChanged(float value)
        {
            bool isLeft = value < -0.5f;
            bool isRight = value > 0.5f;
            bool isNewDirection = (isLeft && !buttonLeft) || (isRight && !buttonRight);
            buttonLeft = isLeft;
            buttonRight = isRight;

            if (isNewDirection && Interactable)
            {
                buttonDuration = 0f;
                if (isLeft)
                    OnLeftClick();
                else
                    OnRightClick();
            }
        }

        private void Revert()
        {
            buttonHoldCoroutine?.StopAllCoroutines();
            buttonLeft = false;
            buttonRight = false;
            buttonDuration = 0f;
        }

        private bool RaycastPath(out Path toPath, Vector3 direction)
        {
            bool result = false;
            toPath      = null;

            List<RaycastHit> paths = new List<RaycastHit>();
            Vector3 origin = PathFollower.path.GetPositionFromPosition(PathFollower.index, PathFollower.transform.position);
            int count = Physics.SphereCastNonAlloc(origin, 0.2f, direction, raycastHits, 10.0f, LayerMask.GetMask("Path"));
            for (int i = 0; i < count; ++i)
            {
                Path path = raycastHits[i].collider.GetComponentInParent<Path>();
                if (path == PathFollower.path)
                    continue;

                int index = paths.FindIndex(element => element.collider.GetComponentInParent<Path>() == path);
                if (index != -1)
                {
                    if (raycastHits[i].distance < paths[index].distance)
                        paths[index] = raycastHits[i];
                }
                else
                {
                    paths.Add(raycastHits[i]);
                }
            }
            paths = paths.OrderBy(element => element.distance).Take(1).ToList();

            if (paths.Count == 1 && paths[0].distance < 4.0f)
            {
                bool changePathObstacle = false;
                void SearchObstacle()
                {
                    changePathObstacle = false;

                    for (int i = 0; i < count; ++i)
                    {
                        ObstacleAttacker obstacleAttacker = raycastHits[i].collider.GetComponentInParent<ObstacleAttacker>();
                        if (obstacleAttacker != null && obstacleAttacker.changePath)
                        {
                            changePathObstacle = true;
                            return;
                        }
                    }
                }



                Path path = paths[0].collider.GetComponentInParent<Path>();
                Vector3 direction_2 = path.GetPositionFromDistance(PathFollower.Distance) - origin;
                count = Physics.SphereCastNonAlloc(origin, 0.1f, direction_2.normalized, raycastHits, direction_2.magnitude, LayerMask.GetMask("Attackbox"));
                SearchObstacle();

                if (!changePathObstacle)
                {
                    toPath = path;
                    result = true;
                }
            }

            return result;
        }

        private void UpdateAnticheat(float direction)
        {
            buttonHistory.RemoveAll(element => LevelPlanner.Instance.Duration - element.y > 1f);
            buttonHistory.Add(new Vector2(direction, LevelPlanner.Instance.Duration));

            int anticheat = 0;
            float lastDirection = buttonHistory[0].x;
            foreach (var element in buttonHistory)
            {
                if (lastDirection != element.x)
                {
                    ++anticheat;
                    lastDirection = element.x;
                }
            }
            PathFollower.SetAnticheat(anticheat);
        }

        private IEnumerator ButtonHoldCoroutine()
        {
            while (true)
            {
                if (buttonLeft || buttonRight)
                {
                    buttonDuration += Time.deltaTime;

                    if (buttonLeft != buttonRight && buttonDuration >= 0.21f)
                    {
                        bool pathChanged = false;

                        if (buttonLeft)
                            pathChanged = OnLeftClick();
                        else
                            pathChanged = OnRightClick();

                        if (pathChanged)
                            buttonDuration = 0f;
                    }
                }
                yield return null;
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                panelController = GetComponent<PanelController>();
                if (panelController == null)
                {
                    throw new Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect HUDPanel: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}
