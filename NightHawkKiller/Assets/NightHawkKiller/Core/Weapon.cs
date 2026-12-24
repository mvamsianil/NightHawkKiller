using System;

namespace NightHawkKiller.Core
{
    public enum FireResult { Fired, CoolingDown, Reloading, Empty }

    /// <summary>Ammunition, fire rate and reload rules for one weapon.</summary>
    public sealed class Weapon
    {
        private const float Epsilon = 1e-4f;

        private float _cooldown;
        private float _reloadElapsed;

        public WeaponStats Stats { get; }
        public int Magazine { get; private set; }
        public int Reserve { get; private set; }
        public bool IsReloading { get; private set; }
        public float ReloadProgress => IsReloading ? Math.Min(_reloadElapsed / Stats.ReloadSeconds, 1f) : 0f;
        public bool IsDry => Magazine == 0 && Reserve == 0;

        public Weapon(WeaponStats stats, int reserve)
        {
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
            if (reserve < 0) throw new ArgumentOutOfRangeException(nameof(reserve));
            Magazine = stats.MagazineSize;
            Reserve = reserve;
        }

        public Weapon(WeaponStats stats, int magazine, int reserve) : this(stats, reserve) =>
            Magazine = Math.Max(0, Math.Min(magazine, stats.MagazineSize));

        /// <summary>Advances timers. Returns true on the tick a reload completes.</summary>
        public bool Tick(float deltaTime)
        {
            // Carrying over at most one frame keeps automatic fire on rate without banking extra shots.
            _cooldown = Math.Max(_cooldown - deltaTime, -deltaTime);

            if (!IsReloading) return false;

            _reloadElapsed += deltaTime;
            if (_reloadElapsed + Epsilon < Stats.ReloadSeconds) return false;

            int moved = Math.Min(Stats.MagazineSize - Magazine, Reserve);
            Magazine += moved;
            Reserve -= moved;
            CancelReload();
            return true;
        }

        public FireResult TryFire()
        {
            if (IsReloading) return FireResult.Reloading;
            if (_cooldown > Epsilon) return FireResult.CoolingDown;
            if (Magazine == 0) return FireResult.Empty;

            Magazine--;
            _cooldown += Stats.SecondsPerShot;
            return FireResult.Fired;
        }

        public bool TryStartReload()
        {
            if (IsReloading || Magazine >= Stats.MagazineSize || Reserve == 0) return false;
            IsReloading = true;
            _reloadElapsed = 0f;
            return true;
        }

        /// <summary>Stops a reload without moving any ammunition.</summary>
        public void CancelReload()
        {
            IsReloading = false;
            _reloadElapsed = 0f;
        }

        public void AddReserve(int rounds)
        {
            if (rounds < 0) throw new ArgumentOutOfRangeException(nameof(rounds));
            Reserve += rounds;
        }
    }
}
