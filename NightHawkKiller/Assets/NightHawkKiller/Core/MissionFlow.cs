using System;
using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    /// <summary>Covered is the moment between the last ball that hit and the end of the mission.</summary>
    public enum MissionState { Hunting, ExitActive, Covered, Lost, Victory }

    /// <summary>The rules of a mission. Impossible steps are refused, and a ninja can never be counted twice.</summary>
    public sealed class MissionFlow
    {
        private readonly HashSet<int> _defeated = new HashSet<int>();
        private readonly int _enemies;

        public MissionState State { get; private set; } = MissionState.Hunting;
        public int Total => _enemies;
        public int Defeated => _defeated.Count;
        public int Remaining => _enemies - _defeated.Count;
        public bool IsPlaying => State == MissionState.Hunting || State == MissionState.ExitActive;
        public bool IsOver => State == MissionState.Victory || State == MissionState.Lost;
        public event Action Changed;

        public MissionFlow(int enemies) => _enemies = enemies;

        /// <summary>Picks up a mission that was left in the middle.</summary>
        public MissionFlow(int enemies, IEnumerable<int> defeated) : this(enemies)
        {
            foreach (int enemy in defeated) if (enemy >= 0 && enemy < enemies) _defeated.Add(enemy);
            if (Remaining == 0) State = MissionState.ExitActive;
        }

        public bool IsDefeated(int enemy) => _defeated.Contains(enemy);

        /// <summary>Counts even once the player is covered, for a ninja tagged by the player's last ball.</summary>
        public bool Defeat(int enemy)
        {
            if (IsOver || enemy < 0 || enemy >= _enemies || !_defeated.Add(enemy)) return false;
            if (State == MissionState.Hunting && Remaining == 0) State = MissionState.ExitActive;
            Changed?.Invoke();
            return true;
        }

        /// <summary>There is one life for the whole maze, so this can only be followed by the end.</summary>
        public bool Cover() => Step(IsPlaying, MissionState.Covered);

        public bool Lose() => Step(State == MissionState.Covered, MissionState.Lost);

        public bool ReachExit() => Step(State == MissionState.ExitActive, MissionState.Victory);

        private bool Step(bool allowed, MissionState next)
        {
            if (!allowed) return false;
            State = next;
            Changed?.Invoke();
            return true;
        }
    }
}
