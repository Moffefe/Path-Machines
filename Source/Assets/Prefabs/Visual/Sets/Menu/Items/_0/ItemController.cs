using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class ItemController : MonoBehaviour
    {
        public int MAH => mah;
        public bool LogConsumed => logConsumed;

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Tooltip("Shared Presentation contract.")][SerializeField] private PresentationSO presentationSO;
        [Tooltip("Shared CameraState contract.")][SerializeField] private CameraStateSO cameraSO;
        [Tooltip("Shared RunSession contract.")][SerializeField] private RunSessionSO runSessionSO;
        [Tooltip("Shared GameSettings contract.")][SerializeField] private GameSettingsSO gameSettingsSO;
        [Tooltip("Shared AccountState contract.")][SerializeField] private AccountStateSO accountSO;
        private enum Effect
        {
            None,
            Heal,
            Immune,
            SpeedUp,
            SlowDown
        }




        [SerializeField] private int                            mah;
        [SerializeField] private Effect                         effect;
        [SerializeField] private string[]                       extraData;
        [SerializeField] private FloatingScorePanel.ScorePreset scorePreset;
        [SerializeField] private bool                           vibrateOnCollect;
        [SerializeField] private bool                           logConsumed;

        [SerializeField] [HideInInspector] private Animator    animator;
        [SerializeField] [HideInInspector] private int         idle;
        [SerializeField] [HideInInspector] private int         collect;
        [SerializeField] [HideInInspector] private AudioSource audioSource;

        private bool consumed;



        void OnEnable()
        {
            consumed = false;
            animator.Play(idle, 0, UnityEngine.Random.Range(0f, 1f));
        }

        void OnTriggerEnter(Collider other)
        {
            var playerController = other.GetComponentInParent<PlayerController>();
            if (playerController == null || consumed)
                return;

            consumed = true;

            animator.SetTrigger(collect);
            audioSource.Play();
            AddEnergy();
            if (scorePreset != null && scorePreset.sprite)
                presentationSO.ShowItemScore(scorePreset, ToolBox.WorldPosToScreen(cameraSO, transform.position));
            if (vibrateOnCollect && !gameSettingsSO.BatterySave)
                ToolBox.GamepadRumble(0.2f, 0.2f, 0.5f);

            switch (effect)
            {
                case Effect.Heal:
                {
                    float heal = float.Parse(extraData[0]);
                    playerController.Heal(gameObject, heal);
                    break;
                }
                case Effect.Immune:
                {
                    float duration = float.Parse(extraData[0]);
                    playerController.Immune(duration);
                    break;
                }
                case Effect.SpeedUp:
                {
                    float speed    = float.Parse(extraData[0]);
                    float duration = float.Parse(extraData[1]);
                    playerController.SpeedUp(speed, duration);
                    break;
                }
                case Effect.SlowDown:
                {
                    float speed    = float.Parse(extraData[0]);
                    float duration = float.Parse(extraData[1]);
                    playerController.SlowDown(speed, duration);
                    break;
                }
            }

            runSessionSO.RecordItem(name, mah, logConsumed);
        }

        private void AddEnergy()
        {
            if (mah < 0)
                accountSO.RemoveMAH(-mah);
            else
                accountSO.AddMAH(mah);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            if (root != toValidate)
                return;

            try
            {
                switch (effect)
                {
                    case Effect.None:
                    {
                        if (extraData.Length != 0)
                            throw new Exception();
                        break;
                    }

                    case Effect.Heal:
                    case Effect.Immune:
                    {
                        if (extraData.Length != 1)
                            throw new Exception();

                        int value = int.Parse(extraData[0]);
                        if (value < 1)
                            throw new Exception();

                        break;
                    }

                    case Effect.SpeedUp:
                    case Effect.SlowDown:
                    {
                        if (extraData.Length != 2)
                            throw new Exception();

                        int value_0 = int.Parse(extraData[0]);
                        int value_1 = int.Parse(extraData[1]);
                        if (value_0 < 1 || value_1 < 1)
                            throw new Exception();

                        break;
                    }
                }

                var collider            = GetComponent<Collider>();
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
                    this.animator                 = GetComponentInChildren<Animator>();
                    this.animator.avatar          = null;
                    this.animator.applyRootMotion = false;
                    this.animator.updateMode      = AnimatorUpdateMode.Normal;
                    this.animator.cullingMode     = AnimatorCullingMode.CullUpdateTransforms;

                    var animator = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(this.animator.runtimeAnimatorController));
                    if (animator.layers.Length != 1)
                        throw new Exception();

                    List<string> stateNames = animator.layers[0].stateMachine.states.Select(element => element.state.name).ToList();
                    if (stateNames.Any(element => element != "Idle" && element != "Collect"))
                        throw new Exception();
                    if (!stateNames.Contains("Idle") || !stateNames.Contains("Collect"))
                        throw new Exception();
                    idle    = Animator.StringToHash("Idle");
                    collect = Animator.StringToHash("Collect");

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
                        transition.duration            = 0.1f;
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
                Debug.LogError($"Incorrect ItemController: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}
