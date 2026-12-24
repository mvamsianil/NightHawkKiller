using System;
using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    [DefaultExecutionOrder(10)]
    public sealed class WeaponController : MonoBehaviour
    {
        private const float MaxRange = 120f;

        [SerializeField] private WeaponDefinition definition;
        [SerializeField] private PlayerInputState input;
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform view;
        [SerializeField] private Transform muzzle;
        [SerializeField] private ImpactEffects impacts;
        [SerializeField] private bool autoReload = true;

        private Weapon _weapon;

        public Weapon Weapon => _weapon;
        public WeaponDefinition Definition => definition;
        public bool Silenced { get; private set; }
        /// <summary>How far a shot is heard, in metres of corridor.</summary>
        public float ShotNoise => Silenced ? 5f : 30f;
        public int ShotsFired { get; private set; }
        public int ShotsHit { get; private set; }

        public event Action Fired;
        public event Action DryFired;
        public event Action ReloadStarted;
        public event Action ReloadEnded;
        public event Action AmmoChanged;
        public event Action SilencerChanged;
        public event Action SilentKill;
        /// <summary>Arguments: killed, headshot.</summary>
        public event Action<bool, bool> HitConfirmed;

        private void Awake() => _weapon = new Weapon(definition.CreateStats(), definition.StartingReserve);

        private void Update()
        {
            if (Time.deltaTime <= 0f || player.Frozen) return;

            if (_weapon.Tick(Time.deltaTime))
            {
                ReloadEnded?.Invoke();
                AmmoChanged?.Invoke();
            }

            if (player.IsSprinting && _weapon.IsReloading)
            {
                _weapon.CancelReload();
                ReloadEnded?.Invoke();
            }

            if (input.SilencerPressed)
            {
                Silenced = !Silenced;
                SilencerChanged?.Invoke();
            }

            if (_weapon.Stats.Automatic ? input.FireHeld || input.FirePressed : input.FirePressed) PullTrigger();

            bool wantsReload = input.ReloadPressed || (autoReload && _weapon.Magazine == 0);
            if (wantsReload && !player.IsSprinting && _weapon.TryStartReload()) ReloadStarted?.Invoke();
        }

        /// <summary>A full magazine and fresh statistics for a new mission.</summary>
        public void ResetForMission() =>
            Restore(new Weapon(definition.CreateStats(), definition.StartingReserve), 0, 0, false);

        /// <summary>The state a mission was left in.</summary>
        public void ResetForMission(MissionSnapshot saved) =>
            Restore(new Weapon(definition.CreateStats(), saved.magazine, saved.reserve), saved.shotsFired, saved.shotsHit, saved.silenced);

        private void Restore(Weapon weapon, int fired, int hit, bool silenced)
        {
            _weapon = weapon;
            ShotsFired = fired;
            ShotsHit = hit;
            Silenced = silenced;
            SilencerChanged?.Invoke();
            ReloadEnded?.Invoke();
            AmmoChanged?.Invoke();
        }

        public void AddReserve(int rounds)
        {
            _weapon.AddReserve(rounds);
            AmmoChanged?.Invoke();
        }

        private void PullTrigger()
        {
            switch (_weapon.TryFire())
            {
                case FireResult.Fired: Shoot(); break;
                case FireResult.Empty: DryFired?.Invoke(); break;
            }
        }

        private void Shoot()
        {
            ShotsFired++;
            float spread = player.IsAiming ? definition.AimSpread : definition.HipSpread;
            Vector2 offset = UnityEngine.Random.insideUnitCircle * spread;
            Vector3 direction = view.rotation * Quaternion.Euler(-offset.y, offset.x, 0f) * Vector3.forward;

            if (TryHit(direction, out RaycastHit hit))
            {
                bool living = false;
                if (hit.collider.TryGetComponent(out Hitbox box) && box.Owner.IsAlive)
                {
                    living = true;
                    ShotsHit++;
                    float distance = Vector3.Distance(view.position, hit.point);
                    bool silent = Silenced && box.Owner.Unaware;
                    bool killed = box.Owner.ApplyDamage(silent ? box.Owner.Health : _weapon.Stats.DamageAt(distance, box.IsHead));
                    HitConfirmed?.Invoke(killed, box.IsHead);
                    if (killed && silent) SilentKill?.Invoke();
                }
                if (impacts != null) impacts.Play(hit.point, hit.normal, living || box != null);
            }

            player.AddRecoil(definition.RecoilPitch,
                UnityEngine.Random.Range(-definition.RecoilYaw, definition.RecoilYaw));
            Fired?.Invoke();
            AmmoChanged?.Invoke();
        }

        /// <summary>
        /// Aims from the camera, then confirms the gun itself has a clear path, so shots
        /// cannot pass through a corner the barrel is behind.
        /// </summary>
        private bool TryHit(Vector3 direction, out RaycastHit hit)
        {
            const int mask = Physics.DefaultRaycastLayers;
            const QueryTriggerInteraction ignore = QueryTriggerInteraction.Ignore;

            if (Physics.Linecast(view.position, muzzle.position, out hit, mask, ignore)) return true;

            bool found = Physics.Raycast(view.position, direction, out hit, MaxRange, mask, ignore);
            Vector3 end = found ? hit.point : view.position + direction * MaxRange;
            Vector3 path = end - muzzle.position;
            // A target closer than the muzzle is behind it; the camera ray is already right.
            if (Vector3.Dot(path, direction) <= 0f) return found;

            if (Physics.Raycast(muzzle.position, path.normalized, out RaycastHit blocked,
                    path.magnitude - 0.02f, mask, ignore))
            {
                hit = blocked;
                return true;
            }
            return found;
        }
    }
}
