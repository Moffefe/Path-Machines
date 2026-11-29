using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class AudioSourceAE : MonoBehaviour
    {
        public void Audio_0()
        {
            audioSources[0].Play();
        }

        public void Audio_1()
        {
            audioSources[1].Play();
        }

        public void Audio_2()
        {
            audioSources[2].Play();
        }

        public void Audio_3()
        {
            audioSources[3].Play();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private List<AudioSource> audioSources;

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (audioSources == null                                  ||
                    audioSources.Count == 0                               ||
                    audioSources.Count > 4                                ||
                    audioSources.Distinct().Count() != audioSources.Count ||
                    audioSources.Any(element => element == null)          ||
                    audioSources.Exists(element => element.playOnAwake))
                {
                    throw new Exception();
                }

                {
                    var animator = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(GetComponent<Animator>().runtimeAnimatorController));
                    if (animator.layers.Length != 1)
                        throw new Exception();

                    int highestIndex = -1;
                    foreach (var state in animator.layers[0].stateMachine.states)
                    {
                        foreach (var animationEvent in (state.state.motion as AnimationClip).events)
                        {
                            if(animationEvent.functionName.StartsWith("Audio_"))
                            {
                                int index = int.Parse(animationEvent.functionName.Replace("Audio_", ""));
                                highestIndex = Math.Max(highestIndex, index);
                            }
                        }
                    }
                    if (highestIndex == -1 ||
                        highestIndex > audioSources.Count - 1)
                    {
                        throw new Exception();
                    }
                }
            }
            catch
            {
                Debug.LogError($"Incorrect AudioSourceAE: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}