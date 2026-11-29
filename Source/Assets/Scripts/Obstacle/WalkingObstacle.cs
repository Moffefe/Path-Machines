using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class WalkingObstacle : MonoBehaviour, ISpeedSettableObstacle
    {
        public static Action<WalkingObstacle, int> Trigger;
        public static Action<WalkingObstacle, int> Damage;

        public float Duration { get => duration; set => duration = value; }
        public float DurationAssault { get => durationAssault; set => durationAssault = value; }
        public float AnimatorSpeed { get => -1f; set { } }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private EnemyAvatarController enemy;
        [SerializeField] private Transform             pivot;
        [SerializeField] private float                 playerDistanceMin;
        [SerializeField] private float                 playerDistanceMax;
        [SerializeField] private List<Transform>       points;
        [SerializeField] private bool                  loop;
        [SerializeField] private AnimationCurve        curveStraight;
        [SerializeField] private AnimationCurve        curveTurn;
        [SerializeField] private float                 duration;
        [SerializeField] private float                 durationAssault;

        [SerializeField] [HideInInspector] private float wakeUpDuration;
        [SerializeField] [HideInInspector] private float turnDuration;

        private Transform player;
        private bool      assault;
        private int       index;
        private int       nextIndex;
        private int       enableID;

        private CoroutineHolder straightCoroutine;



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
            assault   = false;
            index     = 0;
            nextIndex = 1;
            enableID  = UnityEngine.Random.Range(int.MinValue, int.MaxValue);

            enemy.transform.position = points[index].position;
            if (pivot != null)
                pivot.LookAt(points[nextIndex]);

            StartCoroutine(WaitForPlayer());
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null)
                return;

            assault = true;
            Trigger?.Invoke(this, enableID);
        }

        private IEnumerator WaitForPlayer()
        {
            enemy.Idle();
            float playerDistance = UnityEngine.Random.Range(playerDistanceMin, playerDistanceMax);
            yield return new WaitUntil(() => Vector3.Distance(enemy.transform.position, player.position) <= playerDistance);

            if (wakeUpDuration != 0f)
            {
                enemy.WakeUp();
                yield return new WaitForSeconds(wakeUpDuration);
            }
            else
            {
                enemy.Walk();
            }

            StartCoroutine(Travel());
        }

        private IEnumerator Travel()
        {
            while (true)
            {
                enemy.Walk();
                ToolBox.StartCoroutineHolder(gameObject,
                                             ref straightCoroutine,
                                             Straight(points[index].position, points[nextIndex].position, duration));
                float durationPassed = 0f;
                while (straightCoroutine.Running && !assault)
                {
                    durationPassed += Time.deltaTime;
                    yield return null;
                }

                if (assault)
                {
                    assault = false;
                    enemy.Assault();
                    ToolBox.StartCoroutineHolder(gameObject,
                                                 ref straightCoroutine,
                                                 Straight(points[index].position, points[nextIndex].position, durationAssault, durationPassed / duration));
                    yield return new WaitUntil(() => !straightCoroutine.Running);
                }

                if (loop)
                {
                    index     = nextIndex;
                    nextIndex = index == points.Count - 1 ? 0 : index + 1;
                    enemy.Turn();
                    if (pivot != null)
                        yield return Turn(points[nextIndex].position - points[index].position, turnDuration);
                    else
                        yield return new WaitForSeconds(turnDuration);
                }
                else
                {
                    enemy.Idle();
                    break;
                }
            }
        }

        private IEnumerator Straight(Vector3 a, Vector3 b, float duration, float time = 0f)
        {
            a = enemy.transform.parent.InverseTransformPoint(a);
            b = enemy.transform.parent.InverseTransformPoint(b);
            yield return Lerp.Transform_localPosition(enemy.transform, a, b, duration, curveStraight, time);
        }

        private IEnumerator Turn(Vector3 forward, float duration)
        {
            Quaternion a = pivot.localRotation;
            Quaternion b = Quaternion.LookRotation(pivot.parent.InverseTransformDirection(forward));
            yield return Lerp.Transform_localRotation(pivot, a, b, duration, curveTurn);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (enemy                     == null              ||
                    playerDistanceMin         <= 0f                ||
                    playerDistanceMax         <  playerDistanceMin ||
                    points.Count              <  2                 ||
                    points.Distinct().Count() != points.Count      ||
                    points.Any(element => element == null)         ||
                    curveStraight.length      <  2                 ||
                    duration                  <= 0f                ||
                    durationAssault           <= 0f)
                {
                    throw new Exception();
                }

                if (pivot != null && curveTurn.length < 2)
                    throw new Exception();

                for (int i = 0; i < points.Count; ++i)
                {
                    int next = i < points.Count - 1 ? i + 1 : 0;
                    if (ToolBox.CloseEnough(points[i].localPosition, points[next].localPosition))
                        throw new Exception();
                }

                wakeUpDuration = 0f;
                turnDuration   = 0f;
                {
                    var animator            = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(enemy.GetComponentInChildren<Animator>().runtimeAnimatorController));
                    List<string> stateNames = animator.layers[0].stateMachine.states.Select(element => element.state.name).ToList();

                    if (!stateNames.Contains("Walk"))
                        throw new Exception();

                    float GetStateLength(string stateName)
                    {
                        Motion motion = animator.layers[0].stateMachine.states.First(element => element.state.name == stateName).state.motion;
                        return (motion as AnimationClip).length;
                    }
                    if (stateNames.Contains("WakeUp"))
                        wakeUpDuration = GetStateLength("WakeUp");
                    if (stateNames.Contains("Turn"))
                        turnDuration = GetStateLength("Turn");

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
                var st    = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line  = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect WalkingObstacle: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}