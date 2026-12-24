using System;

namespace NightHawkKiller.Core
{
    /// <summary>Final weapon numbers for a mission, after any upgrades are applied.</summary>
    public sealed class WeaponStats
    {
        public float Damage { get; }
        public float RoundsPerMinute { get; }
        public int MagazineSize { get; }
        public float ReloadSeconds { get; }
        public float EffectiveRange { get; }
        public float HeadshotMultiplier { get; }
        public bool Automatic { get; }

        public float SecondsPerShot => 60f / RoundsPerMinute;

        public WeaponStats(float damage, float roundsPerMinute, int magazineSize, float reloadSeconds,
            float effectiveRange, float headshotMultiplier, bool automatic)
        {
            if (damage <= 0f) throw new ArgumentOutOfRangeException(nameof(damage));
            if (roundsPerMinute <= 0f) throw new ArgumentOutOfRangeException(nameof(roundsPerMinute));
            if (magazineSize <= 0) throw new ArgumentOutOfRangeException(nameof(magazineSize));
            if (reloadSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(reloadSeconds));
            if (effectiveRange <= 0f) throw new ArgumentOutOfRangeException(nameof(effectiveRange));

            Damage = damage;
            RoundsPerMinute = roundsPerMinute;
            MagazineSize = magazineSize;
            ReloadSeconds = reloadSeconds;
            EffectiveRange = effectiveRange;
            HeadshotMultiplier = headshotMultiplier;
            Automatic = automatic;
        }

        /// <summary>Full damage to the effective range, then a linear fall to 50% at twice that range.</summary>
        public float DamageAt(float distance, bool headshot)
        {
            float past = Math.Min(Math.Max(distance / EffectiveRange - 1f, 0f), 1f);
            return Damage * (1f - 0.5f * past) * (headshot ? HeadshotMultiplier : 1f);
        }
    }
}
