using System;
using System.Collections.Generic;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>Runs a mission: ten ninjas, three lives, and an exit that opens only when all ten are down.</summary>
    public sealed class MazeGame : MonoBehaviour
    {
        private const string RecentKey = "maze.recent";
        private const int RecentCount = 30;
        private const float DownSeconds = 1.8f;
        private const float ProtectSeconds = 3f;

        [SerializeField] private TextAsset library;
        [SerializeField] private MazeMaterials materials;
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private PlayerAudio sounds;
        [SerializeField] private WeaponController weapon;
        [SerializeField] private PlayerInputState input;
        [SerializeField] private NinjaSquad squad;
        [SerializeField] private MazeExit exit;
        [SerializeField] private LanternLights lanterns;
        [SerializeField] private ImpactEffects impacts;

        private LayoutLibrary _library;
        private readonly List<int> _recent = new List<int>();
        private readonly HashSet<int> _visited = new HashSet<int>();
        private Rng _rng;
        private float _downFor;

        public MissionPlan Plan { get; private set; }
        public MissionFlow Flow { get; private set; }
        public BuiltMaze Maze { get; private set; }
        public MazeExit Exit => exit;
        public NinjaSquad Squad => squad;
        public float Seconds { get; private set; }
        public bool NearExit => exit.DistanceTo(player.transform.position) < 6f;
        /// <summary>Raised when the maze or anything about the mission changes.</summary>
        public event Action Changed;

        private void Awake()
        {
            _library = LayoutLibrary.Parse(library.text);
            _rng = new Rng((ulong)DateTime.UtcNow.Ticks);
            foreach (string number in PlayerPrefs.GetString(RecentKey, "").Split(','))
                if (int.TryParse(number, out int value)) _recent.Add(value);
            squad.Defeated += ninja => Flow.Defeat(ninja.Id);
            health.Died += OnDied;
            health.Hurt += _ => sounds.PlayHurt();
        }

        private void Start() => NextMaze();

        /// <summary>Opens a random maze and difficulty, avoiding layouts played recently.</summary>
        public void NextMaze()
        {
            var difficulty = (Difficulty)_rng.Range(1, 4);
            LayoutEntry entry = _library.Choose(MissionPlanner.SizeFor(difficulty), _recent, _rng);
            Load(MissionPlanner.Create(entry, difficulty, _rng.NextUInt()));

            _recent.Remove(entry.Number);
            _recent.Insert(0, entry.Number);
            if (_recent.Count > RecentCount) _recent.RemoveRange(RecentCount, _recent.Count - RecentCount);
            PlayerPrefs.SetString(RecentKey, string.Join(",", _recent));
        }

        public void Load(MissionPlan plan)
        {
            if (Maze != null)
            {
                Maze.gameObject.SetActive(false); // Its colliders must be gone before the new maze appears.
                Destroy(Maze.gameObject);
            }

            Plan = plan;
            Flow = new MissionFlow(plan.Spawns.Count);
            Flow.Changed += OnFlowChanged;
            Seconds = 0f;
            _visited.Clear();
            Maze = BuiltMaze.Build(plan, materials);
            impacts.Clear();
            lanterns.Use(Maze.Lanterns);
            exit.Place(Maze.Center(plan.Exit));
            weapon.ResetForMission();
            health.ResetForMission();
            PlacePlayer(plan.Entrance, plan.EntranceDir);
            squad.Deploy(plan, Maze);
            Physics.SyncTransforms();
            Debug.Log("[Maze] " + plan.Id + " " + plan.Entry.Family);
            Changed?.Invoke();
        }

        private void PlacePlayer(int cell, int dir)
        {
            player.Frozen = player.IsDown = false;
            player.Teleport(Maze.Center(cell) + Vector3.up * 0.05f, dir * 90f);
        }

        private void Update()
        {
            if (input.NextMazePressed)
            {
                NextMaze();
                return;
            }
            if (input.RestartPressed && Flow.IsOver)
            {
                Load(Plan);
                return;
            }

            lanterns.Follow(player.transform.position);
            if (Flow.State == MissionState.Respawning && (_downFor += Time.deltaTime) >= DownSeconds) Respawn();
            if (!Flow.IsPlaying) return;
            Seconds += Time.deltaTime;
            _visited.Add(Maze.CellAt(player.transform.position));
            if (exit.IsOpen && exit.Contains(player.transform.position)) Flow.ReachExit();
        }

        private void OnFlowChanged()
        {
            if (Flow.State == MissionState.ExitActive && !exit.IsOpen) exit.SetOpen(true);
            if (Flow.State == MissionState.Victory) player.Frozen = true;
            Changed?.Invoke();
        }

        private void OnDied()
        {
            player.Frozen = player.IsDown = true;
            _downFor = 0f;
            Flow.PlayerDied();
        }

        private void Respawn()
        {
            int cell = SafestVisitedCell(), dir = 0;
            while (!Plan.Maze.Linked(cell, dir)) dir++;
            health.Revive(ProtectSeconds);
            PlacePlayer(cell, dir);
            if (weapon.Weapon.Reserve + weapon.Weapon.Magazine < 24) weapon.AddReserve(24 - weapon.Weapon.Reserve - weapon.Weapon.Magazine);
            squad.LoseTrack();
            Flow.Respawned();
        }

        /// <summary>Of the places already explored, the one with the longest walk from every living ninja.</summary>
        private int SafestVisitedCell()
        {
            var nearest = new int[Plan.Maze.Count];
            for (int i = 0; i < nearest.Length; i++) nearest[i] = int.MaxValue;
            foreach (Ninja ninja in squad.Ninjas)
            {
                if (!ninja.IsAlive) continue;
                int[] steps = Plan.Maze.Distances(Maze.CellAt(ninja.transform.position));
                for (int i = 0; i < steps.Length; i++) if (steps[i] >= 0) nearest[i] = Mathf.Min(nearest[i], steps[i]);
            }
            int best = Plan.Entrance;
            foreach (int cell in _visited) if (cell != Plan.Exit && nearest[cell] > nearest[best]) best = cell;
            return best;
        }
    }
}
