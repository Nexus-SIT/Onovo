using System;
using UnityEngine;

namespace Devour
{
    public class Health : MonoBehaviour
    {
        public float max = 100f;
        public float current = 100f;
        public float damageTakenMultiplier = 1f;
        public float invulnerableUntil;
        public bool IsDead => current <= 0f;
        public float Fraction => max > 0 ? current / max : 0;
        public event Action<float, Vector3> Damaged;
        public event Action Died;

        public void Init(float hp) { max = hp; current = hp; }

        public bool Damage(float amount, Vector3 fromPosition)
        {
            if (IsDead || Time.time < invulnerableUntil) return false;
            amount *= damageTakenMultiplier;
            current = Mathf.Max(0, current - amount);
            Damaged?.Invoke(amount, fromPosition);
            if (current <= 0f) Died?.Invoke();
            return true;
        }

        public void Heal(float amount) { if (!IsDead) current = Mathf.Min(max, current + amount); }

        public void SetMax(float newMax, bool refill)
        {
            float f = Fraction;
            max = newMax;
            current = refill ? max : max * f;
        }
    }
}
