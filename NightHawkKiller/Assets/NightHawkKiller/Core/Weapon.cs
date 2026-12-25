using System;

namespace NightHawkKiller.Core
{
    public enum FireResult { Fired, CoolingDown, Empty }

    /// <summary>The colour balls and the firing rate of one toy. There is a single count and nothing to refill.</summary>
    public sealed class Weapon
    {
        private const float Epsilon = 1e-4f;

        private float _cooldown;

        public WeaponStats Stats { get; }
        public int Balls { get; private set; }
        public bool IsDry => Balls == 0;

        public Weapon(WeaponStats stats, int balls)
        {
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
            if (balls < 0) throw new ArgumentOutOfRangeException(nameof(balls));
            Balls = balls;
        }

        // Carrying over at most one frame keeps automatic fire on rate without banking extra shots.
        public void Tick(float deltaTime) => _cooldown = Math.Max(_cooldown - deltaTime, -deltaTime);

        public FireResult TryFire()
        {
            if (_cooldown > Epsilon) return FireResult.CoolingDown;
            if (IsDry) return FireResult.Empty;

            Balls--;
            _cooldown += Stats.SecondsPerShot;
            return FireResult.Fired;
        }

        public void Add(int balls)
        {
            if (balls < 0) throw new ArgumentOutOfRangeException(nameof(balls));
            Balls += balls;
        }
    }
}
