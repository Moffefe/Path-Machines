using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class PlayerController : MonoBehaviour
    {
        public DamageController DamageController
        {
            get;
            private set;
        }

        public PathFollower PathFollower
        {
            get;
            private set;
        }

        public PlayerAnimator PlayerAnimator
        {
            get;
            private set;
        }

        public ObstacleAttackerReceiver ObstacleAttackerReceiver
        {
            get;
            private set;
        }



        public void Begin(Avatar avatar, List<DataStore.AvatarUpgrade> avatarUpgrades)
        {
            DamageController         = GetComponent<DamageController>();
            PathFollower             = GetComponent<PathFollower>();
            PlayerAnimator           = GetComponent<PlayerAnimator>();
            ObstacleAttackerReceiver = GetComponent<ObstacleAttackerReceiver>();

            float maxHealth = avatar.health + ToolBox.FindHealthUpgrade(avatarUpgrades);
            DamageController.MaxHealth = maxHealth;
            DamageController.Heal(gameObject, maxHealth);
            DamageController.UnsetImmune();

            PathFollower.Follow(false, true);
            PathFollower.speed = originalSpeed;

            spawnedAvatar = PoolController.Instances["MenuPool"].Spawn(avatar.name, Vector3.zero, Quaternion.identity, transform.Find("Pivot/JumpPivot/Animator"), false);
            AvatarController avatarController = spawnedAvatar.S.GetComponent<AvatarController>();
            avatarController.Begin(avatarUpgrades);
            avatarController.Idle();
            avatarController.Show(true);
            avatarController.Collide(true);

            PlayerAnimator.Begin();
        }

        public void End()
        {
            CancelEffects();
            PlayerAnimator.Recover();
            PlayerAnimator.End();

            spawnedAvatar?.Despawn();
            spawnedAvatar = null;

            PathFollower?.Follow(false, true);

            ObstacleAttackerReceiver = null;
            PlayerAnimator           = null;
            PathFollower             = null;
            DamageController         = null;
        }

        public void Heal(GameObject healer, float heal)
        {
            DamageController.Heal(healer, heal);
            PlayerAnimator.Heal();
        }

        public void Immune(float duration)
        {
            if (immuneCoroutine != null)
                StopCoroutine(immuneCoroutine);
            immuneCoroutine = StartCoroutine(ImmuneCoroutine(duration));
        }

        public void SpeedUp(float speed, float duration)
        {
            PlayerAnimator.SlowDown(false);

            if (changeSpeedCoroutine != null)
                StopCoroutine(changeSpeedCoroutine);
            changeSpeedCoroutine = StartCoroutine(SpeedUpCoroutine(speed, duration));
        }

        public void SlowDown(float speed, float duration)
        {
            PlayerAnimator.SpeedUp(false, Vector3.zero);

            if (changeSpeedCoroutine != null)
                StopCoroutine(changeSpeedCoroutine);
            changeSpeedCoroutine = StartCoroutine(SlowDownCoroutine(speed, duration));
        }

        public void CancelEffects()
        {
            if (immuneCoroutine != null)
            {
                StopCoroutine(immuneCoroutine);
                immuneCoroutine = null;

                DamageController.UnsetImmune();
            }

            if (changeSpeedCoroutine != null)
            {
                StopCoroutine(changeSpeedCoroutine);
                changeSpeedCoroutine = null;

                PlayerAnimator.SpeedUp(false, Vector3.zero);
                PlayerAnimator.SlowDown(false);
                PathFollower.speed = originalSpeed;
            }
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        private float originalSpeed;
        private SpawnLink spawnedAvatar;

        private Coroutine immuneCoroutine;
        private Coroutine changeSpeedCoroutine;



        void Awake()
        {
            originalSpeed = GetComponent<PathFollower>().speed;
        }

        private IEnumerator ImmuneCoroutine(float duration)
        {
            DamageController.SetImmune(duration);

            float subDuration = DamageController.ImmuneLeft > 1f ? DamageController.ImmuneLeft - 1f : 0f;
            PlayerAnimator.AvatarController.Blink(10, subDuration);
            yield return new WaitForSeconds(subDuration);

            subDuration = DamageController.ImmuneLeft > 1f ? 1f : DamageController.ImmuneLeft;
            PlayerAnimator.AvatarController.Blink(20, subDuration);
        }

        private IEnumerator SpeedUpCoroutine(float speed, float duration)
        {
            PathFollower.speed = speed;
            PlayerAnimator.SpeedUp(true, PathFollower.path.Points[PathFollower.index] - PathFollower.path.Points[PathFollower.index - 1]);
            yield return new WaitForSeconds(duration);

            PathFollower.speed = originalSpeed;
            PlayerAnimator.SpeedUp(false, Vector3.zero);
        }

        private IEnumerator SlowDownCoroutine(float speed, float duration)
        {
            PathFollower.speed = speed;
            PlayerAnimator.SlowDown(true);
            yield return new WaitForSeconds(duration);

            PathFollower.speed = originalSpeed;
            PlayerAnimator.SlowDown(false);
        }
    }
}
