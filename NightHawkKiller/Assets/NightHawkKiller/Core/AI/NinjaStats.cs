using System;

namespace NightHawkKiller.Core
{
    public enum NinjaKind { Scout, Ambush, Hunter, Elite }

    public enum NinjaState { Idle, Patrol, Investigate, Suspicious, Alert, Chase, Attack, Retreat, Search, Defeated }

    /// <summary>A volley of colour balls. Nobody hits or stabs in this game.</summary>
    public sealed class AttackSpec
    {
        /// <summary>How much paint one ball puts on the player, out of 100.</summary>
        public float Damage { get; }
        public int Count { get; }
        public float MinRange { get; }
        public float MaxRange { get; }
        public float Windup { get; }
        public float Active { get; }
        public float Recover { get; }

        public AttackSpec(float damage, int count, float minRange, float maxRange,
            float windup, float active, float recover)
        {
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
                Kind = NinjaKind.Scout, Health = 50f, PatrolSpeed = 2.5f, ChaseSpeed = 5f,
                VisionRange = 22f, VisionAngle = 110f, RetreatChance = 40, Leash = 99,
                Attacks = new[] { new AttackSpec(12f, 1, 0f, 13f, 0.7f, 0.15f, 1.4f) }
            },
            new NinjaStats
            {
                Kind = NinjaKind.Ambush, Health = 50f, PatrolSpeed = 2.4f, ChaseSpeed = 4.2f,
                VisionRange = 12f, VisionAngle = 140f, RetreatChance = 30, Leash = 5,
                Attacks = new[] { new AttackSpec(11f, 2, 0f, 8f, 0.65f, 0.35f, 1.5f) }
            },
            new NinjaStats
            {
                Kind = NinjaKind.Hunter, Health = 75f, PatrolSpeed = 2.2f, ChaseSpeed = 4.6f,
                VisionRange = 18f, VisionAngle = 100f, RetreatChance = 10, Leash = 99,
                Attacks = new[] { new AttackSpec(9f, 3, 0f, 12f, 0.7f, 0.6f, 1.7f) }
            },
            new NinjaStats
            {
                Kind = NinjaKind.Elite, Health = 125f, PatrolSpeed = 2f, ChaseSpeed = 4.4f,
                VisionRange = 20f, VisionAngle = 120f, RetreatChance = 45, Leash = 8,
                Attacks = new[] { new AttackSpec(9f, 4, 0f, 12f, 0.65f, 0.8f, 1.6f) }
            }
        };

        public static NinjaStats For(NinjaKind kind) => All[(int)kind];
    }
}
