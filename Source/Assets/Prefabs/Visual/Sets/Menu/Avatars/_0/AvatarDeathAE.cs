using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class AvatarDeathAE : MonoBehaviour
    {
        public void Show()
        {
            avatar.Blink(10f);
            avatar.Show(true);
        }

        public void Hide()
        {
            avatar.Blink(10f);
            avatar.Show(false);
            particle.GetComponentsInChildren<Renderer>().ToList().ForEach(element => element.enabled = true);
        }

        public void Blink()
        {
            avatar.Blink(20f, 1000000f);
        }

        public void Particle()
        {
            particle.Play();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private AvatarController avatar;
        [SerializeField] private ParticleSystem   particle;



#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                var animator = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(GetComponent<Animator>().runtimeAnimatorController));
                if (animator.layers.Length != 1)
                    throw new Exception();

                List<string> functionNames = new List<string>();
                foreach (var state in animator.layers[0].stateMachine.states)
                    foreach (var animationEvent in (state.state.motion as AnimationClip).events)
                        functionNames.Add(animationEvent.functionName);

                bool FindUse()
                {
                    if (functionNames.Contains("Show")  ||
                        functionNames.Contains("Hide")  ||
                        functionNames.Contains("Blink") ||
                        functionNames.Contains("Particle"))
                    {
                        return true;
                    }

                    return false;
                }
                if (!FindUse())
                    throw new Exception();

                if (functionNames.Contains("Show") ||
                    functionNames.Contains("Hide") ||
                    functionNames.Contains("Blink"))
                {
                    if (avatar == null)
                        throw new Exception();
                }

                if (functionNames.Contains("Particle") && particle == null)
                    throw new Exception();
            }
            catch
            {
                Debug.LogError($"Incorrect AvatarDeathAE: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}