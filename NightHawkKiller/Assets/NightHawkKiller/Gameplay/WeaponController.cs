using System;
using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    [DefaultExecutionOrder(10)]
    public sealed class WeaponController : MonoBehaviour
    {
        private const float MaxRange = 120f;

        [Tooltip("In the order of WeaponKind")]
        [SerializeField] private WeaponDefinition[] arsenal;
        [SerializeField] private PlayerInputState input;
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform view;
        [SerializeField] private Transform muzzle;
        [SerializeField] private ImpactEffects impacts;
        [SerializeField] private bool autoReload = true;

        private const float SwitchSeconds = 0.45f;

        private Weapon[] _carried;
        private Weapon _weapon;
        private bool _wantsSilencer;
        private float _switching;

        public Weapon Weapon => _weapon;
        public WeaponKind Kind { get; private set; }
        public WeaponDefinition Definition => arsenal[(int)Kind];
        public bool Silenced => _wantsSilencer && Definition.TakesSilencer;
        /// <summary>1 just after a switch, falling to 0 when the new weapon is ready.</summary>
        public float SwitchProgress => _switching / SwitchSeconds;
        public int CarriedCount { get; private set; }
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
        public event Action WeaponChanged;
        public event Action SilentKill;
        /// <summary>Arguments: killed, headshot.</summary>
        public event Action<bool, bool> HitConfirmed;

        private void Awake() => ResetForMission();

        public bool Has(WeaponKind kind) => _carried[(int)kind] != null;
        public WeaponDefinition DefinitionOf(WeaponKind kind) => arsenal[(int)kind];

        /// <summary>True when no carried weapon has a single round left.</summary>
        public bool AllDry
        {
            get
            {
                foreach (Weapon weapon in _carried) if (weapon != null && !weapon.IsDry) return false;
                return true;
            }
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f || player.Frozen) return;

            if (input.SwitchPressed) Next(false);
            if ((_switching = Mathf.Max(0f, _switching - Time.deltaTime)) > 0f) return;
            if (input.FirePressed && _weapon.IsDry && Next(true)) return;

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
                _wantsSilencer = !_wantsSilencer;
                SilencerChanged?.Invoke();
            }

            if (_weapon.Stats.Automatic ? input.FireHeld || input.FirePressed : input.FirePressed) PullTrigger();

            bool wantsReload = input.ReloadPressed || (autoReload && _weapon.Magazine == 0);
            if (wantsReload && !player.IsSprinting && _weapon.TryStartReload()) ReloadStarted?.Invoke();
        }

        /// <summary>The pistol with a full magazine, and fresh statistics for a new mission.</summary>
        public void ResetForMission()
        {
            _carried = new Weapon[arsenal.Length];
            _carried[0] = new Weapon(arsenal[0].CreateStats(), arsenal[0].StartingReserve);
            Restore(WeaponKind.Pistol, 0, 0, false);
        }

        /// <summary>The state a mission was left in.</summary>
        public void ResetForMission(MissionSnapshot saved)
        {
            _carried = new Weapon[arsenal.Length];
            _carried[0] = new Weapon(arsenal[0].CreateStats(), saved.magazine, saved.reserve);
            foreach (CarriedWeapon weapon in saved.weapons)
                _carried[weapon.kind] = new Weapon(arsenal[weapon.kind].CreateStats(), weapon.magazine, weapon.reserve);
            var kind = (WeaponKind)saved.equipped;
            Restore(Has(kind) ? kind : WeaponKind.Pistol, saved.shotsFired, saved.shotsHit, saved.silenced);
        }

        public void WriteTo(MissionSnapshot saved)
        {
            saved.magazine = _carried[0].Magazine;
            saved.reserve = _carried[0].Reserve;
            saved.shotsFired = ShotsFired;
            saved.shotsHit = ShotsHit;
            saved.silenced = _wantsSilencer;
            saved.equipped = (int)Kind;
            saved.weapons.Clear();
            for (int i = 0; i < _carried.Length; i++)
                if (_carried[i] != null) saved.weapons.Add(new CarriedWeapon { kind = i, magazine = _carried[i].Magazine, reserve = _carried[i].Reserve });
        }

        /// <summary>Takes a weapon into the hands. One that is already carried gives its ammunition instead.</summary>
        public void Collect(WeaponKind kind)
        {
            WeaponDefinition found = arsenal[(int)kind];
            if (Has(kind))
            {
                _carried[(int)kind].AddReserve(found.StartingReserve);
                AmmoChanged?.Invoke();
                return;
            }
            _carried[(int)kind] = new Weapon(found.CreateStats(), found.StartingReserve);
            CarriedCount++;
            Equip(kind, true);
        }

        /// <summary>One magazine for every weapon carried.</summary>
        public void CollectAmmo()
        {
            for (int i = 0; i < _carried.Length; i++) _carried[i]?.AddReserve(arsenal[i].MagazineSize);
            AmmoChanged?.Invoke();
        }

        /// <summary>Tops the pistol up to a number of rounds, so nobody is ever left without a shot.</summary>
        public void EnsurePistolRounds(int rounds)
        {
            int missing = rounds - _carried[0].Magazine - _carried[0].Reserve;
            if (missing <= 0) return;
            _carried[0].AddReserve(missing);
            AmmoChanged?.Invoke();
        }

        private bool Next(bool loadedOnly)
        {
            for (int step = 1; step < _carried.Length; step++)
            {
                int at = ((int)Kind + step) % _carried.Length;
                if (_carried[at] == null || loadedOnly && _carried[at].IsDry) continue;
                Equip((WeaponKind)at, true);
                return true;
            }
            return false;
        }

        private void Equip(WeaponKind kind, bool takesTime)
        {
            if (_weapon != null && _weapon.IsReloading)
            {
                _weapon.CancelReload();
                ReloadEnded?.Invoke();
            }
            Kind = kind;
            _weapon = _carried[(int)kind];
            _switching = takesTime ? SwitchSeconds : 0f;
            player.AimFov = Definition.AimFov;
            WeaponChanged?.Invoke();
            SilencerChanged?.Invoke();
            AmmoChanged?.Invoke();
        }

        private void Restore(WeaponKind kind, int fired, int hit, bool silenced)
        {
            ShotsFired = fired;
            ShotsHit = hit;
            _wantsSilencer = silenced;
            CarriedCount = 0;
            foreach (Weapon weapon in _carried) if (weapon != null) CarriedCount++;
            player.StopAiming();
            Equip(kind, false);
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
            float spread = player.IsAiming ? Definition.AimSpread : Definition.HipSpread;
            bool landed = false, killed = false, head = false, silentKill = false;
            for (int pellet = 0; pellet < Definition.Pellets; pellet++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * spread;
                Vector3 direction = view.rotation * Quaternion.Euler(-offset.y, offset.x, 0f) * Vector3.forward;
                if (!TryHit(direction, out RaycastHit hit)) continue;
                bool target = hit.collider.TryGetComponent(out Hitbox box);
                if (target && box.Owner.IsAlive)
                {
                    float distance = Vector3.Distance(view.position, hit.point);
                    bool silent = Silenced && box.Owner.Unaware;
                    bool down = box.Owner.ApplyDamage(silent ? box.Owner.Health : _weapon.Stats.DamageAt(distance, box.IsHead));
                    landed = true;
                    killed |= down;
                    head |= box.IsHead;
                    silentKill |= down && silent;
                }
                if (impacts != null) impacts.Play(hit.point, hit.normal, target);
            }
            if (landed)
            {
                ShotsHit++; // A shot counts once, however many pellets land.
                HitConfirmed?.Invoke(killed, head);
                if (silentKill) SilentKill?.Invoke();
            }

            player.AddRecoil(Definition.RecoilPitch, UnityEngine.Random.Range(-Definition.RecoilYaw, Definition.RecoilYaw));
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
