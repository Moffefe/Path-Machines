using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class AvatarRunSound : MonoBehaviour
    {
        [SerializeField] private float volumeOnStop;
        [SerializeField] private float volumeOnJump;
        [SerializeField] private float pitchOnStop;
        [SerializeField] private float pitchOnJump;

        private new Rigidbody    rigidbody;
        private PlayerController playerController;
        private JumpController   jumpController;
        private AudioSource      audioSource;
        private float            originalSpeed;



        void OnEnable()
        {
            rigidbody        = GetComponentInParent<Rigidbody>();
            playerController = GetComponentInParent<PlayerController>();
            jumpController   = GetComponentInParent<JumpController>();
            audioSource      = GetComponent<AudioSource>();
            originalSpeed    = playerController != null ? playerController.PathFollower.speed : -1f;

            if (playerController != null)
            {
                audioSource.volume = volumeOnStop;
                audioSource.pitch  = pitchOnStop;
                audioSource.Play();
            }
        }

        void LateUpdate()
        {
            if (rigidbody != null)
            {
                float speed    = rigidbody.velocity.magnitude;
                bool isJumping = jumpController.IsJumping && jumpController.JumpTimeNormalized < 0.8f;

                float volume = 1f;
                if (!playerController.DamageController.IsAlive())
                {
                    volume = 0f;
                }
                else
                {
                    if (speed <= 0.1f)
                    {
                        volume = volumeOnStop;
                    }
                    else if (isJumping)
                    {
                        volume = volumeOnJump;
                    }
                }
                audioSource.volume = Mathf.Lerp(audioSource.volume, volume, Time.deltaTime * 10f);

                float pitch;
                if (speed <= 0.1f)
                {
                    pitch = pitchOnStop;
                }
                else if (isJumping)
                {
                    pitch = pitchOnJump;
                }
                else
                {
                    if (speed > originalSpeed)
                        pitch = ToolBox.Map(originalSpeed, originalSpeed + 3f,          1f, 1.5f, speed);
                    else
                        pitch = ToolBox.Map(           0f,      originalSpeed, pitchOnStop,   1f, speed);
                }
                audioSource.pitch = Mathf.Lerp(audioSource.pitch, pitch, Time.deltaTime * 10f);
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                name = "RunSound";

                void SetAudioSource(AudioSource audioSource)
                {
                    audioSource.mute                  = false;
                    audioSource.bypassEffects         = false;
                    audioSource.bypassListenerEffects = false;
                    audioSource.bypassReverbZones     = false;
                    audioSource.playOnAwake           = false;
                    audioSource.loop                  = true;
                    audioSource.priority              = 128;
                    audioSource.volume                = 1f;
                    audioSource.pitch                 = 1f;
                    audioSource.panStereo             = 0f;
                    audioSource.spatialBlend          = 0f;
                    audioSource.reverbZoneMix         = 1f;
                }
                SetAudioSource(GetComponent<AudioSource>());

                void CheckRange(float value)
                {
                    if (value < 0f || value > 1f)
                        throw new Exception();
                }
                CheckRange(volumeOnStop);
                CheckRange(volumeOnJump);
                CheckRange(pitchOnStop);
                CheckRange(pitchOnJump);
            }
            catch (Exception e)
            {
                var st    = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line  = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect AvatarRunSound: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}