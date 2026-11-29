using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class DamageController : MonoBehaviour
    {
        public event Action<DamageController, Hitbox, GameObject, float> OnDamage;
        public event Action<DamageController, Hitbox, GameObject>        OnDestroy;
        public event Action<DamageController, GameObject, float>         OnHeal;

        public float Health
        {
            get;
            private set;
        }
        public float MaxHealth
        {
            get;
            set;
        }
        public bool Immune
        {
            get;
            private set;
        }
        public float ImmuneLeft
        {
            get;
            private set;
        }



        public bool IsAlive()
        {
            return Health > 0;
        }

        public float Damage(Hitbox attackedHitbox, GameObject attacker, float damage)
        {
            if (damage < 0f)
                throw new ArgumentOutOfRangeException("damage");

            if (Immune)
                damage = 0f;

            Health -= damage;
            OnDamage?.Invoke(this, attackedHitbox, attacker, damage);

            if (Health <= 0f)
            {
                Health = 0f;
                OnDestroy?.Invoke(this, attackedHitbox, attacker);
            }

            return damage;
        }

        public void Heal(GameObject healer, float heal)
        {
            if (heal < 0f)
                throw new ArgumentOutOfRangeException("heal");

            Health += heal;
            if (Health > MaxHealth)
                Health = MaxHealth;
            OnHeal?.Invoke(this, healer, heal);
        }

        public void SetImmune(float duration = float.PositiveInfinity)
        {
            Immune = true;
            ImmuneLeft = Mathf.Max(ImmuneLeft, duration);
        }

        public void UnsetImmune()
        {
            Immune = false;
            ImmuneLeft = 0f;
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        void Update()
        {
            if (Immune && !float.IsInfinity(ImmuneLeft))
            {
                ImmuneLeft -= Time.deltaTime;
                if (ImmuneLeft <= 0f)
                    UnsetImmune();
            }
        }
    }
}