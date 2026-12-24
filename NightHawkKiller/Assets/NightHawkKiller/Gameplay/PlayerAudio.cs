using System;
using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>Temporary synthesized sounds. Recorded audio replaces these in Milestone 10.</summary>
    public sealed class PlayerAudio : MonoBehaviour
    {
        private const int Rate = 44100;

        [SerializeField] private AudioSource source;
        [SerializeField] private WeaponController weapon;
        [SerializeField] private PlayerController player;

        private AudioClip _shot, _click, _step, _hit, _hurt, _silenced;
        private float _distance;

        private void Awake()
        {
            var noise = new System.Random(7);
            float Noise() => (float)(noise.NextDouble() * 2.0 - 1.0);
            _hurt = Create("Hurt", 0.25f, t => (Noise() * 0.3f + Mathf.Sin(2f * Mathf.PI * (150f - 220f * t) * t)) * Mathf.Exp(-t * 14f) * 0.8f);
            _shot = Create("Shot", 0.28f, t =>
                Noise() * Mathf.Exp(-t * 26f) * 0.7f + Mathf.Sin(2f * Mathf.PI * 95f * t) * Mathf.Exp(-t * 18f) * 0.6f);
            _silenced = Create("Silenced", 0.14f, t => Noise() * Mathf.Exp(-t * 45f) * 0.35f + Mathf.Sin(2f * Mathf.PI * 180f * t) * Mathf.Exp(-t * 60f) * 0.25f);
            _click = Create("Click", 0.05f, t => Noise() * Mathf.Exp(-t * 120f) * 0.6f);
            _step = Create("Step", 0.12f, t =>
                (Noise() * 0.25f + Mathf.Sin(2f * Mathf.PI * 70f * t)) * Mathf.Exp(-t * 45f) * 0.5f);
            _hit = Create("Hit", 0.07f, t => Mathf.Sin(2f * Mathf.PI * 1500f * t) * Mathf.Exp(-t * 60f) * 0.5f);
        }

        private void OnEnable()
        {
            weapon.Fired += PlayShot;
            weapon.DryFired += PlayClick;
            weapon.ReloadStarted += PlayClick;
            weapon.ReloadEnded += PlayClick;
            weapon.HitConfirmed += PlayHit;
        }

        private void OnDisable()
        {
            weapon.Fired -= PlayShot;
            weapon.DryFired -= PlayClick;
            weapon.ReloadStarted -= PlayClick;
            weapon.ReloadEnded -= PlayClick;
            weapon.HitConfirmed -= PlayHit;
        }

        private void Update()
        {
            if (!player.IsGrounded) return;
            _distance += player.PlanarSpeed * Time.deltaTime;
            if (_distance < (player.IsSprinting ? 2.3f : 1.8f)) return;
            _distance = 0f;
            source.PlayOneShot(_step, player.IsCrouching ? 0.12f : player.IsSprinting ? 0.8f : 0.45f);
        }

        public void PlayHurt() => source.PlayOneShot(_hurt);
        private void PlayShot() => source.PlayOneShot(weapon.Silenced ? _silenced : _shot, weapon.Silenced ? 0.5f : 0.9f);
        private void PlayClick() => source.PlayOneShot(_click, 0.7f);
        private void PlayHit(bool killed, bool head) => source.PlayOneShot(_hit, killed || head ? 1f : 0.6f);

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
