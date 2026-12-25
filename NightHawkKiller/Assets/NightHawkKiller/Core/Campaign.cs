using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    /// <summary>Missions without an end. Mission 7 is the same maze and the same ninjas for everyone, every time.</summary>
    public static class Campaign
    {
        /// <summary>Nobody gets this far. It only keeps a damaged save file within bounds.</summary>
        public const int Highest = 100000;
        private const uint Seed = 20261224;

        // Only the garden has its cartoon look so far. The other places join when theirs are ready.
        private static readonly Theme[] Tour = { Theme.Garden };

        public static Theme ThemeOf(int level) => Tour[(level - 1) % Tour.Length];

        public static MissionPlan Create(int level, LayoutLibrary library)
        {
            LevelRules rules = LevelRules.For(level);
            return MissionPlanner.Create(LayoutOf(rules, library), rules, (uint)Rng.Mix(Seed + (ulong)level), ThemeOf(level));
        }

        /// <summary>The library first, in a shuffled order without repeating. After that every mission gets a maze nobody has seen.</summary>
        private static LayoutEntry LayoutOf(LevelRules rules, LayoutLibrary library)
        {
            var layouts = new List<LayoutEntry>();
            foreach (LayoutEntry entry in library.Entries) if (entry.Size == rules.Size) layouts.Add(entry);
            Rng.Stream(Seed, (uint)rules.Difficulty).Shuffle(layouts);
            int at = rules.Level - LevelRules.FirstOf(rules.Difficulty);
            return at < layouts.Count ? layouts[at]
                : LayoutLibrary.Fresh(library.Entries.Count + 1 + at - layouts.Count, rules.Size, Rng.Stream(Seed, 5000u + (uint)rules.Level));
        }
    }
}
