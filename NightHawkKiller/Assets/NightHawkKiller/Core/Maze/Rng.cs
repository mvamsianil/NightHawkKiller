using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    /// <summary>SplitMix64. Integer only, so a seed gives the same maze on every device.</summary>
    public sealed class Rng
    {
        private ulong _state;

        public Rng(ulong seed) => _state = seed;

        /// <summary>An independent stream, so changing how one system draws numbers never disturbs another.</summary>
        public static Rng Stream(uint seed, uint stream) => new Rng(Mix(((ulong)stream << 32) | seed));

        public static ulong Mix(ulong z)
        {
            unchecked
            {
                z += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        public uint NextUInt()
        {
            ulong value = Mix(_state);
            unchecked { _state += 0x9E3779B97F4A7C15UL; }
            return (uint)(value >> 32);
        }

        /// <summary>From 0 up to, but not including, max.</summary>
        public int Next(int max) => (int)(((ulong)NextUInt() * (uint)max) >> 32);

        /// <summary>From min to max, both included.</summary>
        public int Range(int min, int max) => min + Next(max - min + 1);

        public bool Chance(int percent) => Next(100) < percent;

        public T Pick<T>(IReadOnlyList<T> items) => items[Next(items.Count)];

        public void Shuffle<T>(IList<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = Next(i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }
    }
}
