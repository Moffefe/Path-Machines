using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class AttackBox : MonoBehaviour
    {
        public event Action<AttackBox, Hitbox, float> OnAttack;

        public float damage;

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        private DamageController damageController;
        private List<Collider> colliders;



        void Awake()
        {
            damageController = GetComponentInParent<DamageController>();
            colliders = new List<Collider>();
        }

        void OnDisable()
        {
            colliders.Clear();
        }

        void OnTriggerEnter(Collider other)
        {
            if (colliders.Contains(other))
                return;

            DamageController damageController = other.GetComponentInParent<DamageController>();
            Hitbox hitbox = other.GetComponent<Hitbox>();
            if (damageController == null || hitbox == null || damageController == this.damageController)
                return;

            colliders.Add(other);
            OnAttack?.Invoke(this, hitbox, hitbox.Damage(this.damageController ? this.damageController.gameObject : null, damage));
        }

        void OnTriggerExit(Collider other)
        {
            colliders.Remove(other);
        }
    }
}