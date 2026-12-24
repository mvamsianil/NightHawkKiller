using System;

namespace NightHawkKiller.Core
{
    public enum NinjaKind { Scout, Ambush, Hunter, Elite }

    public enum NinjaState { Idle, Patrol, Investigate, Suspicious, Alert, Chase, Attack, Retreat, Search, Defeated }

    public enum AttackKind { Shuriken, Dash, Slash }

    public sealed class AttackSpec
    {
        public AttackKind Kind { get; }
        public float Damage { get; }
        public int Count { get; }
        public float MinRange { get; }
        public float MaxRange { get; }
        public float Windup { get; }
        public float Active { get; }
        public float Recover { get; }

        public AttackSpec(AttackKind kind, float damage, int count, float minRange, float maxRange,
            float windup, float active, float recover)
        {
            Kind = kind;
            Damage = damage;
            Count = count;
            MinRange = minRange;
            MaxRange = maxRange;
            Windup = windup;
            Active = active;
            Recover = recover;
        }
    }

    /// <summary>What sets each archetype apart. Values from section 5 of the design document.</summary>
    public sealed class NinjaStats
    {
        public NinjaKind Kind { get; private set; }
        public float Health { get; private set; }
        public float PatrolSpeed { get; private set; }
        public float ChaseSpeed { get; private set; }
        public float VisionRange { get; private set; }
        public float VisionAngle { get; private set; }
        /// <summary>In order of preference.</summary>
        public AttackSpec[] Attacks { get; private set; }
        /// <summary>Chance, 0 to 100, of slipping away after an attack.</summary>
        public int RetreatChance { get; private set; }
        /// <summary>How far, in cells, it goes from its post to answer a noise or keep up a chase.</summary>
        public int Leash { get; private set; }

        private static readonly NinjaStats[] All =
        {
            new NinjaStats
            {
                Kind = NinjaKind.Scout, Health = 60f, PatrolSpeed = 2.5f, ChaseSpeed = 5f,
                VisionRange = 22f, VisionAngle = 110f, RetreatChance = 40, Leash = 99,
                Attacks = new[] { new AttackSpec(AttackKind.Shuriken, 8f, 1, 0f, 14f, 0.55f, 0.15f, 1.1f) }
            },
            new NinjaStats
            {
                Kind = NinjaKind.Ambush, Health = 80f, PatrolSpeed = 2.4f, ChaseSpeed = 4.2f,
                VisionRange = 12f, VisionAngle = 140f, RetreatChance = 30, Leash = 5,
                Attacks = new[] { new AttackSpec(AttackKind.Dash, 30f, 1, 0f, 5.5f, 0.6f, 0.35f, 1.4f) }
            },
            new NinjaStats
            {
                Kind = NinjaKind.Hunter, Health = 110f, PatrolSpeed = 2.2f, ChaseSpeed = 4.6f,
                VisionRange = 18f, VisionAngle = 100f, RetreatChance = 10, Leash = 99,
                Attacks = new[]
                {
                    new AttackSpec(AttackKind.Slash, 20f, 1, 0f, 2.2f, 0.5f, 0.15f, 0.9f),
                    new AttackSpec(AttackKind.Shuriken, 8f, 3, 4f, 13f, 0.6f, 0.5f, 1.5f)
                }
            },
            new NinjaStats
            {
                Kind = NinjaKind.Elite, Health = 180f, PatrolSpeed = 2f, ChaseSpeed = 4.4f,
                VisionRange = 20f, VisionAngle = 120f, RetreatChance = 45, Leash = 8,
                Attacks = new[] { new AttackSpec(AttackKind.Slash, 25f, 1, 0f, 2.4f, 0.5f, 0.15f, 1.2f) }
            }
        };

        public static NinjaStats For(NinjaKind kind) => All[(int)kind];
    }

    public sealed class DifficultyRules
    {
        public int[] Roster { get; private set; }
        public int MaxAttackers { get; private set; }
        /// <summary>Seconds in plain view, at mid range, before a ninja is certain.</summary>
        public float DetectSeconds { get; private set; }
        /// <summary>How many others come when one raises the alarm.</summary>
        public int Helpers { get; private set; }

        private static readonly DifficultyRules[] All =
        {
            new DifficultyRules { Roster = new[] { 6, 3, 1, 0 }, MaxAttackers = 1, DetectSeconds = 1.6f, Helpers = 0 },
            new DifficultyRules { Roster = new[] { 4, 3, 2, 1 }, MaxAttackers = 2, DetectSeconds = 1.1f, Helpers = 1 },
            new DifficultyRules { Roster = new[] { 3, 3, 2, 2 }, MaxAttackers = 3, DetectSeconds = 0.8f, Helpers = 2 },
            new DifficultyRules { Roster = new[] { 2, 3, 3, 2 }, MaxAttackers = 3, DetectSeconds = 0.6f, Helpers = 3 }
        };

        public static DifficultyRules For(Difficulty difficulty) => All[(int)difficulty - 1];
    }
}
