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
        [SerializeField] private int magazineSize = 15;
        [SerializeField] private float reloadSeconds = 1.4f;
        [SerializeField] private float effectiveRange = 25f;
        [SerializeField] private float headshotMultiplier = 2f;
        [SerializeField] private bool automatic;
        [SerializeField] private int startingReserve = 45;
        [Tooltip("Above 1 for a shotgun. Damage is per pellet.")]
        [SerializeField] private int pellets = 1;
        [Tooltip("How far it is heard, in metres of corridor")]
        [SerializeField] private float noise = 8f;
        [Tooltip("One ball is enough for a ninja that has not noticed anything")]
        [SerializeField] private bool sneaky = true;
        [Header("Handling, in degrees")]
        [SerializeField] private float hipSpread = 1.2f;
        [SerializeField] private float aimSpread = 0.25f;
        [SerializeField] private float recoilPitch = 1.6f;
        [SerializeField] private float recoilYaw = 0.5f;
        [Tooltip("Field of view while aiming. Smaller zooms further; the hip view is 65.")]
        [SerializeField] private float aimFov = 42f;
        [SerializeField] private bool scoped;
        [Header("Sound")]
        [SerializeField] private AudioClip[] shots;
        [SerializeField] private AudioClip reload;

        public string DisplayName => displayName;
        public int MagazineSize => magazineSize;
        public int StartingReserve => startingReserve;
        public int Pellets => pellets;
        public float Noise => noise;
        public bool Sneaky => sneaky;
        public float HipSpread => hipSpread;
        public float AimSpread => aimSpread;
        public float RecoilPitch => recoilPitch;
        public float RecoilYaw => recoilYaw;
        public float AimFov => aimFov;
        public bool Scoped => scoped;
        public AudioClip[] Shots => shots;
        public AudioClip Reload => reload;

        public WeaponStats CreateStats() => new WeaponStats(damage, roundsPerMinute, magazineSize,
            reloadSeconds, effectiveRange, headshotMultiplier, automatic);
    }
}
