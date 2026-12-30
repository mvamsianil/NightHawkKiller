using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    /// <summary>Missions without an end. Mission 7 is the same maze and the same ninjas for everyone, every time.</summary>
    public static class Campaign
    {
        /// <summary>Nobody gets this far. It only keeps a damaged save file within bounds.</summary>
        public const int Highest = 100000;
        private const uint Seed = 20261224;

        /// <summary>Every mission is in another place than the one before.</summary>
        public static readonly Theme[] Tour = { Theme.Garden, Theme.Courtyard, Theme.Market, Theme.Street, Theme.Jungle, Theme.Mountains };

        public static Theme ThemeOf(int level) => Tour[(level - 1) % Tour.Length];

        public static MissionPlan Create(int level, LayoutLibrary library)
        {
            LevelRules rules = LevelRules.For(level);
            return MissionPlanner.Create(LayoutOf(rules, library, ThemeOf(level)), rules, (uint)Rng.Mix(Seed + (ulong)level), ThemeOf(level));
        }

        /// <summary>Each place has its own kind of paths. The garden, which came first, has eight kinds of hedge maze.</summary>
        public static MazeFamily[] FamiliesOf(Theme theme) => theme switch
        {
            Theme.Courtyard => new[] { MazeFamily.Courtyards },
            Theme.Market => new[] { MazeFamily.Lanes },
            Theme.Street => new[] { MazeFamily.Blocks },
            Theme.Jungle => new[] { MazeFamily.Trails },
            Theme.Mountains => new[] { MazeFamily.Ledges },
            _ => new[] { MazeFamily.Backtracker, MazeFamily.Prim, MazeFamily.Braided, MazeFamily.Rooms, MazeFamily.Ring, MazeFamily.Cavern, MazeFamily.Hub, MazeFamily.Hybrid }
        };

        /// <summary>The library first, in a shuffled order without repeating. After that every mission gets a maze nobody has seen.</summary>
        private static LayoutEntry LayoutOf(LevelRules rules, LayoutLibrary library, Theme theme)
        {
            MazeFamily[] families = FamiliesOf(theme);
            var layouts = new List<LayoutEntry>();
            foreach (LayoutEntry entry in library.Entries) if (entry.Size == rules.Size && System.Array.IndexOf(families, entry.Family) >= 0) layouts.Add(entry);
            Rng.Stream(Seed, (uint)rules.Difficulty * 100u + (uint)theme).Shuffle(layouts);
            int visit = (rules.Level - LevelRules.FirstOf(rules.Difficulty)) / Tour.Length; // How often this difficulty was here before.
            return visit < layouts.Count ? layouts[visit]
                : LayoutLibrary.Fresh(library.Entries.Count + rules.Level, rules.Size, families, Rng.Stream(Seed, 5000u + (uint)rules.Level));
        }
    }
}
