using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class MineObstacle : MonoBehaviour
    {
        [SerializeField] private EnemyAvatarController mine;
        [SerializeField] private GameObject            explosion;
        [SerializeField] private ShakeAnimator         shakeAnimator;



        void Awake()
        {
            GetComponentInChildren<AttackBox>().OnAttack += (attackbox, hitbox, damage) =>
            {
                mine.gameObject.SetActive(false);
                explosion.SetActive(true);
            };
        }

        void OnEnable()
        {
            mine.gameObject.SetActive(true);
            explosion.SetActive(false);
            mine.Idle();
        }

        void OnTriggerEnter(Collider other)
        {
            shakeAnimator.StartAnimation();
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (mine          == null ||
                    explosion     == null ||
                    shakeAnimator == null)
                    throw new Exception();

                if (GetComponent<SphereCollider>() == null)
                    throw new Exception();
            }
            catch
            {
                Debug.LogError($"Incorrect MineObstacle: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}