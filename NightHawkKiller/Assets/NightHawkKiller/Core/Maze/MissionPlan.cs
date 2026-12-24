using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    public enum Difficulty { Easy = 1, Normal, Hard, Expert }

    /// <summary>Where a mission takes place. The numbers are part of mission IDs, so they never change.</summary>
    public enum Theme { Fortress = 3, Garden = 11, Villa = 12, Factory = 13, Mall = 14 }

    /// <summary>In the order they are switched through.</summary>
    public enum WeaponKind { Pistol, Uzi, AssaultRifle, Shotgun, Sniper }

    public enum ObstacleKind { AgainstWall, OpenCorner }

    /// <summary>A crate flush against one wall of a cell, or a block on the open corner north-east of it.</summary>
    public readonly struct Obstacle
    {
        public readonly ObstacleKind Kind;
        public readonly int Cell;
        public readonly int Dir;

        public Obstacle(ObstacleKind kind, int cell, int dir)
        {
            Kind = kind;
            Cell = cell;
            Dir = dir;
        }
    }

    public readonly struct WallSpot
    {
        public readonly int Cell;
        public readonly int Dir;
        public WallSpot(int cell, int dir) { Cell = cell; Dir = dir; }
    }

    /// <summary>Everything that varies between two missions on the same layout.</summary>
    public sealed class MissionPlan
    {
        public const int EnemyCount = 10;
        public const int WeaponCount = 3;
        public const int AmmoCount = 8;
        public const int MedkitCount = 2;
        /// <summary>Four steps of 4 m: enemies start at least 15 m of walking away.</summary>
        public const int SafeSteps = 4;

        public string Id { get; internal set; }
        public Theme Theme { get; internal set; }
        public LayoutEntry Entry { get; internal set; }
        public MazeLayout Maze { get; internal set; }
        public Difficulty Difficulty { get; internal set; }
        public uint Seed { get; internal set; }

        public int Entrance { get; internal set; }
        /// <summary>An open direction for the player to face at the start.</summary>
        public int EntranceDir { get; internal set; }
        public int Exit { get; internal set; }
        public List<int> Spawns { get; } = new List<int>();
        /// <summary>The archetype of each enemy, in spawn order.</summary>
        public List<NinjaKind> Kinds { get; } = new List<NinjaKind>();
        /// <summary>Where each enemy walks to and back from, in a straight line from its spawn.</summary>
        public List<int> PatrolEnds { get; } = new List<int>();
        public List<int> WeaponPickups { get; } = new List<int>();
        /// <summary>Which weapon lies at each weapon pickup. All different.</summary>
        public List<WeaponKind> WeaponKinds { get; } = new List<WeaponKind>();
        public List<int> Medkits { get; } = new List<int>();
        public List<int> AmmoPickups { get; } = new List<int>();
        public List<Obstacle> Obstacles { get; } = new List<Obstacle>();
        public List<WallSpot> Lanterns { get; } = new List<WallSpot>();
    }
}
