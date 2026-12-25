using System;
using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    public sealed class Damageable : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 60f;

        public float Health { get; private set; }
        public bool IsAlive => Health > 0f;
        /// <summary>True while it does not know it is in danger: one ball is then enough.</summary>
        public bool Unaware { get; set; }
        /// <summary>The colour of the last ball that hit.</summary>
        public Color HitColor { get; private set; } = Color.magenta;
        /// <summary>Raised by a hit that is not the last one needed.</summary>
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

        /// <summary>Adds paint. Returns true only for the hit that finishes the job.</summary>
        public bool ApplyDamage(float amount, Color? color = null)
        {
            if (!IsAlive || amount <= 0f) return false;
            HitColor = color ?? HitColor;
            Health = Mathf.Max(0f, Health - amount);
            if (IsAlive)
            {
                Damaged?.Invoke();
                return false;
            }
            Died?.Invoke();
            return true;
        }
    }
}
