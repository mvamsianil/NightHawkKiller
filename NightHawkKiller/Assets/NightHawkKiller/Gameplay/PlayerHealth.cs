using System;
using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>How clean the player is: 100 is spotless and 0 is covered in paint. Only a towel makes it better.</summary>
    public sealed class PlayerHealth : MonoBehaviour
    {
        public const float Max = 100f;

        [SerializeField] private WeaponController weapon;

        private float _protected;

        public float Health { get; private set; } = Max;
        public bool IsAlive => Health > 0f;
        public bool IsProtected => _protected > 0f;

        /// <summary>The colour of the ball that hit last.</summary>
        public Color HitColor { get; private set; } = Color.magenta;
        /// <summary>Argument: where the ball came from.</summary>
        public event Action<Vector3> Hurt;
        public event Action Died;

        private void OnEnable() => weapon.Fired += EndProtection;
        private void OnDisable() => weapon.Fired -= EndProtection;

        /// <summary>Attacking gives up the protection.</summary>
        private void EndProtection() => _protected = 0f;

        public void ResetForMission() => Revive(0f);

        public void ResetForMission(MissionSnapshot saved, float protectSeconds)
        {
            Revive(protectSeconds);
            if (saved.health > 0f) Health = Mathf.Min(Max, saved.health);
        }

        public void Revive(float protectSeconds)
        {
            Health = Max;
            _protected = protectSeconds;
        }

        /// <summary>A towel: clean at once. False when there is nothing to wipe off.</summary>
        public bool Heal()
        {
            if (!IsAlive || Health >= Max) return false;
            Health = Max;
            return true;
        }

        public bool Damage(float amount, Vector3 from, Color? color = null)
        {
            if (!IsAlive || IsProtected || amount <= 0f) return false;
            amount = Mathf.Min(amount, Health);
            Health -= amount;
            HitColor = color ?? HitColor;
            Hurt?.Invoke(from);
            if (!IsAlive) Died?.Invoke();
            return true;
        }

        private void Update() => _protected -= Time.deltaTime;
    }
}
