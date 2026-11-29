using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class SwitchController : MonoBehaviour
    {
        public static event Action<SwitchController> OnSwitch;

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] [HideInInspector] private Animator animator;
        [SerializeField] [HideInInspector] private int      off;
        [SerializeField] [HideInInspector] private int      on;

        [SerializeField] [HideInInspector] private AudioSource audioSource;

        private bool triggered;



        void OnEnable()
        {
            triggered = false;
            animator.SetTrigger(off);
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null || triggered)
                return;

            triggered = true;

            animator.SetTrigger(on);
            audioSource.Play();

            OnSwitch?.Invoke(this);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            if (root != toValidate)
                return;

            try
            {
                var collider = GetComponent<Collider>();
                collider.isTrigger      = true;
                collider.sharedMaterial = null;

                void SetAudioSource(AudioSource audioSource)
                {
                    audioSource.mute                  = false;
                    audioSource.bypassEffects         = false;
                    audioSource.bypassListenerEffects = false;
                    audioSource.bypassReverbZones     = false;
                    audioSource.playOnAwake           = false;
                    audioSource.loop                  = false;
                    audioSource.priority              = 128;
                    audioSource.volume                = 1f;
                    audioSource.pitch                 = 1f;
                    audioSource.panStereo             = 0f;
                    audioSource.spatialBlend          = 0f;
                    audioSource.reverbZoneMix         = 1f;
                }
                audioSource = GetComponent<AudioSource>();
                SetAudioSource(audioSource);

                {
                    this.animator = GetComponentInChildren<Animator>();
                    this.animator.avatar          = null;
                    this.animator.applyRootMotion = false;
                    this.animator.updateMode      = AnimatorUpdateMode.Normal;
                    this.animator.cullingMode     = AnimatorCullingMode.CullUpdateTransforms;

                    var animator = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(this.animator.runtimeAnimatorController));
                    if (animator.layers.Length != 1)
                        throw new Exception();

                    List<string> stateNames = animator.layers[0].stateMachine.states.Select(element => element.state.name).ToList();
                    if (stateNames.Any(element => element != "Off" && element != "On"))
                        throw new Exception();
                    if (!stateNames.Contains("Off") || !stateNames.Contains("On"))
                        throw new Exception();

                    off = Animator.StringToHash("Off");
                    on  = Animator.StringToHash("On");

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
            catch
            {
                Debug.LogError($"Incorrect SwitchController: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}