using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class AnimatorObstacle : MonoBehaviour, ISpeedSettableObstacle
    {
        public float Duration { get => -1f; set { } }
        public float DurationAssault { get => -1f; set { } }
        public float AnimatorSpeed { get => animator.speed; set => animator.speed = value; }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private Animator animator;
        [SerializeField] private float    playerDistance;

        [SerializeField] [HideInInspector] private int idle;

        private Transform player;



        void Awake()
        {
            player = GameObject.Find("Player").transform;
        }

        void OnEnable()
        {
            StartCoroutine(WaitForPlayer());
        }

        private IEnumerator WaitForPlayer()
        {
            yield return new WaitUntil(() => Vector3.Distance(transform.position, player.position) <= playerDistance);
            animator.Play(idle, 0, UnityEngine.Random.Range(0f, 1f));
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (animator == null ||
                    playerDistance <= 0f)
                {
                    throw new Exception();
                }

                {
                    this.animator.avatar          = null;
                    this.animator.applyRootMotion = false;
                    this.animator.updateMode      = AnimatorUpdateMode.Normal;
                    this.animator.cullingMode     = AnimatorCullingMode.CullUpdateTransforms;

                    var animator = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(this.animator.runtimeAnimatorController));
                    if (animator.layers.Length != 1)
                        throw new Exception();

                    List<string> stateNames = animator.layers[0].stateMachine.states.Select(element => element.state.name).ToList();
                    if (stateNames.Any(element => element != "Idle"))
                        throw new Exception();
                    if (!stateNames.Contains("Idle"))
                        throw new Exception();
                    idle = Animator.StringToHash("Idle");

                    foreach (var state in animator.layers[0].stateMachine.states)
                    {
                        if (animator.parameters.FirstOrDefault(element => element.name == state.state.name) == null)
                            throw new Exception();

                        if (state.state.motion == null || state.state.motion.name != state.state.name)
                            throw new Exception();

                        state.state.speed                      = 1f;
                        state.state.speedParameterActive       = false;
                        state.state.timeParameterActive        = false;
                        state.state.mirror                     = false;
                        state.state.mirrorParameterActive      = false;
                        state.state.cycleOffset                = 0f;
                        state.state.cycleOffsetParameterActive = false;
                        state.state.iKOnFeet                   = false;
                        state.state.writeDefaultValues         = true;
                    }

                    foreach (var transition in animator.layers[0].stateMachine.anyStateTransitions)
                    {
                        transition.solo                = false;
                        transition.mute                = false;
                        transition.hasExitTime         = false;
                        transition.exitTime            = 1f;
                        transition.hasFixedDuration    = true;
                        transition.duration            = 0.2f;
                        transition.offset              = 0f;
                        transition.interruptionSource  = UnityEditor.Animations.TransitionInterruptionSource.None;
                        transition.canTransitionToSelf = true;

                        if (transition.conditions.Length != 1 || transition.conditions[0].parameter != transition.destinationState.name)
                            throw new Exception();
                    }

                    ToolBox.ResetAnimatorParameters(animator);
                }
            }
            catch (Exception e)
            {
                var st    = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line  = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect AnimatorObstacle: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}