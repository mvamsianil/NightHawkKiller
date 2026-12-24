using System;
using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>Health with partial regeneration, and a short protection after respawning.</summary>
    public sealed class PlayerHealth : MonoBehaviour
    {
        public const float Max = 100f;
        private const float Segment = 25f;

        [SerializeField] private WeaponController weapon;
        [SerializeField] private float regenDelay = 6f;
        [SerializeField] private float regenPerSecond = 10f;

        private float _sinceHurt;
        private float _protected;

        public float Health { get; private set; } = Max;
        public bool IsAlive => Health > 0f;
        public bool IsProtected => _protected > 0f;
        public float DamageTaken { get; private set; }

        /// <summary>Argument: where the damage came from.</summary>
        public event Action<Vector3> Hurt;
        public event Action Died;

        private void OnEnable() => weapon.Fired += EndProtection;
        private void OnDisable() => weapon.Fired -= EndProtection;

        /// <summary>Attacking gives up the protection.</summary>
        private void EndProtection() => _protected = 0f;

        public void ResetForMission()
        {
            DamageTaken = 0f;
            Revive(0f);
        }

        public void ResetForMission(MissionSnapshot saved, float protectSeconds)
        {
            DamageTaken = Mathf.Max(0f, saved.damageTaken);
            Revive(protectSeconds);
            if (saved.health > 0f) Health = Mathf.Min(Max, saved.health);
        }

        public void Revive(float protectSeconds)
        {
            Health = Max;
            _sinceHurt = 0f;
            _protected = protectSeconds;
        }

        /// <summary>A medical kit: back to full health at once. False when there is nothing to heal.</summary>
        public bool Heal()
        {
            if (!IsAlive || Health >= Max) return false;
            Health = Max;
            return true;
        }

        public bool Damage(float amount, Vector3 from)
        {
            if (!IsAlive || IsProtected || amount <= 0f) return false;
            amount = Mathf.Min(amount, Health);
            Health -= amount;
            DamageTaken += amount;
            _sinceHurt = 0f;
            Hurt?.Invoke(from);
            if (!IsAlive) Died?.Invoke();
            return true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _protected -= dt;
            if (!IsAlive || (_sinceHurt += dt) < regenDelay) return;
            float ceiling = Mathf.Min(Max, Mathf.Ceil(Health / Segment) * Segment);
            Health = Mathf.MoveTowards(Health, ceiling, regenPerSecond * dt);
        }
    }
}
