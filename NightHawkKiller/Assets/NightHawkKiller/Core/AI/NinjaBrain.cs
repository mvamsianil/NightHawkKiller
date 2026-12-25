using System;

namespace NightHawkKiller.Core
{
    /// <summary>What one ninja perceives this tick.</summary>
    public struct NinjaSenses
    {
        public int Cell;
        public int PlayerCell;
        public bool SeesPlayer;
        public float Distance;
        /// <summary>How easy the player is to notice: 1 is standing in moonlight. Lower when crouched, higher when lit or sprinting.</summary>
        public float Visibility;
        public float HealthFraction;
    }

    public enum AttackPhase { None, Windup, Active, Recover }

    /// <summary>
    /// Decides what a ninja does. It only ever acts on what it has seen, heard or been told: the player's
    /// true position is read solely while the player is in view.
    /// </summary>
    public sealed class NinjaBrain
    {
        private const float SuspiciousAt = 0.3f;
        private const float ReactionSeconds = 0.5f;

        private readonly SquadBoard _board;
        private readonly Rng _rng;
        private readonly int _patrolEnd;
        private readonly float _pause;
        private readonly float _patience;

        private float _inState;
        private float _unseen;
        private float _cooldown;
        private float _look;
        private float _searchLeft;
        private float _health = 1f;
        private bool _toPatrolEnd = true;
        private bool _hunting;
        private bool _hurried;
        private bool _strike;

        public NinjaStats Stats { get; }
        public NinjaState State { get; private set; }
        /// <summary>0 is unaware, 1 is certain.</summary>
        public float Awareness { get; private set; }
        public int Cell { get; private set; }
        public int Home { get; }
        /// <summary>Where it wants to walk, or -1 to stand still.</summary>
        public int Goal { get; private set; } = -1;
        /// <summary>The last place the player was seen, heard or reported.</summary>
        public int LastKnown { get; private set; } = -1;
        public AttackSpec Attack { get; private set; }
        public AttackPhase Phase { get; private set; }
        /// <summary>Progress through the current attack phase, 0 to 1.</summary>
        public float PhaseProgress { get; private set; }

        public bool Engaged => State == NinjaState.Alert || State == NinjaState.Chase || State == NinjaState.Attack || State == NinjaState.Retreat;
        public bool Running => _hurried || State == NinjaState.Chase || State == NinjaState.Retreat;
        /// <summary>Turned towards the player rather than the way it walks.</summary>
        public bool Watching => State == NinjaState.Suspicious || State == NinjaState.Alert || State == NinjaState.Attack
            || (State == NinjaState.Chase && Goal < 0);
        internal bool CanBeCalled => State != NinjaState.Defeated && !Engaged;

        /// <summary>Raised on every change: previous state, new state.</summary>
        public event Action<NinjaState, NinjaState> StateChanged;

        public NinjaBrain(NinjaStats stats, SquadBoard board, int home, int patrolEnd, Rng rng)
        {
            Stats = stats;
            _board = board;
            _rng = rng;
            Home = Cell = home;
            _patrolEnd = patrolEnd;
            _pause = 0.8f + rng.Next(200) * 0.01f;
            _patience = 10f + rng.Next(80) * 0.1f;
            board.Join(this);
        }

        /// <summary>True once per attack, at the moment it lands.</summary>
        public bool TakeStrike()
        {
            bool strike = _strike;
            _strike = false;
            return strike;
        }

        public void Tick(float dt, in NinjaSenses senses)
        {
            if (State == NinjaState.Defeated) return;
            Cell = senses.Cell;
            _health = senses.HealthFraction;
            _inState += dt;
            _cooldown -= dt;

            if (senses.SeesPlayer)
            {
                _unseen = 0f;
                LastKnown = senses.PlayerCell;
                // Mid range takes the listed time; up close is much quicker, the edge of vision slower.
                float closeness = Math.Min(3f, Stats.VisionRange * 0.5f / Math.Max(1f, senses.Distance));
                Awareness = Math.Min(1f, Awareness + dt * closeness * senses.Visibility / _board.Rules.DetectSeconds);
            }
            else
            {
                _unseen += dt;
                if (!Engaged) Awareness = Math.Max(0f, Awareness - dt * 0.25f);
            }

            if (!Engaged && Awareness >= 1f)
            {
                Enter(NinjaState.Alert);
                return;
            }

            switch (State)
            {
                case NinjaState.Idle: TickIdle(); break;
                case NinjaState.Patrol: TickPatrol(); break;
                case NinjaState.Investigate: TickInvestigate(dt); break;
                case NinjaState.Suspicious:
                    if (_unseen > 1.2f) Investigate(LastKnown, false);
                    break;
                case NinjaState.Alert:
                    if (_inState >= ReactionSeconds) Enter(NinjaState.Chase);
                    break;
                case NinjaState.Chase: TickChase(senses); break;
                case NinjaState.Attack: TickAttack(dt, senses); break;
                case NinjaState.Retreat:
                    if (Cell == Goal || _inState > 4f)
                    {
                        if (senses.SeesPlayer) Enter(NinjaState.Chase);
                        else Search(_patience);
                    }
                    break;
                case NinjaState.Search: TickSearch(dt); break;
            }
        }

        // Things that happen to a ninja

        /// <summary>Pain is unmistakable: it always reveals where the shot came from.</summary>
        public void Hurt(int playerCell)
        {
            if (State == NinjaState.Defeated) return;
            LastKnown = playerCell;
            Awareness = 1f;
            _unseen = 0f;
            if (!Engaged) Enter(NinjaState.Alert);
        }

        public void Hear(int cell)
        {
            if (Engaged || State == NinjaState.Defeated) return;
            if (Apart(cell, Home) > Stats.Leash && !_hunting) return;
            // Someone lying in wait does not give the position away for a distant sound.
            if (Stats.Kind == NinjaKind.Ambush && State == NinjaState.Idle && Apart(cell, Cell) > 2) return;
            if (State == NinjaState.Suspicious && _unseen < 0.5f) return;
            Investigate(cell, false);
        }

        public void Investigate(int cell, bool hurry)
        {
            if (State == NinjaState.Defeated || Engaged || cell < 0) return;
            LastKnown = cell;
            if (State != NinjaState.Investigate) Enter(NinjaState.Investigate);
            _hurried = hurry;
            _look = 0f;
            Goal = cell;
        }

        /// <summary>The last ninja standing leaves its post for good.</summary>
        public void Hunt(int cell)
        {
            _hunting = true;
            Investigate(cell, true);
        }

        /// <summary>The player has vanished, for example by respawning elsewhere.</summary>
        public void LoseTrack()
        {
            if (State == NinjaState.Defeated) return;
            Awareness = 0f;
            if (Engaged) Search(_patience);
        }

        public void Defeat() => Enter(NinjaState.Defeated);

        // States

        private void TickIdle()
        {
            if (NoticesPlayer()) return;
            if (Cell != Home && Stats.Kind == NinjaKind.Ambush) Enter(NinjaState.Patrol);
            else if (Stats.Kind != NinjaKind.Ambush && _patrolEnd != Home && _inState >= _pause) Enter(NinjaState.Patrol);
        }

        private void TickPatrol()
        {
            if (NoticesPlayer() || Cell != Goal) return;
            _toPatrolEnd = Goal == Home;
            Enter(NinjaState.Idle);
        }

        private void TickInvestigate(float dt)
        {
            if (NoticesPlayer() || Cell != Goal) return;
            _look += dt;
            if (_look > 1.5f) Search(_patience * 0.5f);
        }

        private bool NoticesPlayer()
        {
            if (_unseen > 0f || Awareness < SuspiciousAt) return false;
            Enter(NinjaState.Suspicious);
            return true;
        }

        private void TickChase(in NinjaSenses senses)
        {
            if (!senses.SeesPlayer)
            {
                Goal = LastKnown;
                if (Apart(LastKnown, Home) > Stats.Leash && !_hunting) Enter(NinjaState.Patrol);
                else if (Cell == LastKnown || _unseen > 8f) Search(_patience);
                return;
            }

            AttackSpec inRange = null;
            float reach = 0f;
            foreach (AttackSpec attack in Stats.Attacks)
            {
                reach = Math.Max(reach, attack.MaxRange);
                if (inRange == null && senses.Distance >= attack.MinRange && senses.Distance <= attack.MaxRange) inRange = attack;
            }

            if (inRange != null && _cooldown <= 0f && _board.TryTakeAttack(this))
            {
                Attack = inRange;
                Enter(NinjaState.Attack);
                return;
            }
            // Waiting for a turn: throwers keep their distance, swordsmen hover just out of reach.
            float hold = reach > 6f ? reach * 0.6f : reach + 1.5f;
            bool waiting = _cooldown > 0f || _board.Attackers >= _board.Rules.MaxAttackers;
            Goal = senses.Distance <= hold && (waiting || inRange != null) ? -1 : senses.PlayerCell;
        }

        private void TickAttack(float dt, in NinjaSenses senses)
        {
            float length = Phase == AttackPhase.Windup ? Attack.Windup : Phase == AttackPhase.Active ? Attack.Active : Attack.Recover;
            PhaseProgress += dt / length;

            // Break line of sight during the wind-up and the attack never comes.
            if (Phase == AttackPhase.Windup && (_unseen > 0.15f || (PhaseProgress >= 1f && !senses.SeesPlayer)))
            {
                Enter(NinjaState.Chase);
                return;
            }
            if (PhaseProgress < 1f) return;

            PhaseProgress = 0f;
            switch (Phase)
            {
                case AttackPhase.Windup:
                    Phase = AttackPhase.Active;
                    _strike = true;
                    break;
                case AttackPhase.Active:
                    Phase = AttackPhase.Recover;
                    break;
                default:
                    _cooldown = (0.5f + _rng.Next(100) * 0.01f) * _board.Rules.Rest;
                    bool slipAway = _rng.Chance(_health < 0.35f ? Math.Max(60, Stats.RetreatChance) : Stats.RetreatChance);
                    int refuge = slipAway && senses.Distance < 7f ? FindRefuge(LastKnown) : -1;
                    if (refuge < 0) Enter(NinjaState.Chase);
                    else
                    {
                        Enter(NinjaState.Retreat);
                        Goal = refuge;
                    }
                    break;
            }
        }

        private void Search(float seconds)
        {
            _searchLeft = seconds;
            Awareness = Math.Min(Awareness, SuspiciousAt);
            Enter(NinjaState.Search);
        }

        private void TickSearch(float dt)
        {
            _searchLeft -= dt;
            if (NoticesPlayer()) return;
            if (_searchLeft <= 0f)
            {
                Enter(NinjaState.Patrol);
                return;
            }
            if (Cell != Goal) return;
            _look += dt;
            if (_look < 1.2f) return;
            _look = 0f;
            Goal = _board.NextSearchCell(this, LastKnown < 0 ? Cell : LastKnown, _rng);
        }

        private void Enter(NinjaState next)
        {
            if (State == NinjaState.Defeated) return;
            NinjaState previous = State;
            if (previous == NinjaState.Attack) _board.ReleaseAttack(this);
            State = next;
            _inState = 0f;
            _look = 0f;
            _hurried = false;
            Phase = AttackPhase.None;
            PhaseProgress = 0f;
            _strike = false;
            Goal = -1;
            switch (next)
            {
                case NinjaState.Patrol:
                    Goal = Stats.Kind != NinjaKind.Ambush && _toPatrolEnd && Cell == Home ? _patrolEnd : Home;
                    break;
                case NinjaState.Alert:
                    Awareness = 1f;
                    _cooldown = 0f;
                    _board.CallHelp(this, LastKnown);
                    break;
                case NinjaState.Attack: Phase = AttackPhase.Windup; break;
                case NinjaState.Search: Goal = _board.NextSearchCell(this, LastKnown < 0 ? Cell : LastKnown, _rng); break;
            }
            if (previous != next) StateChanged?.Invoke(previous, next);
        }

        /// <summary>A nearby place out of the player's sight that is not reached by running past the player.</summary>
        private int FindRefuge(int player)
        {
            MazeLayout maze = _board.Maze;
            int[] mine = maze.Distances(Cell), theirs = maze.Distances(player);
            int best = -1, bestScore = 0;
            for (int cell = 0; cell < mine.Length; cell++)
            {
                if (mine[cell] < 1 || mine[cell] > 5 || theirs[cell] <= mine[cell] || maze.InSight(player, cell)) continue;
                int score = 20 + theirs[cell] * 2 - mine[cell] * 3;
                if (score <= bestScore) continue;
                bestScore = score;
                best = cell;
            }
            return best;
        }

        private int Apart(int a, int b) => Math.Max(Math.Abs(_board.Maze.X(a) - _board.Maze.X(b)), Math.Abs(_board.Maze.Y(a) - _board.Maze.Y(b)));
    }
}
