using Lean.Pool;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class EnemyAvatarController : MonoBehaviour
    {
        public Transform Pivot
        {
            get;
            private set;
        }



        public void Idle()
        {
            if (idle == -1)
                return;

            animator.SetTrigger(idle);
            if (idleBreaks.Count > 0)
                StartCoroutine("IdleCoroutine");
        }

        public void WakeUp()
        {
            if (wakeUp == -1)
                return;

            StopCoroutine("IdleCoroutine");
            animator.SetTrigger(wakeUp);
        }

        public void Walk()
        {
            if (walk == -1)
                return;

            StopCoroutine("IdleCoroutine");
            animator.SetTrigger(walk);
        }

        public void Turn()
        {
            if (turn == -1)
                return;

            StopCoroutine("IdleCoroutine");
            animator.SetTrigger(turn);
        }

        public void Assault()
        {
            if (assault == -1)
                return;

            StopCoroutine("IdleCoroutine");
            if (preAssault != -1)
                animator.SetTrigger(preAssault);
            else
                animator.SetTrigger(assault);
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] [HideInInspector] private Animator  animator;
        [SerializeField] [HideInInspector] private int       idle;
        [SerializeField] [HideInInspector] private List<int> idleBreaks;
        [SerializeField] [HideInInspector] private int       wakeUp;
        [SerializeField] [HideInInspector] private int       walk;
        [SerializeField] [HideInInspector] private int       turn;
        [SerializeField] [HideInInspector] private int       preAssault;
        [SerializeField] [HideInInspector] private int       assault;



        void Awake()
        {
            Pivot = transform.GetChild(0);
        }

        private IEnumerator IdleCoroutine()
        {
            yield return new WaitForSeconds(Random.Range(0f, 10f));
            animator.SetTrigger(idleBreaks[Random.Range(0, idleBreaks.Count)]);

            while (true)
            {
                yield return new WaitForSeconds(Random.Range(7f, 15f));
                animator.SetTrigger(idleBreaks[Random.Range(0, idleBreaks.Count)]);
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            if (root != toValidate)
                return;

            void ResetTransform(Transform transform)
            {
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
                transform.localScale    = Vector3.one;
            }
            void CheckChildCount(Transform transform, int count)
            {
                if (transform.childCount != count)
                    Debug.LogError($"Incorrect EnemyAvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
            ResetTransform(transform);
            CheckChildCount(transform, 1);
            Transform pivot = transform.Find("Pivot");
            ResetTransform(pivot);
            CheckChildCount(pivot, 1);
            Transform visual = pivot.Find("Visual");
            ResetTransform(visual);

            var attackBoxes = GetComponentsInChildren<AttackBox>();
            if (attackBoxes.Length == 0 || attackBoxes.Any(element => element.transform.parent != visual))
                Debug.LogError($"Incorrect AttackBox in enemy: {ToolBox.GetChildPath(root, toValidate, true)}");

            if (GetComponentsInChildren<Animator>().Length > 1)
                Debug.LogError($"Multiple animators in enemy: {ToolBox.GetChildPath(root, toValidate, true)}");

            var meshRenderers = visual.GetComponentsInChildren<MeshRenderer>();
            foreach (var meshRenderer in meshRenderers)
            {
                Component[] components = meshRenderer.GetComponents<Component>();
                foreach (var component in components)
                {
                    if (component is Transform    ||
                        component is MeshFilter   ||
                        component is MeshRenderer ||
                        component is ShakeAnimator)
                        continue;

                    Debug.LogWarning($"Mesh gameobject with unwanted component: {ToolBox.GetChildPath(root, toValidate, true)}");
                }
            }

            animator   = GetComponentInChildren<Animator>();
            idle       = -1;
            idleBreaks = new List<int>();
            wakeUp     = -1;
            walk       = -1;
            turn       = -1;
            preAssault = -1;
            assault    = -1;
            if (animator != null)
            {
                this.animator.avatar          = null;
                this.animator.applyRootMotion = false;
                this.animator.updateMode      = AnimatorUpdateMode.Normal;
                this.animator.cullingMode     = AnimatorCullingMode.CullUpdateTransforms;

                var animator = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(GetComponentInChildren<Animator>().runtimeAnimatorController));
                if (animator.layers.Length != 1)
                    Debug.LogError($"Incorrect layer count in EnemyAvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");

                List<string> stateNames = animator.layers[0].stateMachine.states.Select(element => element.state.name).ToList();

                if (stateNames.Any(element => !element.Contains("Idle") &&
                                              element != "WakeUp"       &&
                                              element != "Walk"         &&
                                              element != "Turn"         &&
                                              element != "PreAssault"   &&
                                              element != "Assault"))
                {
                    Debug.LogError($"Forbidden state in EnemyAvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");
                }

                if (!stateNames.Contains("Idle"))
                    Debug.LogError($"Missing Idle state in EnemyAvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");
                idle = Animator.StringToHash("Idle");

                idleBreaks.AddRange(stateNames.Where(element => element.Contains("Idle") && element != "Idle")
                                              .Select(element => Animator.StringToHash(element)));

                if (stateNames.Contains("WakeUp"))
                    wakeUp = Animator.StringToHash("WakeUp");

                if (stateNames.Contains("Walk"))
                    walk = Animator.StringToHash("Walk");

                if (stateNames.Contains("Turn"))
                    turn = Animator.StringToHash("Turn");

                if (stateNames.Contains("PreAssault"))
                    preAssault = Animator.StringToHash("PreAssault");

                if (stateNames.Contains("Assault"))
                    assault = Animator.StringToHash("Assault");

                foreach (var state in animator.layers[0].stateMachine.states)
                {
                    if (animator.parameters.FirstOrDefault(element => element.name == state.state.name) == null)
                        Debug.LogError($"Missing parameter for state {state.state.name} in EnemyAvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");

                    if (state.state.motion == null || state.state.motion.name != state.state.name)
                        Debug.LogError($"Incorrect motion in state {state.state.name} in EnemyAvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");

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

                foreach (var state in animator.layers[0].stateMachine.states)
                {
                    void CheckTransition(string destination)
                    {
                        if (state.state.transitions.Length != 1)
                            Debug.LogError($"Incorrect animator in EnemyAvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");

                        foreach (var transition in state.state.transitions)
                        {
                            if (transition.destinationState.name != destination)
                                Debug.LogError($"Incorrect animator in EnemyAvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");

                            transition.solo               = false;
                            transition.mute               = false;
                            transition.hasExitTime        = true;
                            transition.exitTime           = 1f;
                            transition.hasFixedDuration   = true;
                            transition.duration           = 0.2f;
                            transition.offset             = 0f;
                            transition.interruptionSource = UnityEditor.Animations.TransitionInterruptionSource.None;

                            var conditions = transition.conditions;
                            foreach (var condition in conditions)
                                transition.RemoveCondition(condition);
                        }
                    }

                    if (state.state.name == "WakeUp")
                        CheckTransition("Walk");
                    if (idleBreaks.Contains(Animator.StringToHash(state.state.name)))
                        CheckTransition("Idle");
                    if (state.state.name == "PreAssault")
                        CheckTransition("Assault");
                    if (state.state.name == "Assault" && state.state.transitions.Length != 0)
                        CheckTransition("Idle");
                }

                foreach (var transition in animator.layers[0].stateMachine.anyStateTransitions)
                {
                    float GetDuration()
                    {
                        string name = transition.destinationState.name;
                        if (name == "Assault" ||
                            name == "PreAssault")
                        {
                            return 0.1f;
                        }

                        return 0.2f;
                    }



                    transition.solo                = false;
                    transition.mute                = false;
                    transition.hasExitTime         = false;
                    transition.exitTime            = 1f;
                    transition.hasFixedDuration    = true;
                    transition.duration            = GetDuration();
                    transition.offset              = 0f;
                    transition.interruptionSource  = UnityEditor.Animations.TransitionInterruptionSource.None;
                    transition.canTransitionToSelf = true;

                    if (transition.conditions.Length != 1 || transition.conditions[0].parameter != transition.destinationState.name)
                        Debug.LogError($"Incorrect transition Any -> {transition.destinationState.name} in EnemyAvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");
                }

                ToolBox.ResetAnimatorParameters(animator);
            }
        }
#endif
    }
}