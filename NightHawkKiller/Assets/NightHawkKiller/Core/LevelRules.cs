using System;

namespace NightHawkKiller.Core
{
    /// <summary>
    /// How hard one mission is. Every few missions something gets harder: more and cleverer ninjas, faster balls, larger
    /// mazes, and fewer buckets and towels. Nothing gets harder after the fiftieth, so a mission can always be won.
    /// </summary>
    public sealed class LevelRules
    {
        public const int MostNinjas = 20;
        public const int MostBuckets = 8;
        public const int MostTowels = 2;
        /// <summary>The last mission in which the game may help with aiming.</summary>
        public const int LastAimHelp = 20;
        private const int Expert = 20, Hardest = 50;

        // The last mission of each difficulty. Extreme has no last mission.
        private static readonly int[] Ends = { 5, 12, 20, 30 };

        public int Level { get; private set; }
        public Difficulty Difficulty { get; private set; }
        /// <summary>The maze is this many cells wide and high.</summary>
        public int Size { get; private set; }

        /// <summary>How many of each NinjaKind.</summary>
        public int[] Roster { get; private set; }
        public int Ninjas { get; private set; }
        /// <summary>How many may throw at the player at the same time.</summary>
        public int MaxAttackers { get; private set; }
        /// <summary>Seconds in plain view, at mid range, before a ninja is certain.</summary>
        public float DetectSeconds { get; private set; }
        /// <summary>How many others come when one raises the alarm.</summary>
        public int Helpers { get; private set; }
        /// <summary>Metres a second. A step aside is always enough, but it has to come sooner.</summary>
        public float BallSpeed { get; private set; }
        /// <summary>The pause between two attacks, as a share of the longest.</summary>
        public float Rest { get; private set; }

        public int Buckets { get; private set; }
        public int Towels { get; private set; }
        /// <summary>What the pistol gets when every toy is empty, so nobody is ever stuck.</summary>
        public int SpareBalls { get; private set; }

        /// <summary>Whether the player may switch on help with aiming.</summary>
        public bool AimHelp => Level <= LastAimHelp;

        /// <summary>The first mission of a difficulty.</summary>
        public static int FirstOf(Difficulty difficulty) => difficulty == Difficulty.Easy ? 1 : Ends[(int)difficulty - 2] + 1;

        public static LevelRules For(int level)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            int tier = 0;
            while (tier < Ends.Length && level > Ends[tier]) tier++;
            // From the first mission to the twentieth, and from there to the fiftieth.
            float Slide(float first, float expert, float last) => level < Expert ? first + (expert - first) * (level - 1f) / (Expert - 1f)
                : expert + (last - expert) * Math.Min(1f, (level - Expert) / (float)(Hardest - Expert));

            int ninjas = Math.Min(MostNinjas, 10 + level / 3);
            int elites = level < 4 ? 0 : Math.Min(6, 1 + (level - 4) / 6), hunters = Math.Min(8, 1 + level / 4), ambushers = level < 25 ? 3 : 4;
            return new LevelRules
            {
                Level = level,
                Difficulty = (Difficulty)(tier + 1),
                Size = LayoutLibrary.Sizes[tier],
                Ninjas = ninjas,
                Roster = new[] { ninjas - ambushers - hunters - elites, ambushers, hunters, elites },
                MaxAttackers = level < 4 ? 1 : level < 10 ? 2 : level < 20 ? 3 : level < 35 ? 4 : 5,
                Helpers = level < 4 ? 0 : level < 8 ? 1 : level < 14 ? 2 : level < 21 ? 3 : level < 31 ? 4 : 5,
                DetectSeconds = Slide(1.4f, 0.7f, 0.45f),
                BallSpeed = Slide(9f, 12.2f, 14.5f),
                Rest = Slide(1f, 0.68f, 0.45f),
                Buckets = Math.Max(2, MostBuckets - level / 4),
                Towels = level < 6 ? 2 : level < 25 ? 1 : 0,
                SpareBalls = (int)Slide(24f, 12f, 8f)
            };
        }
    }
}
