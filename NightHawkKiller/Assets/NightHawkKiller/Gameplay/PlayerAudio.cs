using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace NightHawkKiller.Gameplay
{
    /// <summary>What the player hears of their own actions, and the place around them.</summary>
    public sealed class PlayerAudio : MonoBehaviour
    {
        private const int Rate = 44100;

        [SerializeField] private AudioSource source;
        [Tooltip("Separate, because every step has a slightly different pitch")]
        [SerializeField] private AudioSource feet;
        [SerializeField] private AudioSource ambience;
        [SerializeField] private WeaponController weapon;
        [SerializeField] private PlayerController player;
        [SerializeField] private AudioClip[] steps;
        [SerializeField] private AudioClip silenced, dry, change, pickup, heal;

        private AudioClip _hit, _hurt;
        private float _distance;
        private int _lastStep;
        private bool _wasGrounded = true;

        private void Awake()
        {
            var noise = new System.Random(7);
            float Noise() => (float)(noise.NextDouble() * 2.0 - 1.0);
            _hurt = Create("Hurt", 0.25f, t => (Noise() * 0.3f + Mathf.Sin(2f * Mathf.PI * (150f - 220f * t) * t)) * Mathf.Exp(-t * 14f) * 0.8f);
            _hit = Create("Hit", 0.07f, t => Mathf.Sin(2f * Mathf.PI * 1500f * t) * Mathf.Exp(-t * 60f) * 0.5f);
        }

        private void OnEnable()
        {
            weapon.Fired += PlayShot;
            weapon.DryFired += PlayDry;
            weapon.ReloadStarted += PlayReload;
            weapon.WeaponChanged += PlayChange;
            weapon.HitConfirmed += PlayHit;
        }

        private void OnDisable()
        {
            weapon.Fired -= PlayShot;
            weapon.DryFired -= PlayDry;
            weapon.ReloadStarted -= PlayReload;
            weapon.WeaponChanged -= PlayChange;
            weapon.HitConfirmed -= PlayHit;
        }

        /// <summary>The ground underfoot and the air around, for the place the player is in.</summary>
        public void Enter(AudioClip[] footsteps, AudioClip around)
        {
            steps = footsteps;
            ambience.clip = around;
            ambience.Play();
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            bool landed = player.IsGrounded && !_wasGrounded;
            _wasGrounded = player.IsGrounded;
            if (!player.IsGrounded) return;
            _distance += player.PlanarSpeed * Time.deltaTime;
            float stride = player.IsSprinting ? 2.15f : player.IsCrouching ? 1.2f : 1.75f;
            if (!landed && _distance < stride) return;
            _distance = 0f;
            // Never the same recording twice in a row.
            _lastStep = (_lastStep + Random.Range(1, steps.Length)) % steps.Length;
            feet.pitch = Random.Range(0.94f, 1.06f);
            feet.PlayOneShot(steps[_lastStep], (player.IsCrouching ? 0.16f : player.IsSprinting || landed ? 0.75f : 0.45f) * Random.Range(0.85f, 1f));
        }

        public void PlayHurt() => source.PlayOneShot(_hurt);
        public void PlayPickup() => source.PlayOneShot(pickup, 0.8f);
        public void PlayHeal() => source.PlayOneShot(heal, 0.9f);
        /// <summary>A menu button.</summary>
        public void PlayTap() => source.PlayOneShot(change, 0.3f);

        private void PlayShot()
        {
            AudioClip[] shots = weapon.Definition.Shots;
            if (weapon.Silenced) source.PlayOneShot(silenced, 0.55f);
            else source.PlayOneShot(shots[Random.Range(0, shots.Length)], 0.85f);
        }

        private void PlayDry() => source.PlayOneShot(dry, 0.7f);
        private void PlayReload() => source.PlayOneShot(weapon.Definition.Reload, 0.7f);
        private void PlayChange() { if (weapon.SwitchProgress > 0f) source.PlayOneShot(change, 0.6f); }
        private void PlayHit(bool killed, bool head) => source.PlayOneShot(_hit, killed || head ? 0.8f : 0.45f);

        public static AudioClip Create(string clipName, float seconds, Func<float, float> wave)
        {
            var data = new float[Mathf.CeilToInt(seconds * Rate)];
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(wave(i / (float)Rate), -1f, 1f);
            AudioClip clip = AudioClip.Create(clipName, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
