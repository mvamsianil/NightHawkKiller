using System;
using System.Collections.Generic;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>
    /// Maze practice: explore a generated maze, defeat ten targets to open the exit, and leave to get a new maze.
    /// Defeated targets are replaced elsewhere so there is always something to hunt.
    /// </summary>
    public sealed class MazeGame : MonoBehaviour
    {
        private const string RecentKey = "maze.recent";
        private const int RecentCount = 30;

        [SerializeField] private TextAsset library;
        [SerializeField] private MazeMaterials materials;
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerInputState input;
        [SerializeField] private Transform view;
        [SerializeField] private MazeTarget[] targets;
        [SerializeField] private MazeExit exit;
        [SerializeField] private LanternLights lanterns;
        [SerializeField] private ParticleSystem ash;
        [SerializeField] private ImpactEffects impacts;
        [SerializeField] private float replaceAfter = 2f;

        private LayoutLibrary _library;
        private readonly List<int> _recent = new List<int>();
        private readonly List<int> _occupied = new List<int>();
        private float[] _replaceIn;
        private int[] _fellAt;
        private Rng _rng;

        public MissionPlan Plan { get; private set; }
        public BuiltMaze Maze { get; private set; }
        public MazeExit Exit => exit;
        public IReadOnlyList<MazeTarget> Targets => targets;
        public int Eliminated { get; private set; }
        public bool NearExit => exit.DistanceTo(player.transform.position) < 6f;
        /// <summary>Raised when the maze, the count or the exit changes.</summary>
        public event Action Changed;

        private void Awake()
        {
            _library = LayoutLibrary.Parse(library.text);
            _rng = new Rng((ulong)DateTime.UtcNow.Ticks);
            _replaceIn = new float[targets.Length];
            _fellAt = new int[targets.Length];
            foreach (string number in PlayerPrefs.GetString(RecentKey, "").Split(','))
                if (int.TryParse(number, out int value)) _recent.Add(value);
            foreach (MazeTarget target in targets)
            {
                target.Defeated += OnDefeated;
                target.Removed += OnRemoved;
            }
        }

        private void Start() => NextMaze();

        /// <summary>Opens a random maze of a random size, avoiding layouts played recently.</summary>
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
            if (targets.Length != plan.Spawns.Count) throw new InvalidOperationException("Target count does not match the plan.");
            if (Maze != null)
            {
                Maze.gameObject.SetActive(false); // Its colliders must be gone before the new maze appears.
                Destroy(Maze.gameObject);
            }

            Plan = plan;
            Maze = BuiltMaze.Build(plan, materials);
            impacts.Clear();
            lanterns.Use(Maze.Lanterns);
            exit.Place(Maze.Center(plan.Exit));
            Eliminated = 0;
            for (int i = 0; i < targets.Length; i++)
            {
                _replaceIn[i] = 0f;
                targets[i].Appear(Maze.Center(plan.Spawns[i]), Maze.Center(plan.PatrolEnds[i]));
            }
            player.Teleport(Maze.Center(plan.Entrance) + Vector3.up * 0.05f, plan.EntranceDir * 90f);
            Physics.SyncTransforms();
            Debug.Log("[Maze] " + plan.Id + " " + plan.Entry.Family);
            Changed?.Invoke();
        }

        private void Update()
        {
            Vector3 position = player.transform.position;
            if (input.NextMazePressed || (exit.IsOpen && exit.Contains(position)))
            {
                NextMaze();
                return;
            }
            lanterns.Follow(position);
            for (int i = 0; i < targets.Length; i++)
                if (_replaceIn[i] > 0f && (_replaceIn[i] -= Time.deltaTime) <= 0f) Replace(i);
        }

        private void OnDefeated(MazeTarget target)
        {
            _fellAt[Array.IndexOf(targets, target)] = Maze.CellAt(target.transform.position);
            Eliminated++;
            if (Eliminated == MissionPlan.EnemyCount) exit.SetOpen(true);
            Changed?.Invoke();
        }

        private void OnRemoved(MazeTarget target)
        {
            ash.transform.position = target.transform.position + Vector3.up * 0.3f;
            ash.Emit(24);
            _replaceIn[Array.IndexOf(targets, target)] = replaceAfter;
        }

        private void Replace(int index)
        {
            _occupied.Clear();
            foreach (MazeTarget target in targets)
                if (target.IsAlive) _occupied.Add(Maze.CellAt(target.transform.position));

            int here = Maze.CellAt(player.transform.position);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                int cell = MissionPlanner.PickReplacement(Plan, here, _fellAt[index], _occupied, _rng);
                if (cell < 0) break;
                Vector3 at = Maze.Center(cell);
                // The grid only checks cell centres. Confirm with the real walls before anything appears.
                if (!Physics.Linecast(view.position, at + Vector3.up * 1.6f, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore)) continue;
                targets[index].Appear(at, Maze.Center(MissionPlanner.PatrolEnd(Plan.Maze, cell, _rng)));
                return;
            }
            _replaceIn[index] = 1f; // Nowhere hidden from here. Try again once the player has moved.
        }
    }
}
