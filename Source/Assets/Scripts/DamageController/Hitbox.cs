using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class Hitbox : MonoBehaviour
    {
        public float Damage(GameObject attacker, float damage)
        {
            DamageController damageController = GetComponentInParent<DamageController>();
            if (damageController != null)
                return damageController.Damage(this, attacker, damage);

            return -1f;
        }
    }
}