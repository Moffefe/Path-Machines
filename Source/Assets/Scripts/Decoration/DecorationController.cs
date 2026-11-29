using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class DecorationController : MonoBehaviour
    {
        public void Idle()
        {
            if (idle == -1)
                return;

            animator.SetTrigger(idle);
        }

        public void WakeUp()
        {
            if (wakeUp == -1)
                return;

            animator.SetTrigger(wakeUp);
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        [SerializeField] [HideInInspector] private Animator  animator;
        [SerializeField] [HideInInspector] private int       idle;
        [SerializeField] [HideInInspector] private int       wakeUp;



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
                    Debug.LogError($"Incorrect DecorationController: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
            ResetTransform(transform);
            CheckChildCount(transform, 1);
            Transform pivot = transform.Find("Pivot");
            ResetTransform(pivot);
            CheckChildCount(pivot, 1);
            Transform visual = pivot.Find("Visual");
            ResetTransform(visual);

            if (GetComponentsInChildren<Animator>().Where(element => element.GetComponentInParent<EnemyAvatarController>() == null).Count() > 1)
                Debug.LogError($"Multiple animators in decoration: {ToolBox.GetChildPath(root, toValidate, true)}");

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

            animator = GetComponentInChildren<Animator>();
            idle     = -1;
            wakeUp   = -1;
            if (animator != null)
            {
                this.animator.avatar          = null;
                this.animator.applyRootMotion = false;
                this.animator.updateMode      = AnimatorUpdateMode.Normal;
                this.animator.cullingMode     = AnimatorCullingMode.AlwaysAnimate;

                var animator = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(GetComponentInChildren<Animator>().runtimeAnimatorController));
                if (animator.layers.Length != 1)
                    Debug.LogError($"Incorrect layer count in DecorationController: {ToolBox.GetChildPath(root, toValidate, true)}");

                List<string> stateNames = animator.layers[0].stateMachine.states.Select(element => element.state.name).ToList();

                if (stateNames.Any(element => !element.Contains("Idle") &&
                                              element != "WakeUp"))
                {
                    Debug.LogError($"Forbidden state in DecorationController: {ToolBox.GetChildPath(root, toValidate, true)}");
                }

                if (!stateNames.Contains("Idle"))
                    Debug.LogError($"Missing Idle state in DecorationController: {ToolBox.GetChildPath(root, toValidate, true)}");
                idle = Animator.StringToHash("Idle");

                if (stateNames.Contains("WakeUp"))
                    wakeUp = Animator.StringToHash("WakeUp");

                foreach (var state in animator.layers[0].stateMachine.states)
                {
                    if (animator.parameters.FirstOrDefault(element => element.name == state.state.name) == null)
                        Debug.LogError($"Missing parameter for state {state.state.name} in DecorationController: {ToolBox.GetChildPath(root, toValidate, true)}");

                    if (state.state.motion == null || state.state.motion.name != state.state.name)
                        Debug.LogError($"Incorrect motion in state {state.state.name} in DecorationController: {ToolBox.GetChildPath(root, toValidate, true)}");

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
                        Debug.LogError($"Incorrect transition Any -> {transition.destinationState.name} in DecorationController: {ToolBox.GetChildPath(root, toValidate, true)}");
                }

                ToolBox.ResetAnimatorParameters(animator);
            }
        }
#endif
    }
}