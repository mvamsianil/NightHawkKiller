using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    [CreateAssetMenu(menuName = "NightHawkKiller/Weapon")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "Pistol";
        [SerializeField] private float damage = 25f;
        [SerializeField] private float roundsPerMinute = 300f;
        [SerializeField] private int magazineSize = 12;
        [SerializeField] private float reloadSeconds = 1.4f;
        [SerializeField] private float effectiveRange = 25f;
        [SerializeField] private float headshotMultiplier = 2f;
        [SerializeField] private bool automatic;
        [SerializeField] private int startingReserve = 48;
        [Header("Handling, in degrees")]
        [SerializeField] private float hipSpread = 1.2f;
        [SerializeField] private float aimSpread = 0.25f;
        [SerializeField] private float recoilPitch = 1.6f;
        [SerializeField] private float recoilYaw = 0.5f;

        public string DisplayName => displayName;
        public int StartingReserve => startingReserve;
        public float HipSpread => hipSpread;
        public float AimSpread => aimSpread;
        public float RecoilPitch => recoilPitch;
        public float RecoilYaw => recoilYaw;

        public WeaponStats CreateStats() => new WeaponStats(damage, roundsPerMinute, magazineSize,
            reloadSeconds, effectiveRange, headshotMultiplier, automatic);
    }
}
