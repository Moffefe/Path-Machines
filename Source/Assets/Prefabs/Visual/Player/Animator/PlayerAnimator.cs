using System;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class PlayerAnimator : MonoBehaviour
    {

        public AvatarController AvatarController
        {
            get;
            private set;
        }



        public void Begin()
        {
            AvatarController = GetComponentInChildren<AvatarController>();
            jumpController.Begin();
        }

        public void End()
        {
            jumpController.End();
        }

        public void Jump()
        {
            int current = animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
            if (IsInTransition() || (current != idle && !IsBreakableState(current)))
            {
                jumpPending = false;
                return;
            }
            if (IsBreakableState(current))
                animator.SetTrigger(idle);

            if (jumpController.IsJumping)
            {
                if (jumpController.JumpTimeNormalized >= 0.7f)
                {
                    jumpController.Revert(true);
                    jumpPending = true;
                }
            }
            else
            {
                if (jumpController.IsGrounded)
                {
                    jumpController.Jump();
                    jumpPending = false;
                    AvatarController.DustTrails(false, jumpController.JumpDuration);
                    PlayClip(audioSource_0, clipJump);

                    runSessionSO.RecordJump();
                }
            }
        }

        public void Recover()
        {
            animator.SetTrigger(recover);
            PlayClip(audioSource_1, clipRecover);
        }

        public void WallHit(float angle)
        {
            jumpController.Revert();

            if (angle < -10f)
                animator.SetTrigger(wallLeft_0);
            else if (angle < 10)
                animator.SetTrigger(wall_0);
            else
                animator.SetTrigger(wallRight_0);

            wallHitParticle.Play();
            PlayClip(audioSource_1, clipWallHit);
        }

        public void MineExplosion()
        {
            jumpController.Revert();

            switch (ToolBox.GetRandomWeightedIndex(mineExplosionWeights))
            {
                case 0:
                    animator.SetTrigger(mine_0);
                    break;

                case 1:
                    animator.SetTrigger(mine_1);
                    break;
            }
        }

        public void Fall()
        {
            jumpController.Revert();

            switch (ToolBox.GetRandomWeightedIndex(fallWeights))
            {
                case 0:
                    animator.SetTrigger(fall_0);
                    break;

                case 1:
                    animator.SetTrigger(fall_1);
                    break;
            }

            PlayClip(audioSource_1, clipFall);
        }

        public void Catapult()
        {
            jumpController.Revert();
            animator.SetTrigger(catapult_0);
            PlayClip(audioSource_1, clipCatapult);
        }

        public void DefaultHit()
        {
            jumpController.Revert();
            animator.SetTrigger(defaultHit);
        }

        public void Crush()
        {
            jumpController.Revert();
            animator.SetTrigger(crush_0);
            crushParticle.Play();
            PlayClip(audioSource_1, clipCrush);
        }

        public void Spark_0()
        {
            jumpController.Revert();
            animator.SetTrigger(defaultHit);

            spark_0_Particle.transform.SetParent(null);
            spark_0_Particle.transform.position = transform.position + Vector3.up;
            spark_0_Particle.Play();

            PlayClip(audioSource_1, clipSpark_0);
        }

        public void Spark_1()
        {
            jumpController.Revert();
            animator.SetTrigger(defaultHit);

            spark_1_Particle.transform.SetParent(null);
            spark_1_Particle.transform.position = transform.position + Vector3.up * 1.6f;
            spark_1_Particle.Play();

            PlayClip(audioSource_1, clipSpark_1);
        }

        public void ElectricShock()
        {
            jumpController.Revert();
            animator.SetTrigger(defaultHit);

            electricShockParticles[0].transform.SetParent(null);
            electricShockParticles[0].transform.position = transform.position + Vector3.up;
            electricShockParticles[0].Play();
            electricShockParticles[1].Play();

            PlayClip(audioSource_1, clipElectricShock);
        }

        public void Hit(Vector3 collisionPoint)
        {
            jumpController.Revert();
            pivot.LookAt(collisionPoint);
            pivot.localRotation = Quaternion.Euler(0f, pivot.localEulerAngles.y, pivot.localEulerAngles.z);
            animator.SetTrigger(hit_0);
            hitParticle.Play();
            PlayClip(audioSource_1, clipHit);
        }

        public void Hole()
        {
            jumpController.Revert();
            animator.SetTrigger(hole_0);
            PlayClip(audioSource_1, clipHole);
        }

        public void WaterRiver_0()
        {
            jumpController.Revert();
            animator.SetTrigger(waterRiver_0);

            waterRiver_0_Particle.transform.SetParent(null);
            waterRiver_0_Particle.transform.position = transform.position + pivot.TransformVector(new Vector3(0f, -1f, 3f));
            PlayParticle(waterRiver_0_Particle, 0.4f);

            PlayClip(audioSource_1, clipWaterRiver_0, 0.4f);
        }

        ////////////////////////////Item Effects////////////////
        public void Heal()
        {
            healParticle.Play();
            PlayClip(audioSource_2, clipHeal);
        }

        public void SpeedUp(bool toggle, Vector3 forward)
        {
            if (toggle)
            {
                speedUpParticles[1].transform.rotation = Quaternion.LookRotation(forward);
                speedUpParticles[1].transform.Rotate(new Vector3(-90f, 0f, 0f), Space.Self);

                speedUpParticles[0].Play();
                speedUpParticles[1].Play();

                PlayClip(audioSource_2, clipSpeedUp_in);
            }
            else
            {
                speedUpParticles[0].Stop();
                speedUpParticles[1].Stop();

                PlayClip(audioSource_2, clipSpeedUp_out);
            }
        }

        public void SlowDown(bool toggle)
        {
            if (toggle)
            {
                slowDownParticle.Play();
                PlayClip(audioSource_2, clipSlowDown_in);
            }
            else
            {
                slowDownParticle.Stop();
                PlayClip(audioSource_2, clipSlowDown_out);
            }
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        #region Particle
        [Tooltip("Shared RunSession contract.")][SerializeField] private RunSessionSO runSessionSO;
        [Header("Particle")]
        [SerializeField] private Transform        particleParent;
        [SerializeField] private ParticleSystem   wallHitParticle;
        [SerializeField] private ParticleSystem   crushParticle;
        [SerializeField] private ParticleSystem   spark_0_Particle;
        [SerializeField] private ParticleSystem   spark_1_Particle;
        [SerializeField] private ParticleSystem[] electricShockParticles;
        [SerializeField] private ParticleSystem   hitParticle;
        [SerializeField] private ParticleSystem   waterRiver_0_Particle;

        [SerializeField] private ParticleSystem   healParticle;
        [SerializeField] private ParticleSystem[] speedUpParticles;
        [SerializeField] private ParticleSystem   slowDownParticle;
        #endregion

        #region Audio
        [Header("Audio")]
        [SerializeField] private AudioSource audioSource_0;
        [SerializeField] private AudioSource audioSource_1;
        [SerializeField] private AudioSource audioSource_2;

        [SerializeField] private AudioClip clipJump;
        
        [SerializeField] private AudioClip clipRecover;
        
        [SerializeField] private AudioClip clipWallHit;
        [SerializeField] private AudioClip clipFall;
        [SerializeField] private AudioClip clipCatapult;
        [SerializeField] private AudioClip clipCrush;
        [SerializeField] private AudioClip clipSpark_0;
        [SerializeField] private AudioClip clipSpark_1;
        [SerializeField] private AudioClip clipElectricShock;
        [SerializeField] private AudioClip clipHit;
        [SerializeField] private AudioClip clipHole;
        [SerializeField] private AudioClip clipWaterRiver_0;
        
        [SerializeField] private AudioClip clipHeal;
        [SerializeField] private AudioClip clipSpeedUp_in;
        [SerializeField] private AudioClip clipSpeedUp_out;
        [SerializeField] private AudioClip clipSlowDown_in;
        [SerializeField] private AudioClip clipSlowDown_out;
        #endregion

        private JumpController jumpController;
        private bool           jumpPending;
        private Transform      pivot;

        private Animator animator;
        private int      idle;
        private int      recover;
        private int      wall_0;
        private int      wallLeft_0;
        private int      wallRight_0;
        private int      mine_0;
        private int      mine_1;
        private int      fall_0;
        private int      fall_1;
        private int      catapult_0;
        private int      defaultHit;
        private int      crush_0;
        private int      hit_0;
        private int      hole_0;
        private int      waterRiver_0;

        private float[] mineExplosionWeights;
        private float[] fallWeights;



        void Awake()
        {
            jumpController = GetComponentInChildren<JumpController>();
            pivot          = transform.Find("Pivot");

            animator     = GetComponentInChildren<Animator>();
            idle         = Animator.StringToHash("Idle");
            recover      = Animator.StringToHash("Recover");
            wall_0       = Animator.StringToHash("Wall_0");
            wallLeft_0   = Animator.StringToHash("WallLeft_0");
            wallRight_0  = Animator.StringToHash("WallRight_0");
            mine_0       = Animator.StringToHash("Mine_0");
            mine_1       = Animator.StringToHash("Mine_1");
            fall_0       = Animator.StringToHash("Fall_0");
            fall_1       = Animator.StringToHash("Fall_1");
            catapult_0   = Animator.StringToHash("Catapult_0");
            defaultHit   = Animator.StringToHash("DefaultHit");
            crush_0      = Animator.StringToHash("Crush_0");
            hit_0        = Animator.StringToHash("Hit_0");
            hole_0       = Animator.StringToHash("Hole_0");
            waterRiver_0 = Animator.StringToHash("WaterRiver_0");

            mineExplosionWeights = new float[] { 1f, 1f };
            fallWeights          = new float[] { 1f, 1f };
        }

        void Update()
        {
            if (jumpPending && !jumpController.IsJumping)
                Jump();

            particleParent.localPosition = jumpController.transform.localPosition;
        }

        private bool IsBreakableState(int id)
        {
            return id == mine_0 || id == mine_1 || id == defaultHit;
        }

        private bool IsInTransition()
        {
            if (animator.IsInTransition(0))
                return true;

            foreach (var parameter in animator.parameters)
            {
                if (animator.GetBool(parameter.nameHash))
                    return true;
            }

            return false;
        }

        private void PlayClip(AudioSource audioSource, AudioClip audioClip, float delay = 0f)
        {
            audioSource.Stop();
            audioSource.clip = audioClip;
            audioSource.PlayDelayed(delay);
        }

        private void PlayParticle(ParticleSystem particleSystem, float delay = 0f)
        {
            foreach (var child in particleSystem.GetComponentsInChildren<ParticleSystem>())
            {
                var main = child.main;
                main.startDelay = delay;
            }
            particleSystem.Play();
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            if (particleParent                == null                  ||
                wallHitParticle               == null                  ||
                crushParticle                 == null                  ||
                spark_0_Particle              == null                  ||
                spark_1_Particle              == null                  ||
                electricShockParticles.Length != 2                     ||
                electricShockParticles.Any(element => element == null) ||
                hitParticle                   == null                  ||
                waterRiver_0_Particle         == null                  ||
                healParticle                  == null                  ||
                speedUpParticles.Length       != 2                     ||
                speedUpParticles.Any(element => element == null)       ||
                slowDownParticle              == null)
            {
                Debug.LogError($"Incorrect PlayerAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }

            if (particleParent.localPosition != Vector3.zero                                        ||
                particleParent.localRotation != Quaternion.identity                                 ||
                particleParent.localScale    != Vector3.one                                         ||
                !wallHitParticle.transform.IsChildOf(particleParent)                                ||
                !crushParticle.transform.IsChildOf(particleParent)                                  ||
                !spark_0_Particle.transform.IsChildOf(particleParent)                               ||
                !spark_1_Particle.transform.IsChildOf(particleParent)                               ||
                electricShockParticles.Any(element => !element.transform.IsChildOf(particleParent)) ||
                !hitParticle.transform.IsChildOf(particleParent)                                    ||
                !waterRiver_0_Particle.transform.IsChildOf(particleParent)                          ||
                !healParticle.transform.IsChildOf(particleParent)                                   ||
                speedUpParticles.Any(element => !element.transform.IsChildOf(particleParent))       ||
                !slowDownParticle.transform.IsChildOf(particleParent))
            {
                Debug.LogError($"Incorrect PlayerAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }

            if (audioSource_0     == null ||
                audioSource_1     == null ||
                audioSource_2     == null ||
                clipJump          == null ||
                clipRecover       == null ||
                clipWallHit       == null ||
                clipFall          == null ||
                clipCatapult      == null ||
                clipCrush         == null ||
                clipSpark_0       == null ||
                clipSpark_1       == null ||
                clipElectricShock == null ||
                clipHit           == null ||
                clipHole          == null ||
                clipWaterRiver_0  == null ||
                clipHeal          == null ||
                clipSpeedUp_in    == null ||
                clipSpeedUp_out   == null ||
                clipSlowDown_in   == null ||
                clipSlowDown_out  == null)
            {
                Debug.LogError($"Incorrect PlayerAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }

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
            SetAudioSource(audioSource_0);
            SetAudioSource(audioSource_1);
            SetAudioSource(audioSource_2);

            {
                var animator = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(GetComponentInChildren<Animator>().runtimeAnimatorController));

                if (animator.layers.Length != 1)
                    Debug.LogError($"Incorrect layer count in PlayerAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");

                foreach (var state in animator.layers[0].stateMachine.states)
                {
                    if (animator.parameters.FirstOrDefault(element => element.name == state.state.name) == null)
                        Debug.LogError($"Missing parameter for state {state.state.name} in PlayerAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");

                    if (state.state.motion == null || state.state.motion.name != state.state.name)
                        Debug.LogError($"Incorrect motion in state {state.state.name} in PlayerAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");

                    state.state.speed                      = 1f;
                    state.state.speedParameterActive       = false;
                    state.state.timeParameterActive        = false;
                    state.state.mirror                     = false;
                    state.state.mirrorParameterActive      = false;
                    state.state.cycleOffset                = 0f;
                    state.state.cycleOffsetParameterActive = false;
                    state.state.iKOnFeet                   = false;
                    state.state.writeDefaultValues         = true;

                    foreach (var transition in state.state.transitions)
                    {
                        transition.solo = false;
                        transition.mute = false;

                        if (transition.destinationState.name == "Idle")
                        {
                            transition.hasExitTime        = true;
                            transition.exitTime           = 1f;
                            transition.hasFixedDuration   = true;
                            transition.duration           = 0f;
                            transition.offset             = 0f;
                            transition.interruptionSource = UnityEditor.Animations.TransitionInterruptionSource.None;

                            var conditions = transition.conditions;
                            foreach (var condition in conditions)
                                transition.RemoveCondition(condition);
                        }
                    }
                }

                foreach (var transition in animator.layers[0].stateMachine.anyStateTransitions)
                {
                    float GetDuration()
                    {
                        string name = transition.destinationState.name;
                        if (name == "Recover"           ||
                            name.StartsWith("Catapult") ||
                            name.StartsWith("Crush")    ||
                            name.StartsWith("Hit")      ||
                            name.StartsWith("Hole"))
                        {
                            return 0f;
                        }

                        if (name.StartsWith("Wall"))
                            return 0.07f;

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
                        Debug.LogError($"Incorrect transition Any -> {transition.destinationState.name} in PlayerAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
                }

                ToolBox.ResetAnimatorParameters(animator);
            }
        }
#endif
    }
}
