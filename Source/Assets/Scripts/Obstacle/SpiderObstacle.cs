using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class SpiderObstacle : MonoBehaviour
    {
        public static Action<SpiderObstacle, int> Trigger;
        public static Action<SpiderObstacle, int> Damage;

        [SerializeField] private Animator animator;
        [SerializeField] private float    playerDistance;

        [SerializeField] [HideInInspector] private int idle;
        [SerializeField] [HideInInspector] private int trigger;

        private Transform player;
        private bool      triggered;
        private int       enableID;



        void Awake()
        {
            player = GameObject.Find("Player").transform;

            foreach (var ab in GetComponentsInChildren<AttackBox>(true))
            {
                ab.OnAttack += (attackbox, hitbox, damage) =>
                {
                    if (damage > 0f)
                        Damage?.Invoke(this, enableID);
                };
            }
        }

        void OnEnable()
        {
            triggered = false;
            enableID = UnityEngine.Random.Range(int.MinValue, int.MaxValue);
            StartCoroutine(WaitForPlayer());
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null || triggered)
                return;

            triggered = true;

            animator.SetTrigger(trigger);
            Trigger?.Invoke(this, enableID);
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
                    if (stateNames.Any(element => element != "Idle" && element != "Trigger"))
                        throw new Exception();
                    if (!stateNames.Contains("Idle"))
                        throw new Exception();
                    idle = Animator.StringToHash("Idle");

                    var collider = GetComponent<Collider>();
                    if (collider != null)
                    {
                        collider.isTrigger      = true;
                        collider.sharedMaterial = null;

                        if (!stateNames.Contains("Trigger"))
                            throw new Exception();
                        trigger = Animator.StringToHash("Trigger");
                    }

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
                Debug.LogError($"Incorrect SpiderObstacle: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}