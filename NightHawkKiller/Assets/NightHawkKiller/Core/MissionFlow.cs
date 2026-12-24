using System;
using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    public enum MissionState { Hunting, ExitActive, Respawning, GameOver, Victory }

    /// <summary>The rules of a mission. Impossible steps are refused, and a ninja can never be counted twice.</summary>
    public sealed class MissionFlow
    {
        public const int StartingLives = 3;

        private readonly HashSet<int> _defeated = new HashSet<int>();
        private readonly int _enemies;

        public MissionState State { get; private set; } = MissionState.Hunting;
        public int Lives { get; private set; } = StartingLives;
        public int Defeated => _defeated.Count;
        public int Remaining => _enemies - _defeated.Count;
        public bool IsPlaying => State == MissionState.Hunting || State == MissionState.ExitActive;
        public bool IsOver => State == MissionState.GameOver || State == MissionState.Victory;
        public event Action Changed;

        public MissionFlow(int enemies) => _enemies = enemies;

        /// <summary>Counts even while the player is down, for a ninja felled by the player's last shot.</summary>
        public bool Defeat(int enemy)
        {
            if (IsOver || enemy < 0 || enemy >= _enemies || !_defeated.Add(enemy)) return false;
            if (State == MissionState.Hunting && Remaining == 0) State = MissionState.ExitActive;
            Changed?.Invoke();
            return true;
        }

        public bool PlayerDied()
        {
            if (!IsPlaying) return false;
            Lives--;
            State = Lives > 0 ? MissionState.Respawning : MissionState.GameOver;
            Changed?.Invoke();
            return true;
        }

        public bool Respawned()
        {
            if (State != MissionState.Respawning) return false;
            State = Remaining == 0 ? MissionState.ExitActive : MissionState.Hunting;
            Changed?.Invoke();
            return true;
        }

        public bool ReachExit()
        {
            if (State != MissionState.ExitActive) return false;
            State = MissionState.Victory;
            Changed?.Invoke();
            return true;
        }
    }
}
