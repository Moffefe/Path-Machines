using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class MineMobileObstacle : MonoBehaviour
    {
        [SerializeField] private EnemyAvatarController mine;
        [SerializeField] private GameObject            explosion;
        [SerializeField] private Transform             explosionParent;



        void Awake()
        {
            GetComponentInChildren<AttackBox>().OnAttack += (attackbox, hitbox, damage) =>
            {
                mine.gameObject.SetActive(false);

                explosion.transform.SetParent(null);
                explosion.transform.position = attackbox.transform.position;
                explosion.SetActive(true);
            };
        }

        void OnEnable()
        {
            mine.gameObject.SetActive(true);
            explosion.SetActive(false);
            mine.Idle();
        }

        void OnDisable()
        {
            explosion.transform.SetParent(explosionParent);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (mine == null            ||
                    explosion == null       ||
                    explosionParent == null ||
                    explosion.transform.parent != explosionParent)
                    throw new Exception();
            }
            catch
            {
                Debug.LogError($"Incorrect MineMobileObstacle: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}