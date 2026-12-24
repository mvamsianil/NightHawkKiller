using System;
using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    public sealed class Damageable : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 60f;

        public float Health { get; private set; }
        public bool IsAlive => Health > 0f;
        public event Action Damaged;
        public event Action Died;

        private void Awake() => Restore();

        public float Fraction => Health / maxHealth;

        public void Restore() => Health = maxHealth;

        public void Restore(float newMaximum)
        {
            maxHealth = newMaximum;
            Restore();
        }

        /// <summary>Applies damage. Returns true only for the hit that kills.</summary>
        public bool ApplyDamage(float amount)
        {
            if (!IsAlive || amount <= 0f) return false;
            Health = Mathf.Max(0f, Health - amount);
            Damaged?.Invoke();
            if (IsAlive) return false;
            Died?.Invoke();
            return true;
        }
    }
}
