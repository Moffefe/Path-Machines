using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class SwitchObstacle : MonoBehaviour
    {
        public void OnSwitch(SwitchController switchController)
        {
            if (switchController != this.switchController)
                return;

            animator.SetTrigger(onSwitch);
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private Animator         animator;
        [SerializeField] private SwitchController switchController;

        [SerializeField] [HideInInspector] private int idle;
        [SerializeField] [HideInInspector] private int onSwitch;



        void OnEnable()
        {
            SwitchController.OnSwitch += OnSwitch;
            animator.SetTrigger(idle);
        }

        void OnDisable()
        {
            SwitchController.OnSwitch -= OnSwitch;
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (animator == null ||
                    switchController == null)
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
                    if (stateNames.Any(element => element != "Idle" &&
                                                  element != "OnSwitch"))
                    {
                        throw new Exception();
                    }
                    if (!stateNames.Contains("Idle") ||
                        !stateNames.Contains("OnSwitch"))
                    {
                        throw new Exception();
                    }
                    idle     = Animator.StringToHash("Idle");
                    onSwitch = Animator.StringToHash("OnSwitch");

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
                        transition.duration            = 0.07f;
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
                Debug.LogError($"Incorrect SwitchObstacle: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}