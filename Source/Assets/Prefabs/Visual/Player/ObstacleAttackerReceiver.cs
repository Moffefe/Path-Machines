using System.Collections;
using UnityEngine;
using static CrazePath.ObstacleAttacker;



namespace CrazePath
{
    public class ObstacleAttackerReceiver : MonoBehaviour
    {
        public ObstacleAttacker LastAttacker{ get; private set; }
        public float LastDamage { get; private set; }

        public void ReceiveAttack(ObstacleAttacker attacker, float damage)
        {
            LastAttacker = attacker;
            LastDamage = damage;
            StartCoroutine(AttackCoroutine(attacker, damage));
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Tooltip("Shared RunSession contract.")][SerializeField] private RunSessionSO runSessionSO;
        [Tooltip("Shared CameraState contract.")][SerializeField] private CameraStateSO cameraSO;
        private PlayerController playerController;
        private RaycastHit[]     raycastHits;
        PathFollower PathFollower => playerController.PathFollower;
        PlayerAnimator PlayerAnimator => playerController.PlayerAnimator;



        void Awake()
        {
            playerController = GetComponent<PlayerController>();
            raycastHits      = new RaycastHit[2];
        }

        private bool IsSafe(PathFollower pathFollower, Path path)
        {
            Vector3 from      = path.Points[pathFollower.index - 1];
            Vector3 to        = path.Points[pathFollower.index];
            Vector3 direction = to - from;
            int count = Physics.SphereCastNonAlloc(from, 1f, direction.normalized, raycastHits, direction.magnitude, LayerMask.GetMask("Attackbox"));
            for (int i = 0; i < count; ++i)
            {
                ObstacleAttacker obstacleAttacker = raycastHits[i].collider.GetComponentInParent<ObstacleAttacker>();
                if (obstacleAttacker != null && obstacleAttacker.changePath)
                    return false;
            }

            return true;
        }

        private int FindSafePath(PathFollower pathFollower)
        {
            int result      = -1;
            int currentPath = DynamicRoad.Instance.Paths.IndexOf(pathFollower.path);
            for (int i = currentPath; i < DynamicRoad.Instance.Paths.Count; ++i)
            {
                if (IsSafe(pathFollower, DynamicRoad.Instance.Paths[i]))
                {
                    result = i;
                    break;
                }
            }
            if (result == -1)
            {
                for (int i = currentPath - 1; i >= 0; --i)
                {
                    if (IsSafe(pathFollower, DynamicRoad.Instance.Paths[i]))
                    {
                        result = i;
                        break;
                    }
                }
            }

            return result;
        }

        private IEnumerator PerformAnimation()
        {
            switch (LastAttacker.obstacle)
            {
                case Obstacle.Wall:
                {
                    PathFollower.Follow(false, true);
            
                    //float angle = Vector3.SignedAngle(pathFollower.transform.Find("Pivot").forward,
                    //                                  collider.ClosestPoint(pathFollower.transform.position) - pathFollower.transform.position,
                    //                                  Vector3.up);
                    PlayerAnimator.WallHit(0f);
            
                    PlayerAnimator.AvatarController.Collide(false);
                    PlayerAnimator.AvatarController.Idle();
            
                    cameraSO.Focus(true);
                    yield return new WaitForSeconds(0.8f);
                    break;
                }
            
                case Obstacle.Mine:
                {
                    PlayerAnimator.MineExplosion();
                    cameraSO.Shake(0.5f);
                    break;
                }
            
                case Obstacle.Fall:
                {
                    PathFollower.Follow(false, true);
            
                    PlayerAnimator.Fall();
            
                    PlayerAnimator.AvatarController.Collide(false);
                    PlayerAnimator.AvatarController.Idle();
            
                    cameraSO.Focus(true);
                    yield return new WaitForSeconds(0.8f);
                    break;
                }
            
                case Obstacle.Catapult:
                {
                    PathFollower.Follow(false, true);
            
                    PlayerAnimator.Catapult();
            
                    PlayerAnimator.AvatarController.Collide(false);
                    PlayerAnimator.AvatarController.Idle();
            
                    cameraSO.Focus(true);
                    yield return new WaitForSeconds(0.8f);
                    break;
                }
            
                case Obstacle.Default:
                {
                    PlayerAnimator.DefaultHit();
                    break;
                }
            
                case Obstacle.Crush:
                {
                    PathFollower.Follow(false, true);
            
                    PlayerAnimator.Crush();
            
                    PlayerAnimator.AvatarController.Collide(false);
                    PlayerAnimator.AvatarController.Idle();
            
                    cameraSO.Focus(true);
                    cameraSO.Shake(0.5f);
                    yield return new WaitForSeconds(0.8f);
                    break;
                }
            
                case Obstacle.Spark_0:
                {
                    PlayerAnimator.Spark_0();
                    break;
                }
            
                case Obstacle.Spark_1:
                {
                    PlayerAnimator.Spark_1();
                    break;
                }
            
                case Obstacle.Electric:
                {
                    PlayerAnimator.ElectricShock();
                    break;
                }
            
                case Obstacle.Hit:
                {
                    PathFollower.Follow(false, true);
            
                    PlayerAnimator.Hit(transform.position);
            
                    PlayerAnimator.AvatarController.Collide(false);
                    PlayerAnimator.AvatarController.Idle();
            
                    cameraSO.Focus(true);
                    cameraSO.Shake(0.5f);
                    yield return new WaitForSeconds(0.8f);
                    break;
                }
            
                case Obstacle.Hole:
                {
                    PathFollower.Follow(false, true);
            
                    PlayerAnimator.Hole();
            
                    PlayerAnimator.AvatarController.Collide(false);
                    PlayerAnimator.AvatarController.Idle();
            
                    cameraSO.Focus(true);
                    yield return new WaitForSeconds(0.8f);
                    break;
                }

                case Obstacle.WaterRiver_0:
                {
                    PathFollower.Follow(false, true);
            
                    PlayerAnimator.WaterRiver_0();
            
                    PlayerAnimator.AvatarController.Collide(false);
                    PlayerAnimator.AvatarController.Idle();
            
                    cameraSO.Focus(true);
                    yield return new WaitForSeconds(0.8f);
                    break;
                }
            }
        }

        private IEnumerator Die()
        {
            PlayerAnimator.AvatarController.Collide(false);
            playerController.CancelEffects();

            if (PathFollower.IsFollowing)
            {
                PathFollower.Follow(false, true);
                cameraSO.Focus(true);
            }
            
            if (LastAttacker.obstacle == Obstacle.Wall    ||
                LastAttacker.obstacle == Obstacle.Mine    ||
                LastAttacker.obstacle == Obstacle.Default ||
                LastAttacker.obstacle == Obstacle.Spark_0 ||
                LastAttacker.obstacle == Obstacle.Spark_1 ||
                LastAttacker.obstacle == Obstacle.Electric)
            {
                PlayerAnimator.AvatarController.DeathDefault();
                yield return new WaitForSeconds(0.7f);
            }
            yield return new WaitForSeconds(1.5f);
        }

        private IEnumerator ReturnOnPath()
        {
            if (!PathFollower.IsFollowing)
            {
                Vector3    position;
                Quaternion rotation;
                if (LastAttacker?.spawnOffset != 0)
                {
                    float distance = PathFollower.Distance + LastAttacker.spawnOffset;
                    int index      = PathFollower.path.GetIndexFromDistance(distance);

                    PathFollower.index = index;
                    PathFollower.SetPath(DynamicRoad.Instance.Paths[FindSafePath(PathFollower)]);

                    position = PathFollower.path.GetPositionFromDistance(distance);

                    Vector3 from = PathFollower.path.Points[index - 1];
                    Vector3 to   = PathFollower.path.Points[index];
                    rotation     = Quaternion.LookRotation(to - from);
                }
                else
                {
                    PathFollower.SetPath(DynamicRoad.Instance.Paths[FindSafePath(PathFollower)]);

                    Vector3 from = PathFollower.path.Points[PathFollower.index - 1];
                    Vector3 to   = PathFollower.path.Points[PathFollower.index];
                    position     = Vector3.Lerp(from, to, 0.85f);
                    rotation     = Quaternion.LookRotation(to - from);
                }

                PathFollower.Teleport(position, rotation);
                PlayerAnimator.Recover();
                PlayerAnimator.AvatarController.Show(false);
                yield return new WaitForFixedUpdate();

                cameraSO.Focus(false);
                PlayerAnimator.AvatarController.Show(true);
                PlayerAnimator.AvatarController.Run();
                PlayerAnimator.AvatarController.Collide(true);
                PathFollower.Follow(true, true);
            }
        }

        private IEnumerator AttackCoroutine(ObstacleAttacker attacker, float damage)
        {
            if (damage == 0f && !attacker.changePath)
                yield break;

            yield return PerformAnimation();

            if (!playerController.DamageController.IsAlive())
            {
                yield return Die();
                runSessionSO.requestFinish.Raise();
            }
            else
            {
                if (!PathFollower.IsFollowing)
                {
                    yield return ReturnOnPath();

                    if (damage != 0f)
                        playerController.CancelEffects();
                }

                playerController.Immune(2f);
            }
        }
    }
}
