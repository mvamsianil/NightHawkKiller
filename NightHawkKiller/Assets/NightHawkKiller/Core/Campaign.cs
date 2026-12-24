using System;
using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    /// <summary>The fixed list of levels. Level 7 is the same maze and the same ninjas for everyone, every time.</summary>
    public static class Campaign
    {
        public const int Levels = 40;
        private const uint Seed = 20261224;
        // Last level of each difficulty.
        private static readonly int[] Ends = { 10, 22, 32, Levels };

        // Neighbouring levels never look alike.
        private static readonly Theme[] Tour = { Theme.Garden, Theme.Villa, Theme.Factory, Theme.Mall, Theme.Fortress };

        public static Theme ThemeOf(int level) => Tour[(level - 1) % Tour.Length];

        public static Difficulty DifficultyOf(int level)
        {
            if (level < 1 || level > Levels) throw new ArgumentOutOfRangeException(nameof(level));
            int tier = 0;
            while (level > Ends[tier]) tier++;
            return (Difficulty)(tier + 1);
        }

        public static MissionPlan Create(int level, LayoutLibrary library)
        {
            Difficulty difficulty = DifficultyOf(level);
            int size = MissionPlanner.SizeFor(difficulty);
            var layouts = new List<LayoutEntry>();
            foreach (LayoutEntry entry in library.Entries) if (entry.Size == size) layouts.Add(entry);
            // One shuffle per difficulty, so no layout appears twice in the campaign.
            Rng.Stream(Seed, (uint)difficulty).Shuffle(layouts);
            int first = difficulty == Difficulty.Easy ? 1 : Ends[(int)difficulty - 2] + 1;
            return MissionPlanner.Create(layouts[(level - first) % layouts.Count], difficulty, (uint)Rng.Mix(Seed + (ulong)level), ThemeOf(level));
        }
    }
}
