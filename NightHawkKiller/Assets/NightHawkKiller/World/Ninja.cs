using System;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>
    /// A ninja's body: it looks, walks and throws as its brain decides. It walks along the centre lanes of
    /// the maze, which are always clear, so it can never get stuck.
    /// </summary>
    [RequireComponent(typeof(Damageable))]
    public sealed class Ninja : MonoBehaviour
    {
        public const int Layer = 8;
        /// <summary>Everything that blocks sight and movement: not ninjas, and not the player.</summary>
        public const int SolidMask = Physics.DefaultRaycastLayers & ~(1 << Layer);

        private const float CornerCut = 0.9f;
        private const float PersonalSpace = 2.2f; // Close enough to play, never in the player's face.
        private const float EyeHeight = 1.35f;

        [SerializeField] private NinjaRig rig;
        [SerializeField] private Transform hand;
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioLowPassFilter muffle;

        private Damageable _health;
        private Collider[] _colliders;
        private NinjaSquad _squad;
        private int[] _steps, _queue;
        private int _pathGoal;
        private int _via;
        private int _lastCell;
        private Vector3 _post;
        private bool _seesPlayer;
        private float _lookIn;
        private float _stepDistance;
        private float _breathIn;
        private float _strikeTime;
        private int _thrown;
        private float _speed;

        public int Id { get; private set; }
        public NinjaBrain Brain { get; private set; }
        public bool IsAlive => gameObject.activeSelf && _health.IsAlive;
        public bool SeesPlayer => _seesPlayer && IsAlive;
        public Vector3 Chest => transform.position + Vector3.up * 0.95f;
        public event Action<Ninja> Defeated;
        /// <summary>Raised once the body has completely vanished.</summary>
        public event Action<Ninja> Removed;

        private void Awake()
        {
            _health = GetComponent<Damageable>();
            _colliders = GetComponentsInChildren<Collider>(true);
            _health.Damaged += OnDamaged;
            _health.Died += OnDied;
        }

        public void Appear(int id, NinjaSquad squad, NinjaBrain brain, Vector3 post, Mesh body)
        {
            gameObject.SetActive(true); // Runs Awake the first time.
            Id = id;
            _squad = squad;
            Brain = brain;
            Brain.StateChanged += OnStateChanged;
            _steps = new int[squad.Maze.Maze.Count];
            _queue = new int[_steps.Length];
            _pathGoal = -1;
            _via = _lastCell = brain.Home;
            _post = post;
            _seesPlayer = false;
            _lookIn = id * 0.01f; // Spread the looking over different frames.
            _breathIn = 2f + id * 0.7f;
            _speed = 0f;
            _health.Restore(brain.Stats.Health);
            foreach (Collider part in _colliders) part.enabled = true;
            Vector3 facing = squad.Maze.Center(brain.Home) - post;
            if (facing.sqrMagnitude < 0.01f) facing = BuiltMaze.Direction(id & 3);
            transform.SetPositionAndRotation(post, Quaternion.LookRotation(facing));
            rig.Dress(body, brain.Stats.Kind, id * 1.7f);
        }

        public void Disappear() => gameObject.SetActive(false);

        private void OnDamaged()
        {
            rig.Splash(_health.HitColor, 0.3f + 0.6f * (1f - _health.Fraction));
            if (_health.IsAlive) Say(NinjaSounds.Giggle(), 0.8f);
            Brain.Hurt(_squad.PlayerCell);
        }

        private void OnDied()
        {
            // Off at once, so a tagged ninja never blocks balls or movement.
            foreach (Collider part in _colliders) part.enabled = false;
            rig.Splash(_health.HitColor, 1f);
            Brain.Defeat();
            Say(NinjaSounds.Tagged, 1f);
            Defeated?.Invoke(this);
        }

        private void OnStateChanged(NinjaState from, NinjaState to)
        {
            if (to == NinjaState.Suspicious) Say(NinjaSounds.Notice, 1f);
            if (to == NinjaState.Alert)
            {
                Say(NinjaSounds.Alert, 1f);
                rig.Surprise();
            }
            if (to == NinjaState.Attack)
            {
                Say(NinjaSounds.Windup, 1f);
                _thrown = 0;
                rig.TakeBall(PopColors.Any());
            }
            // Elites cover their escape with smoke.
            if (to == NinjaState.Retreat && Brain.Stats.Kind == NinjaKind.Elite)
            {
                _squad.Smoke(transform.position + Vector3.up * 0.8f, Color.white);
                Say(NinjaSounds.Vanish, 0.8f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Brain == null) return;
            if (!_health.IsAlive)
            {
                if (!rig.Farewell(dt)) return;
                Disappear();
                Removed?.Invoke(this);
                return;
            }

            Look(dt);
            Vector3 toPlayer = _squad.PlayerFeet - transform.position;
            toPlayer.y = 0f;
            Brain.Tick(dt, new NinjaSenses
            {
                Cell = ReportedCell(),
                PlayerCell = _squad.PlayerCell,
                SeesPlayer = _seesPlayer,
                Distance = toPlayer.magnitude,
                Visibility = _squad.PlayerVisibility,
                HealthFraction = _health.Fraction
            });
            // Elites are never caught completely off guard.
            _health.Unaware = !Brain.Engaged && Brain.Stats.Kind != NinjaKind.Elite;
            if (Brain.TakeStrike()) BeginStrike();

            Vector3 before = transform.position;
            if (Brain.Phase == AttackPhase.Active) Strike(dt);
            else if (Brain.Phase == AttackPhase.None) Walk(dt, toPlayer);
            Vector3 moved = transform.position - before;
            _speed = moved.magnitude / dt;

            Turn(dt, moved, toPlayer);
            bool hiding = Brain.Stats.Kind == NinjaKind.Ambush && Brain.State == NinjaState.Idle;
            rig.Pose(dt, _speed, hiding, Brain);
            MakeNoise(dt, moved.magnitude, hiding);
        }

        // Senses

        private void Look(float dt)
        {
            if ((_lookIn -= dt) > 0f) return;
            _lookIn = Brain.Engaged || _squad.StepsFromPlayer(_squad.Maze.CellAt(transform.position)) <= 8 ? 0.1f : 0.5f;
            _seesPlayer = CanSeePlayer();
            muffle.cutoffFrequency = _seesPlayer ? 22000f : 1500f;
        }

        private bool CanSeePlayer()
        {
            if (!_squad.PlayerCanBeSeen) return false;
            Vector3 eye = transform.position + Vector3.up * EyeHeight, to = _squad.PlayerEye - eye;
            float distance = to.magnitude;
            if (distance > Brain.Stats.VisionRange) return false;
            // Once it is fighting it keeps track of the player all around, but still never through walls.
            float angle = Vector3.Angle(transform.forward, new Vector3(to.x, 0f, to.z));
            if (!Brain.Engaged && distance > 1.5f && angle > Brain.Stats.VisionAngle * 0.5f) return false;
            Vector3 feet = _squad.PlayerFeet;
            float height = _squad.PlayerEye.y - feet.y;
            return Clear(eye, _squad.PlayerEye) || Clear(eye, feet + Vector3.up * height * 0.75f) || Clear(eye, feet + Vector3.up * height * 0.5f);
        }

        private static bool Clear(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from, to, SolidMask, QueryTriggerInteraction.Ignore);

        // Movement

        /// <summary>Its cell, but a destination only counts once it is properly there, not at the doorstep.</summary>
        private int ReportedCell()
        {
            int cell = _squad.Maze.CellAt(transform.position);
            if (cell == Brain.Goal && cell != _lastCell && Flat(_squad.Maze.Center(cell) - transform.position).magnitude > 0.6f) return _lastCell;
            return _lastCell = cell;
        }

        private void Walk(float dt, Vector3 toPlayer)
        {
            float speed = Brain.Running ? Brain.Stats.ChaseSpeed : Brain.Stats.PatrolSpeed;
            int here = _squad.Maze.CellAt(transform.position);

            if (Brain.Goal < 0)
            {
                _pathGoal = -1;
                // Ambushers tuck themselves against the wall rather than stand in the open.
                if (Brain.State == NinjaState.Idle && here == Brain.Home) Step(_post, speed, dt);
                return;
            }

            if (Brain.State == NinjaState.Chase && _seesPlayer && toPlayer.magnitude < 7f)
            {
                if (toPlayer.magnitude <= PersonalSpace) return;
                if (!Physics.SphereCast(transform.position + Vector3.up * 0.8f, 0.38f, toPlayer, out _, toPlayer.magnitude, SolidMask, QueryTriggerInteraction.Ignore))
                {
                    _pathGoal = -1;
                    Step(transform.position + toPlayer, speed, dt);
                    return;
                }
            }

            if (_pathGoal != Brain.Goal)
            {
                bool offLane = _pathGoal < 0;
                _pathGoal = Brain.Goal;
                _squad.Maze.Maze.Distances(_pathGoal, _steps, _queue);
                if (offLane || _steps[here] <= _steps[_via]) _via = here;
            }

            Vector3 target = _squad.Maze.Center(_via);
            if (_via != _pathGoal && Flat(target - transform.position).magnitude < CornerCut)
            {
                _via = NextTowardsGoal(_via);
                target = _squad.Maze.Center(_via);
            }
            Step(target, _squad.IsBlockedByFriend(this, target) ? speed * 0.3f : speed, dt);
        }

        private int NextTowardsGoal(int cell)
        {
            MazeLayout maze = _squad.Maze.Maze;
            for (int dir = 0; dir < 4; dir++)
                if (maze.Linked(cell, dir) && _steps[maze.Neighbor(cell, dir)] < _steps[cell]) return maze.Neighbor(cell, dir);
            return cell;
        }

        private void Step(Vector3 target, float speed, float dt)
        {
            target.y = 0f;
            transform.position = Vector3.MoveTowards(transform.position, target, speed * dt);
        }

        private void Turn(float dt, Vector3 moved, Vector3 toPlayer)
        {
            Vector3 facing = Vector3.zero;
            float rate = 420f;
            if (Brain.Phase == AttackPhase.Active || (Brain.Phase == AttackPhase.Windup && Brain.PhaseProgress > 0.75f)) rate = 60f;
            if (Brain.Phase == AttackPhase.Recover) return; // Committed: this is the moment to punish it.
            if (Brain.Watching && _seesPlayer) facing = toPlayer;
            else if (Brain.Watching && Brain.LastKnown >= 0) facing = Flat(_squad.Maze.Center(Brain.LastKnown) - transform.position);
            else if (moved.sqrMagnitude > 1e-7f) facing = Flat(moved);
            else if (Brain.State == NinjaState.Search || Brain.State == NinjaState.Investigate)
                facing = Quaternion.Euler(0f, 90f * dt, 0f) * transform.forward; // Glances around.
            if (facing.sqrMagnitude < 1e-8f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing), rate * dt);
        }

        // Attacks

        private void BeginStrike() => _strikeTime = 0f;

        private void Strike(float dt)
        {
            AttackSpec attack = Brain.Attack;
            _strikeTime += dt;
            if (_thrown >= attack.Count || _strikeTime < attack.Active * _thrown / attack.Count) return;
            _thrown++;
            Say(NinjaSounds.Throw, 1f);
            if (_seesPlayer) _squad.Throw(hand.position, attack.Damage, rig.BallColor);
            rig.TakeBall(PopColors.Any()); // Each ball of a volley has its own colour.
        }

        // Sound

        private void MakeNoise(float dt, float moved, bool hiding)
        {
            _stepDistance += moved;
            if (_stepDistance > (Brain.Running ? 1.5f : 1.2f))
            {
                _stepDistance = 0f;
                Say(NinjaSounds.NextStep(), Brain.Running ? 0.8f : 0.4f);
            }
            if (!hiding || (_breathIn -= dt) > 0f) return;
            _breathIn = 3.5f;
            Say(NinjaSounds.Breath, 1f);
        }

        public void Say(AudioClip clip, float volume) => voice.PlayOneShot(clip, volume);

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
