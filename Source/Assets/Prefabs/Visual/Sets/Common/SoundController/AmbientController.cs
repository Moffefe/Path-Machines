using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class AmbientController : Multiton<AmbientController>
    {
        [Serializable]
        public class Clip
        {
            public AudioClip clip;
            public bool      loop;
            public float     fadeIn;
            public float     fadeOut;
        }



        public List<Clip> Clips
        {
            get { return clips; }
        }
        public int CurrentIndex
        {
            get;
            private set;
        }



        public void Play(int index)
        {
            CurrentIndex = index;
            ToolBox.StartCoroutineHolder(gameObject, ref coroutine, PlayCoroutine());
        }

        public void Stop()
        {
            ToolBox.StartCoroutineHolder(gameObject, ref coroutine, StopCoroutine());
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        [SerializeField] private List<Clip>  clips;
        [SerializeField] private AudioSource source;

        private CoroutineHolder coroutine;



        protected override void Awake()
        {
            base.Awake();
            source.ignoreListenerPause = true;
            Stop();
        }

        private IEnumerator PlayCoroutine()
        {
            source.clip = clips[CurrentIndex].clip;

            bool start = true;
            while (true)
            {
                if (!clips[CurrentIndex].loop || start)
                {
                    start = false;

                    source.volume = 0f;
                    source.Play();
                    yield return Lerp.AudioSource_volume(source,
                                                         source.volume,
                                                         1f,
                                                         clips[CurrentIndex].fadeIn,
                                                         EasingFunction.Ease.Linear,
                                                         0f,
                                                         null,
                                                         false);
                }
                else
                {
                    source.volume = 1f;
                    source.Play();
                }

                if (clips[CurrentIndex].loop)
                    yield return new WaitUntil(() => !source.isPlaying);
                else
                    yield return new WaitUntil(() => source.time >= source.clip.length - clips[CurrentIndex].fadeOut);

                if (!clips[CurrentIndex].loop)
                {
                    yield return Lerp.AudioSource_volume(source,
                                                         source.volume,
                                                         0f,
                                                         clips[CurrentIndex].fadeOut,
                                                         EasingFunction.Ease.Linear,
                                                         0f,
                                                         null,
                                                         false);
                }
            }
        }

        private IEnumerator StopCoroutine()
        {
            if (source.isPlaying)
            {
                yield return Lerp.AudioSource_volume(source,
                                                     source.volume,
                                                     0f,
                                                     Clips[CurrentIndex].fadeOut,
                                                     EasingFunction.Ease.Linear,
                                                     0f,
                                                     null,
                                                     false);
                source.Stop();
            }

            CurrentIndex = -1;
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (clips.Count                                  == 0           ||
                    clips.Distinct().Count()                     != clips.Count ||
                    clips.Any(element => element == null)                       ||
                    source.outputAudioMixerGroup.audioMixer.name != "Mixer_0"   ||
                    source.outputAudioMixerGroup.name            != "Music")
                {
                    throw new Exception();
                }

                foreach (var clip in clips)
                {
                    if (clip.clip    == null                                   ||
                        clips.Count(element => element.clip == clip.clip) != 1 ||
                        clip.fadeIn  <  0f                                     ||
                        clip.fadeOut <  0f)
                    {
                        throw new Exception();
                    }
                }

                source.mute                  = false;
                source.bypassEffects         = false;
                source.bypassListenerEffects = false;
                source.bypassReverbZones     = false;
                source.playOnAwake           = false;
                source.loop                  = false;
                source.priority              = 64;
                source.volume                = 1f;
                source.pitch                 = 1f;
                source.panStereo             = 0f;
                source.spatialBlend          = 0f;
                source.reverbZoneMix         = 1f;
            }
            catch (Exception e)
            {
                var st    = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line  = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect AmbientController: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}