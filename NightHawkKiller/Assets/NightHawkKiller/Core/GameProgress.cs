using System;
using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    [Serializable]
    public sealed class CarriedWeapon
    {
        public int kind;
        public int balls;
    }

    /// <summary>A mission left in the middle, enough to put everything back.</summary>
    [Serializable]
    public sealed class MissionSnapshot
    {
        public int level;
        public List<int> defeated = new List<int>();
        public float health;
        public int shotsFired;
        public int shotsHit;
        public float seconds;
        public int cell;
        public float yaw;
        public List<CarriedWeapon> weapons = new List<CarriedWeapon>();
        public int equipped;
        public int medkits;
        /// <summary>Cells whose pickup has been taken.</summary>
        public List<int> collected = new List<int>();
    }

    /// <summary>How much the phone is asked to draw. Medium is the original picture.</summary>
    public enum GraphicsLevel { Low, Medium, High }

    /// <summary>Everything that survives closing the game.</summary>
    [Serializable]
    public sealed class GameProgress
    {
        /// <summary>4: six places, each with mazes of its own.</summary>
        public const int CurrentVersion = 4;

        public int version = CurrentVersion;
        public int currentLevel = 1;
        public int unlocked = 1;
        public List<int> completed = new List<int>();
        public List<int> skipped = new List<int>();
        public int volume = 10;
        public bool muted;
        /// <summary>Camera speed, 1 to 10. 5 is the original feel.</summary>
        public int sensitivity = 5;
        public bool aimAssist = true;
        public bool vibration = true;
        public int graphics = (int)GraphicsLevel.Medium;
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

        /// <summary>The skipped mission that has to be finished before another one can be skipped, or 0.</summary>
        public int Owed(int level) => IsCompleted(level) ? 0 : skipped.Find(other => other != level);

        /// <summary>
        /// Opens the next level without counting this one as done. Only one mission at a time can be left out:
        /// false when there already is another.
        /// </summary>
        public bool Skip(int level)
        {
            if (Owed(level) > 0) return false;
            if (!completed.Contains(level) && !skipped.Contains(level)) skipped.Add(level);
            Unlock(level + 1);
            return true;
        }

        private void Unlock(int level) => unlocked = Math.Max(unlocked, Math.Min(level, Campaign.Highest));

        /// <summary>Repairs anything out of range, so a damaged file can never break the game.</summary>
        public void Repair()
        {
            // A mission left in the middle of an older game belongs to a maze that is no longer there.
            if (version < CurrentVersion) hasMission = false;
            version = CurrentVersion;
            unlocked = Clamp(unlocked, 1, Campaign.Highest);
            currentLevel = Clamp(currentLevel, 1, unlocked);
            volume = Clamp(volume, 0, 10);
            sensitivity = Clamp(sensitivity, 1, 10);
            graphics = Clamp(graphics, (int)GraphicsLevel.Low, (int)GraphicsLevel.High);
            completed ??= new List<int>();
            skipped ??= new List<int>();
            completed = Valid(completed, Campaign.Highest, 1);
            skipped = Valid(skipped, Campaign.Highest, 1);
            mission ??= new MissionSnapshot();
            mission.defeated ??= new List<int>();
            mission.defeated = Valid(mission.defeated, LevelRules.MostNinjas - 1, 0);
            int last = Enum.GetValues(typeof(WeaponKind)).Length - 1;
            mission.weapons ??= new List<CarriedWeapon>();
            mission.weapons.RemoveAll(w => w == null || w.kind < 0 || w.kind > last || w.balls < 0);
            if (mission.weapons.Count == 0) mission.weapons.Add(new CarriedWeapon());
            mission.collected ??= new List<int>();
            mission.medkits = Clamp(mission.medkits, 0, LevelRules.MostTowels);
            mission.equipped = Clamp(mission.equipped, 0, last);
            if (!IsUnlocked(mission.level)) hasMission = false;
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
