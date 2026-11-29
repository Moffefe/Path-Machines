using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class RailObstacle : MonoBehaviour, ISpeedSettableObstacle
    {
        public float Duration { get => duration; set => duration = value; }
        public float DurationAssault { get => durationAssault; set => durationAssault = value; }
        public float AnimatorSpeed { get => -1f; set { } }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private EnemyAvatarController platform;
        [SerializeField] private EnemyAvatarController attachment;
        [SerializeField] private Transform             attachmentPivot;
        [SerializeField] private float                 playerDistance;
        [SerializeField] private List<Transform>       points;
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

        private CoroutineHolder straightCoroutine;



        void Awake()
        {
            player = GameObject.Find("Player").transform;
        }

        void OnEnable()
        {
            assault   = false;
            index     = UnityEngine.Random.Range(0, 2);
            nextIndex = index == 0 ? 1 : 0;

            platform.transform.position = Vector3.Lerp(points[index].position, points[nextIndex].position, UnityEngine.Random.value);
            if (attachmentPivot != null)
                attachmentPivot.LookAt(points[nextIndex]);

            StartCoroutine(WaitForPlayer());
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null)
                return;

            assault = true;
        }

        private IEnumerator WaitForPlayer()
        {
            platform.Idle();
            attachment.Idle();
            yield return new WaitUntil(() => Vector3.Distance(platform.transform.position, player.position) <= playerDistance);

            if (wakeUpDuration != 0f)
            {
                platform.WakeUp();
                attachment.WakeUp();
                yield return new WaitForSeconds(wakeUpDuration);
            }
            else
            {
                platform.Walk();
                attachment.Walk();
            }

            StartCoroutine(Travel());
        }

        private IEnumerator Travel()
        {
            while (true)
            {
                platform.Walk();
                attachment.Walk();
                ToolBox.StartCoroutineHolder(gameObject,
                                             ref straightCoroutine,
                                             Straight(points[index].position, points[nextIndex].position, duration, ToolBox.InverseLerp(points[index].position, points[nextIndex].position, platform.transform.position)));
                float durationPassed = 0f;
                while (straightCoroutine.Running && !assault)
                {
                    durationPassed += Time.deltaTime;
                    yield return null;
                }

                if (assault)
                {
                    assault = false;
                    platform.Assault();
                    attachment.Assault();
                    ToolBox.StartCoroutineHolder(gameObject,
                                                 ref straightCoroutine,
                                                 Straight(points[index].position, points[nextIndex].position, durationAssault, durationPassed / duration));
                    yield return new WaitUntil(() => !straightCoroutine.Running);
                }

                index     = nextIndex;
                nextIndex = index == points.Count - 1 ? 0 : index + 1;
                platform.Turn();
                attachment.Turn();
                if (attachmentPivot != null)
                    yield return Turn(points[nextIndex].position - points[index].position, turnDuration);
                else
                    yield return new WaitForSeconds(turnDuration);
            }
        }

        private IEnumerator Straight(Vector3 a, Vector3 b, float duration, float time = 0f)
        {
            a = platform.transform.parent.InverseTransformPoint(a);
            b = platform.transform.parent.InverseTransformPoint(b);
            yield return Lerp.Transform_localPosition(platform.transform, a, b, duration, curveStraight, time);
        }

        private IEnumerator Turn(Vector3 forward, float duration)
        {
            Quaternion a = attachmentPivot.localRotation;
            Quaternion b = Quaternion.LookRotation(attachmentPivot.parent.InverseTransformDirection(forward));
            yield return Lerp.Transform_localRotation(attachmentPivot, a, b, duration, curveTurn);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (platform                  == null         ||
                    attachment                == null         ||
                    playerDistance            <= 0f           ||
                    points.Count              != 2            ||
                    points.Distinct().Count() != points.Count ||
                    points.Any(element => element == null)    ||
                    curveStraight.length      <  2            ||
                    duration                  <= 0f           ||
                    durationAssault           <= 0f)
                {
                    throw new Exception();
                }

                if (attachmentPivot != null)
                {
                    if (attachmentPivot.parent != attachment.transform || curveTurn.length < 2)
                        throw new Exception();
                }

                if (ToolBox.CloseEnough(points[0].localPosition, points[1].localPosition))
                    throw new Exception();

                wakeUpDuration = 0f;
                turnDuration   = 0f;
                {
                    var animator_0   = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(platform.GetComponentInChildren<Animator>().runtimeAnimatorController));
                    var stateNames_0 = animator_0.layers[0].stateMachine.states.Select(element => element.state.name).ToList();

                    var animator_1   = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(attachment.GetComponentInChildren<Animator>().runtimeAnimatorController));
                    var stateNames_1 = animator_1.layers[0].stateMachine.states.Select(element => element.state.name).ToList();

                    if (!stateNames_0.Contains("Walk") || !stateNames_1.Contains("Walk"))
                        throw new Exception();

                    float GetStateLength(UnityEditor.Animations.AnimatorController animator, string stateName)
                    {
                        float result = 0f;

                        int index = Array.FindIndex(animator.layers[0].stateMachine.states, element => element.state.name == stateName);
                        if (index != -1)
                        {
                            Motion motion = animator.layers[0].stateMachine.states[index].state.motion;
                            result = (motion as AnimationClip).length;
                        }

                        return result;
                    }
                    wakeUpDuration = Mathf.Max(GetStateLength(animator_0, "WakeUp"), GetStateLength(animator_1, "WakeUp"));
                    turnDuration   = Mathf.Max(GetStateLength(animator_0, "Turn"),   GetStateLength(animator_1, "Turn"));

                    var collider = GetComponent<Collider>();
                    if (collider != null)
                    {
                        collider.isTrigger      = true;
                        collider.sharedMaterial = null;

                        if (!stateNames_0.Contains("Assault") && !stateNames_1.Contains("Assault"))
                            throw new Exception();
                    }
                }
            }
            catch (Exception e)
            {
                var st    = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line  = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect RailObstacle: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}