using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Audio;



namespace CrazePath
{
    public class SoundController : MonoBehaviour
    {
        [Tooltip("Shared Presentation contract.")][SerializeField] private PresentationSO presentationSO;
        private void OnEnable() => presentationSO.playSound.OnRaised += OnSoundRequested;
        private void OnDisable() => presentationSO.playSound.OnRaised -= OnSoundRequested;

        private void OnSoundRequested(SoundCueRequest request)
        {
            switch (request.cue)
            {
                case SoundCue.ButtonDown: ButtonDown(); break;
                case SoundCue.ButtonUp: ButtonUp(); break;
                case SoundCue.ButtonDownInactive: ButtonDownInactive(); break;
                case SoundCue.ButtonUpBack: ButtonUpBack(); break;
                case SoundCue.ButtonUpON: ButtonUpON(); break;
                case SoundCue.ButtonUpOFF: ButtonUpOFF(); break;
                case SoundCue.ButtonUpMinus: ButtonUpMinus(); break;
                case SoundCue.ButtonUpPlus: ButtonUpPlus(); break;
                case SoundCue.ButtonDownScrollRect: ButtonDownScrollRect(); break;
                case SoundCue.CoinTick: CoinTick(request.pitch); break;
                case SoundCue.BuyRobot_0: BuyRobot_0(); break;
                case SoundCue.BuyRobot_1: BuyRobot_1(); break;
                case SoundCue.BuyUpgrade: BuyUpgrade(); break;
                case SoundCue.ConfettiBlast: ConfettiBlast(); break;
                case SoundCue.ChallengeComplete: ChallengeComplete(); break;
                case SoundCue.GameOver: GameOver(); break;
                case SoundCue.PanelOpen: PanelOpen(); break;
                case SoundCue.RobotSelect: RobotSelect(); break;
                case SoundCue.PauseIn: PauseIn(); break;
                case SoundCue.UnlockSteam: buyRobot_0.PlayOneShot(unlockSteam, .7f); break;
            }
        }

        #region Button
        public void ButtonDown()
        {
            buttonDown.Play();
        }

        public void ButtonUp()
        {
            buttonUp.Play();
        }

        public void ButtonDownInactive()
        {
            buttonDownInactive.Play();
        }

        public void ButtonUpBack()
        {
            buttonUpBack.Play();
        }

        public void ButtonUpON()
        {
            buttonUpON.Play();
        }

        public void ButtonUpOFF()
        {
            buttonUpOFF.Play();
        }

        public void ButtonUpMinus()
        {
            buttonUpMinus.Play();
        }

        public void ButtonUpPlus()
        {
            buttonUpPlus.Play();
        }

        public void ButtonDownScrollRect()
        {
            buttonDownScrollRect.Play();
        }
        #endregion

        #region Rewards
        public void CoinTick(float pitch = 1f)
        {
            coinTick.pitch = pitch;
            coinTick.Play();
        }

        public void BuyRobot_0()
        {
            buyRobot_0.Play();
        }

        public void BuyRobot_1()
        {
            buyRobot_1.Play();
        }

        public void BuyUpgrade()
        {
            buyUpgrade.Play();
        }

        public void ConfettiBlast()
        {
            confettiBlast.Play();
        }

        public void ChallengeComplete()
        {
            challengeComplete.Play();
        }
        #endregion

        #region Failures
        public void GameOver()
        {
            gameOver.Play();
        }
        #endregion

        #region Other
        public void PanelOpen()
        {
            panelOpen.Play();
        }

        public void RobotSelect()
        {
            robotSelect.Play();
        }

        public void PauseIn()
        {
            pauseIn.Play();
        }
        #endregion





        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private AudioMixer  mixer;
        [SerializeField] private AudioSource buttonDown;
        [SerializeField] private AudioSource buttonUp;
        [SerializeField] private AudioSource buttonDownInactive;
        [SerializeField] private AudioSource buttonUpBack;
        [SerializeField] private AudioSource buttonUpON;
        [SerializeField] private AudioSource buttonUpOFF;
        [SerializeField] private AudioSource buttonUpMinus;
        [SerializeField] private AudioSource buttonUpPlus;
        [SerializeField] private AudioSource buttonDownScrollRect;

        [SerializeField] private AudioSource coinTick;
        [SerializeField] private AudioSource buyRobot_0;
        [SerializeField] private AudioSource buyRobot_1;
        [Tooltip("Single pressure release from the preview plinth valves.")][SerializeField] private AudioClip unlockSteam;
        [SerializeField] private AudioSource buyUpgrade;
        [SerializeField] private AudioSource confettiBlast;
        [SerializeField] private AudioSource challengeComplete;

        [SerializeField] private AudioSource gameOver;

        [SerializeField] private AudioSource panelOpen;
        [SerializeField] private AudioSource robotSelect;
        [SerializeField] private AudioSource pauseIn;



        private void Awake()
        {
            presentationSO.sfxMuted.SetValueWithoutNotify(false);
            buttonDown.ignoreListenerPause           = true;
            buttonUp.ignoreListenerPause             = true;
            buttonDownInactive.ignoreListenerPause   = true;
            buttonUpBack.ignoreListenerPause         = true;
            buttonUpON.ignoreListenerPause           = true;
            buttonUpOFF.ignoreListenerPause          = true;
            buttonUpMinus.ignoreListenerPause        = true;
            buttonUpPlus.ignoreListenerPause         = true;
            buttonDownScrollRect.ignoreListenerPause = true;
            pauseIn.ignoreListenerPause              = true;
            buyRobot_0.ignoreListenerPause           = true;

            DontDestroyOnLoad(gameObject);
        }





#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (unlockSteam == null || mixer == null                 ||
                    !mixer.GetFloat("MusicVolume", out _)                ||
                    !mixer.GetFloat("SFXVolume",   out _)                ||
                    mixer.FindMatchingGroups("Master/Music").Length != 1 ||
                    mixer.FindMatchingGroups("Master/SFX").Length   != 1)
                {
                    throw new Exception();
                }

                mixer.updateMode = AudioMixerUpdateMode.UnscaledTime;

                {
                    List<AudioSource> audioSources = new List<AudioSource>();
                    var properties = GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Instance);
                    foreach (var property in properties)
                    {
                        if (property.GetValue(this) as AudioSource != null)
                            audioSources.Add(property.GetValue(this) as AudioSource);
                    }

                    if (audioSources.Distinct().Count() != audioSources.Count ||
                        audioSources.Select(element => element.clip).Any(element => element == null))
                    {
                        throw new Exception();
                    }

                    void SetAudioSource(AudioSource audioSource)
                    {
                        audioSource.mute                  = false;
                        audioSource.bypassEffects         = false;
                        audioSource.bypassListenerEffects = false;
                        audioSource.bypassReverbZones     = false;
                        audioSource.playOnAwake           = false;
                        audioSource.loop                  = false;
                        audioSource.priority              = 64;
                        audioSource.volume                = 1f;
                        audioSource.pitch                 = 1f;
                        audioSource.panStereo             = 0f;
                        audioSource.spatialBlend          = 0f;
                        audioSource.reverbZoneMix         = 1f;
                    }
                    audioSources.ForEach(element => SetAudioSource(element));
                }
            }
            catch (Exception e)
            {
                var st    = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line  = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect SoundController: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}
