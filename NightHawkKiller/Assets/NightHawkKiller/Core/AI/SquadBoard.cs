using System;
using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    /// <summary>What the ninjas share: who may attack, who is searching where, and calls for help.</summary>
    public sealed class SquadBoard
    {
        private readonly List<NinjaBrain> _members = new List<NinjaBrain>();
        private readonly HashSet<NinjaBrain> _attackers = new HashSet<NinjaBrain>();

        public DifficultyRules Rules { get; }
        public MazeLayout Maze { get; }
        public int Attackers => _attackers.Count;
        public IReadOnlyList<NinjaBrain> Members => _members;

        public SquadBoard(MazeLayout maze, DifficultyRules rules)
        {
            Maze = maze;
            Rules = rules;
        }

        internal void Join(NinjaBrain brain) => _members.Add(brain);

        public bool TryTakeAttack(NinjaBrain brain)
        {
            if (_attackers.Contains(brain)) return true;
            if (_attackers.Count >= Rules.MaxAttackers) return false;
            _attackers.Add(brain);
            return true;
        }

        public void ReleaseAttack(NinjaBrain brain) => _attackers.Remove(brain);

        /// <summary>Calls the nearest free ninjas, by walking distance, to where the player was seen.</summary>
        internal void CallHelp(NinjaBrain caller, int cell)
        {
            if (Rules.Helpers == 0) return;
            int[] steps = Maze.Distances(caller.Cell);
            var free = _members.FindAll(m => m != caller && m.CanBeCalled && steps[m.Cell] <= 10);
            free.Sort((a, b) => steps[a.Cell].CompareTo(steps[b.Cell]));
            for (int i = 0; i < free.Count && i < Rules.Helpers; i++) free[i].Investigate(cell, true);
        }

        /// <summary>A place near the target that nobody else is already checking.</summary>
        internal int NextSearchCell(NinjaBrain searcher, int around, Rng rng)
        {
            int[] steps = Maze.Distances(around);
            var choices = new List<int>();
            for (int cell = 0; cell < steps.Length; cell++)
            {
                if (steps[cell] < 0 || steps[cell] > 4 || cell == searcher.Cell) continue;
                bool taken = false;
                foreach (NinjaBrain other in _members)
                    taken |= other != searcher && other.State == NinjaState.Search
                        && Math.Abs(Maze.X(other.Goal < 0 ? other.Cell : other.Goal) - Maze.X(cell))
                         + Math.Abs(Maze.Y(other.Goal < 0 ? other.Cell : other.Goal) - Maze.Y(cell)) <= 1;
                if (!taken) choices.Add(cell);
            }
            return choices.Count > 0 ? rng.Pick(choices) : around;
        }
    }
}
