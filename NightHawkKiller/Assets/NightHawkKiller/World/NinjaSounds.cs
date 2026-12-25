using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>Everything a ninja says: giggles, gasps and soft pops, made by tools/build_kids_sounds.py.</summary>
    public sealed class NinjaSounds : MonoBehaviour
    {
        [SerializeField] private AudioClip notice, surprise, windup, toss, tagged, puff, hum;
        [SerializeField] private AudioClip[] giggles;

        private static NinjaSounds _voices;
        private static AudioClip[] _steps;
        private static int _lastStep, _lastGiggle;

        public static AudioClip Notice => _voices.notice;
        public static AudioClip Alert => _voices.surprise;
        public static AudioClip Windup => _voices.windup;
        public static AudioClip Throw => _voices.toss;
        public static AudioClip Tagged => _voices.tagged;
        public static AudioClip Vanish => _voices.puff;
        /// <summary>One that hides cannot help humming a little.</summary>
        public static AudioClip Breath => _voices.hum;

        public void Use() => _voices = this;

        /// <summary>The ninjas walk on the same ground as the player.</summary>
        public static void Walk(AudioClip[] steps) => _steps = steps;

        /// <summary>Never the same recording twice in a row.</summary>
        public static AudioClip NextStep() => Next(_steps, ref _lastStep);

        public static AudioClip Giggle() => Next(_voices.giggles, ref _lastGiggle);

        private static AudioClip Next(AudioClip[] clips, ref int last) => clips[last = (last + Random.Range(1, clips.Length)) % clips.Length];
    }
}
