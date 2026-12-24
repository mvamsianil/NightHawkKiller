using System;
using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    /// <summary>A mission left in the middle, enough to put everything back.</summary>
    [Serializable]
    public sealed class MissionSnapshot
    {
        public int level;
        public int lives;
        public List<int> defeated = new List<int>();
        public float health;
        public float damageTaken;
        public int magazine;
        public int reserve;
        public int shotsFired;
        public int shotsHit;
        public bool silenced;
        public float seconds;
        public int cell;
        public float yaw;
    }

    /// <summary>Everything that survives closing the game.</summary>
    [Serializable]
    public sealed class GameProgress
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int currentLevel = 1;
        public int unlocked = 1;
        public List<int> completed = new List<int>();
        public List<int> skipped = new List<int>();
        public int volume = 10;
        public bool muted;
        public bool hasMission;
        public MissionSnapshot mission = new MissionSnapshot();

        public bool IsUnlocked(int level) => level >= 1 && level <= unlocked;
        public bool IsCompleted(int level) => completed.Contains(level);

        public void Complete(int level)
        {
            if (!completed.Contains(level)) completed.Add(level);
            skipped.Remove(level);
            Unlock(level + 1);
        }

        /// <summary>Opens the next level without counting this one as done.</summary>
        public void Skip(int level)
        {
            if (!completed.Contains(level) && !skipped.Contains(level)) skipped.Add(level);
            Unlock(level + 1);
        }

        private void Unlock(int level) => unlocked = Math.Max(unlocked, Math.Min(level, Campaign.Levels));

        /// <summary>Repairs anything out of range, so a damaged file can never break the game.</summary>
        public void Repair()
        {
            version = CurrentVersion;
            unlocked = Clamp(unlocked, 1, Campaign.Levels);
            currentLevel = Clamp(currentLevel, 1, unlocked);
            volume = Clamp(volume, 0, 10);
            completed ??= new List<int>();
            skipped ??= new List<int>();
            completed = Valid(completed, Campaign.Levels, 1);
            skipped = Valid(skipped, Campaign.Levels, 1);
            mission ??= new MissionSnapshot();
            mission.defeated ??= new List<int>();
            mission.defeated = Valid(mission.defeated, MissionPlan.EnemyCount - 1, 0);
            mission.magazine = Math.Max(0, mission.magazine);
            mission.reserve = Math.Max(0, mission.reserve);
            if (!IsUnlocked(mission.level) || mission.lives < 1 || mission.lives > MissionFlow.StartingLives) hasMission = false;
        }

        private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));

        private static List<int> Valid(List<int> items, int max, int min)
        {
            var result = new List<int>();
            foreach (int item in items) if (item >= min && item <= max && !result.Contains(item)) result.Add(item);
            return result;
        }
    }
}
