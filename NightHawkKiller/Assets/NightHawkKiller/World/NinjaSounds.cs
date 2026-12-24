using NightHawkKiller.Gameplay;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>Temporary synthesized ninja sounds. Recorded audio replaces these in Milestone 10.</summary>
    public static class NinjaSounds
    {
        public static AudioClip Notice { get; private set; }
        public static AudioClip Alert { get; private set; }
        public static AudioClip Windup { get; private set; }
        public static AudioClip Throw { get; private set; }
        public static AudioClip Slash { get; private set; }
        private static AudioClip[] _steps;
        private static int _lastStep;
        public static AudioClip Vanish { get; private set; }
        public static AudioClip Breath { get; private set; }

        /// <summary>The ninjas walk on the same ground as the player.</summary>
        public static void Walk(AudioClip[] steps) => _steps = steps;

        /// <summary>Never the same recording twice in a row.</summary>
        public static AudioClip NextStep() => _steps[_lastStep = (_lastStep + Random.Range(1, _steps.Length)) % _steps.Length];

        public static void Prepare()
        {
            if (Notice != null) return;
            var random = new System.Random(19);
            float Noise() => (float)(random.NextDouble() * 2.0 - 1.0);
            float Tone(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);

            Notice = PlayerAudio.Create("Notice", 0.25f, t => (Tone(620f, t) + 0.4f * Tone(1240f, t)) * Mathf.Exp(-t * 28f) * 0.5f);
            Alert = PlayerAudio.Create("Alert", 0.6f, t =>
                (Tone(2100f, t) + 0.7f * Tone(3170f, t) + 0.4f * Tone(4730f, t)) * Mathf.Exp(-t * 9f) * 0.22f
                + Tone(82f, t) * Mathf.Exp(-t * 12f) * 0.7f);
            Windup = PlayerAudio.Create("Windup", 0.45f, t => (Tone(300f + 900f * t, t) * 0.35f + Noise() * 0.25f) * (t / 0.45f) * 0.8f);
            Throw = PlayerAudio.Create("Throw", 0.2f, t => Noise() * Mathf.Sin(Mathf.PI * t / 0.2f) * (0.5f + 0.5f * Tone(38f, t)) * 0.6f);
            Slash = PlayerAudio.Create("Slash", 0.25f, t => Noise() * Mathf.Sin(Mathf.PI * t / 0.25f) * 0.6f + Tone(2600f, t) * Mathf.Exp(-t * 20f) * 0.15f);
            Vanish = PlayerAudio.Create("Vanish", 0.5f, t => Noise() * Mathf.Exp(-t * 7f) * Mathf.Min(1f, t * 40f) * 0.35f);
            Breath = PlayerAudio.Create("Breath", 1f, t => Noise() * Mathf.Pow(Mathf.Sin(Mathf.PI * t), 2f) * 0.12f);
        }
    }
}
