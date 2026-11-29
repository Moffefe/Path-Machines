using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class EnemyAvatarControllerAE : MonoBehaviour
    {
        public void Idle()
        {
            enemy.Idle();
        }

        public void WakeUp()
        {
            enemy.WakeUp();
        }

        public void Walk()
        {
            enemy.Walk();
        }

        public void Turn()
        {
            enemy.Turn();
        }

        public void Assault()
        {
            enemy.Assault();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private EnemyAvatarController enemy;



#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (enemy == null)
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
                Debug.LogError($"Incorrect EnemyAvatarControllerAE: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}