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
        [SerializeField] private float effectiveRange = 25f;
        [SerializeField] private float headshotMultiplier = 2f;
        [SerializeField] private bool automatic;
        [Tooltip("Color balls that come with the toy")]
        [SerializeField] private int balls = 60;
        [Tooltip("Color balls for this toy in every bucket")]
        [SerializeField] private int bucket = 15;
        [Tooltip("Above 1 for a shotgun. Damage is per pellet.")]
        [SerializeField] private int pellets = 1;
        [Tooltip("How far it is heard, in metres of corridor")]
        [SerializeField] private float noise = 8f;
        [Tooltip("One ball is enough for a ninja that has not noticed anything")]
        [SerializeField] private bool sneaky = true;
        [Header("Handling, in degrees")]
        [SerializeField] private float spread = 1.2f;
        [SerializeField] private float recoilPitch = 1.6f;
        [SerializeField] private float recoilYaw = 0.5f;
        [Header("Sound")]
        [SerializeField] private AudioClip[] shots;

        public string DisplayName => displayName;
        public int Balls => balls;
        public int Bucket => bucket;
        public int Pellets => pellets;
        public float Noise => noise;
        public bool Sneaky => sneaky;
        public float Spread => spread;
        public float RecoilPitch => recoilPitch;
        public float RecoilYaw => recoilYaw;
        public AudioClip[] Shots => shots;

        public WeaponStats CreateStats() => new WeaponStats(damage, roundsPerMinute, effectiveRange, headshotMultiplier, automatic);
    }
}
