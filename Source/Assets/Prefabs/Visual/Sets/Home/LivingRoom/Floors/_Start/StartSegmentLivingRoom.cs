using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class StartSegmentLivingRoom : StartSegment
    {
        public override void Set(System.Action onResult)
        {
            IEnumerator SetCoroutine()
            {
                player = GameObject.Find("Player").GetComponent<PlayerController>();
                Transform paths = DynamicRoad.Instance.transform.Find("Paths");
                player.PathFollower.SetPath(paths.GetChild(Random.Range(2, 3)).GetComponent<Path>());
                player.PathFollower.index = 0;
                player.PathFollower.Follow(false, true);
                player.PathFollower.Teleport(pointStart.position, pointStart.rotation);
                yield return new WaitForFixedUpdate();

                OnSetRaise();
                onResult?.Invoke();
            }
            StartCoroutine(SetCoroutine());
        }

        public override void Go(System.Action onResult)
        {
            IEnumerator GoCoroutine()
            {
                animator.SetTrigger("Go");
                yield return new WaitForSeconds(1.7f);

                player.PathFollower.Follow(true);
                player.PlayerAnimator.AvatarController.Run();
                yield return new WaitForSeconds(0.7f);

                if (!AmbientController.InstanceExists("LivingRoomAmbient"))
                    PoolController.Instances["LevelPool"].Spawn("LivingRoomAmbient");
                AmbientController.Instances["LivingRoomAmbient"].Play(0);

                OnGoRaise();
                onResult?.Invoke();
            }
            StartCoroutine(GoCoroutine());
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private Animator  animator;
        [SerializeField] private Transform pointStart;

        private PlayerController player;

#if UNITY_EDITOR
        public override void Validate(Transform root, Transform toValidate)
        {
            if (animator == null || pointStart == null)
                Debug.LogError($"Incorrect start segment: {ToolBox.GetChildPath(root, toValidate, true)}");

            animator.avatar          = null;
            animator.applyRootMotion = false;
            animator.updateMode      = AnimatorUpdateMode.Normal;
            animator.cullingMode     = AnimatorCullingMode.CullCompletely;

            {
                var animator = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(GetComponentInChildren<Animator>().runtimeAnimatorController));
                if (animator.layers.Length != 1)
                    Debug.LogError($"Incorrect layer count in EnemyAvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");

                foreach (var state in animator.layers[0].stateMachine.states)
                {
                    if (state.state.motion == null || state.state.motion.name != state.state.name)
                        Debug.LogError($"Incorrect motion in state {state.state.name} in EnemyAvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");

                    state.state.speed                      = 1f;
                    state.state.speedParameterActive       = false;
                    state.state.timeParameterActive        = false;
                    state.state.mirror                     = false;
                    state.state.mirrorParameterActive      = false;
                    state.state.cycleOffset                = 0f;
                    state.state.cycleOffsetParameterActive = false;
                    state.state.iKOnFeet                   = false;
                    state.state.writeDefaultValues         = true;
                }

                ToolBox.ResetAnimatorParameters(animator);
            }
        }
#endif
    }
}