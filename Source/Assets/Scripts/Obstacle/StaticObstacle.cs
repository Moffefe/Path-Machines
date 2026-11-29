using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class StaticObstacle : MonoBehaviour
    {
        public static Action<StaticObstacle, int> Trigger;
        public static Action<StaticObstacle, int> Damage;

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private EnemyAvatarController enemy;
        [SerializeField] private float                 playerDistanceMin;
        [SerializeField] private float                 playerDistanceMax;

        private Transform player;
        private bool      triggered;
        private int       enableID;



        void Awake()
        {
            player = GameObject.Find("Player").transform;

            foreach (var ab in GetComponentsInChildren<AttackBox>(true))
            {
                ab.OnAttack += (attackbox, hitbox, damage) =>
                {
                    if (damage > 0f)
                        Damage?.Invoke(this, enableID);
                };
            }
        }

        void OnEnable()
        {
            triggered = false;
            enableID  = UnityEngine.Random.Range(int.MinValue, int.MaxValue);
            StartCoroutine(WaitForPlayer());
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null || triggered)
                return;

            triggered = true;

            enemy.Assault();
            Trigger?.Invoke(this, enableID);
        }

        private IEnumerator WaitForPlayer()
        {
            float playerDistance = UnityEngine.Random.Range(playerDistanceMin, playerDistanceMax);
            yield return new WaitUntil(() => Vector3.Distance(enemy.transform.position, player.position) <= playerDistance);

            enemy.Idle();
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (enemy == null           ||
                    playerDistanceMin <= 0f ||
                    playerDistanceMax < playerDistanceMin)
                    throw new Exception();

                {
                    var animator = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(enemy.GetComponentInChildren<Animator>().runtimeAnimatorController));
                    List<string> stateNames = animator.layers[0].stateMachine.states.Select(element => element.state.name).ToList();

                    var collider = GetComponent<Collider>();
                    if (collider != null)
                    {
                        collider.isTrigger      = true;
                        collider.sharedMaterial = null;

                        if (!stateNames.Contains("Assault"))
                            throw new Exception();
                    }
                }
            }
            catch (Exception e)
            {
                var st = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect StaticObstacle: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}