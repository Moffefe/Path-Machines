using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class EnemyAvatarControllersAE : MonoBehaviour
    {
        public void Idle()
        {
            enemies.ForEach(element => element.Idle());
        }

        public void WakeUp()
        {
            enemies.ForEach(element => element.WakeUp());
        }

        public void Walk()
        {
            enemies.ForEach(element => element.Walk());
        }

        public void Turn()
        {
            enemies.ForEach(element => element.Turn());
        }

        public void Assault()
        {
            enemies.ForEach(element => element.Assault());
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private List<EnemyAvatarController> enemies;



#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (enemies.Count < 1                           ||
                    enemies.Distinct().Count() != enemies.Count ||
                    enemies.Any(element => element == null))
                    throw new Exception();

                {
                    var animator = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(GetComponent<Animator>().runtimeAnimatorController));
                    if (animator.layers.Length != 1)
                        throw new Exception();

                    bool FindUse()
                    {
                        foreach (var state in animator.layers[0].stateMachine.states)
                        {
                            foreach (var animationEvent in (state.state.motion as AnimationClip).events)
                            {
                                if (animationEvent.functionName == "Idle"   ||
                                    animationEvent.functionName == "WakeUp" ||
                                    animationEvent.functionName == "Walk"   ||
                                    animationEvent.functionName == "Turn"   ||
                                    animationEvent.functionName == "Assault")
                                {
                                    return true;
                                }
                            }
                        }

                        return false;
                    }
                    if (!FindUse())
                        throw new Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect EnemyAvatarControllersAE: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}