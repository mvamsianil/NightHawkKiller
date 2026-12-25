using System;
using System.Collections.Generic;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>Runs all the ninjas: what they can know about the player, noise, and the pressure of the final hunt.</summary>
    [DefaultExecutionOrder(5)]
    public sealed class NinjaSquad : MonoBehaviour
    {
        private const float QuietLimit = 90f;

        [Tooltip("As many as the hardest mission has")]
        [SerializeField] private Ninja[] pool;
        [Tooltip("Scout, Ambush, Hunter, Elite")]
        [SerializeField] private Mesh[] bodies;
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private WeaponController weapon;
        [SerializeField] private Transform view;
        [SerializeField] private NinjaBalls balls;
        [SerializeField] private ParticleSystem puff;
        [SerializeField] private NinjaSounds sounds;

        private Ninja[] _ninjas = Array.Empty<Ninja>();
        private SquadBoard _board;
        private int[] _fromPlayer, _queue;
        private bool[] _lit;
        private bool _shadesHide;
        private float _noiseIn;
        private float _quiet;
        private float _huntIn;
        private float _cueIn;

        /// <summary>Only those that take part in this mission.</summary>
        public IReadOnlyList<Ninja> Ninjas => _ninjas;
        public BuiltMaze Maze { get; private set; }
        public int PlayerCell { get; private set; } = -1;
        public Vector3 PlayerFeet => player.transform.position;
        public Vector3 PlayerEye => view.position;
        public bool PlayerCanBeSeen => health.IsAlive && !health.IsProtected && !player.Frozen;
        public float PlayerVisibility { get; private set; } = 1f;
        public int Attackers => _board.Attackers;

        public event Action<Ninja> Defeated;
        /// <summary>A hint towards a nearby ninja, late in the hunt.</summary>
        public event Action<Ninja> Hint;

        private void Awake()
        {
            sounds.Use();
            foreach (Ninja ninja in pool)
            {
                ninja.Defeated += n => { _quiet = 0f; Defeated?.Invoke(n); };
                ninja.Removed += n =>
                {
                    foreach (Color color in PopColors.Rainbow) Smoke(n.transform.position + Vector3.up * 0.8f, color, 6);
                };
            }
        }

        private void OnEnable() => weapon.Fired += OnShot;
        private void OnDisable() => weapon.Fired -= OnShot;

        public void Deploy(MissionPlan plan, BuiltMaze maze, MissionFlow flow, bool shadesHide)
        {
            _shadesHide = shadesHide;
            foreach (Ninja ninja in pool) ninja.Disappear();
            _ninjas = new Ninja[plan.Spawns.Count];
            Array.Copy(pool, _ninjas, _ninjas.Length);
            Maze = maze;
            _board = new SquadBoard(plan.Maze, plan.Rules);
            _fromPlayer = new int[plan.Maze.Count];
            _queue = new int[plan.Maze.Count];
            _lit = new bool[plan.Maze.Count];
            foreach (WallSpot lantern in plan.Lanterns)
            {
                _lit[lantern.Cell] = true;
                for (int dir = 0; dir < 4; dir++)
                    if (plan.Maze.Linked(lantern.Cell, dir)) _lit[plan.Maze.Neighbor(lantern.Cell, dir)] = true;
            }
            PlayerCell = -1;
            _quiet = _huntIn = 0f;
            _cueIn = 20f;
            balls.Clear();
            balls.Speed = plan.Rules.BallSpeed;
            for (int i = 0; i < _ninjas.Length; i++)
            {
                NinjaStats stats = NinjaStats.For(plan.Kinds[i]);
                var brain = new NinjaBrain(stats, _board, plan.Spawns[i], plan.PatrolEnds[i], Rng.Stream(plan.Seed, 1000u + (uint)i));
                _ninjas[i].Appear(i, this, brain, Post(plan, i), bodies[(int)stats.Kind]);
                if (!flow.IsDefeated(i)) continue;
                brain.Defeat();
                _ninjas[i].Disappear();
            }
        }

        /// <summary>Ambushers wait beside a wall; everyone else starts in the middle of the cell.</summary>
        private Vector3 Post(MissionPlan plan, int index)
        {
            Vector3 center = Maze.Center(plan.Spawns[index]);
            if (plan.Kinds[index] != NinjaKind.Ambush) return center;
            for (int dir = 0; dir < 4; dir++)
                if (!plan.Maze.Linked(plan.Spawns[index], dir)) return center + BuiltMaze.Direction(dir) * 1.2f;
            return center;
        }

        private void Update()
        {
            if (Maze == null) return;
            float dt = Time.deltaTime;
            int cell = Maze.CellAt(PlayerFeet);
            if (cell != PlayerCell)
            {
                PlayerCell = cell;
                Maze.Maze.Distances(cell, _fromPlayer, _queue);
            }
            PlayerVisibility = (player.IsCrouching ? 0.6f : player.IsSprinting ? 1.3f : player.PlanarSpeed < 0.3f ? 0.85f : 1f)
                * (!_shadesHide ? 1f : _lit[cell] ? 1.2f : 0.9f);

            if (!PlayerCanBeSeen) return;
            Footsteps(dt);
            Pressure(dt);
        }

        public int StepsFromPlayer(int cell) => _fromPlayer == null || _fromPlayer[cell] < 0 ? 999 : _fromPlayer[cell];

        // Noise travels along the corridors, never straight through walls.

        private void OnShot() => Noise(weapon.ShotNoise);

        private void Footsteps(float dt)
        {
            if ((_noiseIn -= dt) > 0f || player.PlanarSpeed < 0.5f) return;
            _noiseIn = 0.5f;
            Noise(player.IsCrouching ? 2f : player.IsSprinting ? 14f : 7f);
        }

        private void Noise(float radius)
        {
            if (Maze == null || PlayerCell < 0) return;
            foreach (Ninja ninja in _ninjas)
                if (ninja.IsAlive && StepsFromPlayer(Maze.CellAt(ninja.transform.position)) * BuiltMaze.CellSize <= radius)
                    ninja.Brain.Hear(PlayerCell);
        }

        // Hunt pressure: nobody should have to comb the maze for the last ninja.

        private void Pressure(float dt)
        {
            int alive = 0;
            Ninja nearest = null;
            bool contact = false;
            foreach (Ninja ninja in _ninjas)
            {
                if (!ninja.IsAlive) continue;
                alive++;
                contact |= ninja.SeesPlayer || ninja.Brain.Engaged;
                if (nearest == null || Steps(ninja) < Steps(nearest)) nearest = ninja;
            }
            if (nearest == null) return;

            _quiet = contact ? 0f : _quiet + dt;
            if (alive == 1)
            {
                if ((_huntIn -= dt) <= 0f)
                {
                    _huntIn = 6f;
                    if (!nearest.Brain.Engaged) nearest.Brain.Hunt(PlayerCell);
                }
            }
            else if (_quiet > QuietLimit)
            {
                _quiet = 0f;
                nearest.Brain.Investigate(PlayerCell, false);
            }

            if (alive > 3 || (_cueIn -= dt) > 0f) return;
            _cueIn = alive == 3 ? 20f : 15f;
            nearest.Say(NinjaSounds.Notice, 1f);
            if (alive <= 2) Hint?.Invoke(nearest);
        }

        private int Steps(Ninja ninja) => StepsFromPlayer(Maze.CellAt(ninja.transform.position));

        public void Withdraw()
        {
            Maze = null;
            balls.Clear();
            foreach (Ninja ninja in _ninjas) ninja.Disappear();
        }

        /// <summary>After a respawn nobody knows where the player is.</summary>
        public void LoseTrack()
        {
            balls.Clear();
            foreach (Ninja ninja in _ninjas) if (ninja.IsAlive) ninja.Brain.LoseTrack();
        }

        // Services for the ninjas

        /// <summary>Whether a friend stands just ahead. Only the later one yields, so two can never block each other.</summary>
        public bool IsBlockedByFriend(Ninja ninja, Vector3 target)
        {
            Vector3 ahead = (target - ninja.transform.position).normalized;
            foreach (Ninja other in _ninjas)
            {
                if (other.Id >= ninja.Id || !other.IsAlive) continue;
                Vector3 to = other.transform.position - ninja.transform.position;
                if (to.sqrMagnitude < 1.7f && Vector3.Dot(to, ahead) > 0.3f) return true;
            }
            return false;
        }

        public void Throw(Vector3 from, float damage, Color color) => balls.Throw(from, PlayerEye + Vector3.down * 0.35f, damage, color);

        /// <summary>A soft cloud of coloured smoke.</summary>
        public void Smoke(Vector3 at, Color color, int count = 24)
        {
            puff.transform.position = at;
            puff.Emit(new ParticleSystem.EmitParams { startColor = color, applyShapeToPosition = true }, count);
        }
    }
}
