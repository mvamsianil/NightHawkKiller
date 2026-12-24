using System;
using System.Collections.Generic;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using UnityEngine;

namespace NightHawkKiller.World
{
    public enum GameMode { Menu, Playing, Paused }

    /// <summary>
    /// Runs the levels: ten ninjas, three lives, and an exit that opens only when all ten are down.
    /// Progress is saved at every step, so a level can be left at any moment and finished later.
    /// </summary>
    public sealed class MazeGame : MonoBehaviour
    {
        private const float DownSeconds = 1.8f;
        private const float ProtectSeconds = 3f;

        [SerializeField] private TextAsset library;
        [SerializeField] private MazeMaterials materials;
        [SerializeField] private PlayerController player;
        [SerializeField] private Camera view;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private PlayerAudio sounds;
        [SerializeField] private WeaponController weapon;
        [SerializeField] private PlayerInputState input;
        [SerializeField] private NinjaSquad squad;
        [SerializeField] private MazeExit exit;
        [SerializeField] private LanternLights lanterns;
        [SerializeField] private ImpactEffects impacts;
        [SerializeField] private MenuStage stage;

        private readonly HashSet<int> _visited = new HashSet<int>();
        private float _downFor;

        public LayoutLibrary Library { get; private set; }
        public GameProgress Progress { get; private set; }
        public GameMode Mode { get; private set; }
        public int Level { get; private set; }
        public MissionPlan Plan { get; private set; }
        public MissionFlow Flow { get; private set; }
        public BuiltMaze Maze { get; private set; }
        public MazeExit Exit => exit;
        public NinjaSquad Squad => squad;
        public float Seconds { get; private set; }
        public bool NearExit => exit.DistanceTo(player.transform.position) < 6f;
        /// <summary>Raised when the level or anything about the mission changes.</summary>
        public event Action Changed;
        public event Action ModeChanged;

        private void Awake()
        {
            Library = LayoutLibrary.Parse(library.text);
            Progress = SaveStore.Load();
            ApplySound();
            squad.Defeated += OnNinjaDefeated;
            health.Died += OnDied;
            health.Hurt += _ => sounds.PlayHurt();
        }

        private void Start() => ShowMenu();

        private void OnDestroy() => Time.timeScale = 1f;

        // Commands from the menus

        public void PlayLevel(int level)
        {
            if (!Progress.IsUnlocked(level)) return;
            Progress.currentLevel = level;
            Progress.hasMission = false;
            Level = level;
            Load(Campaign.Create(level, Library));
            SaveMission();
        }

        /// <summary>Goes back into the level that was left in the middle.</summary>
        public void ResumeSaved()
        {
            if (!Progress.hasMission) return;
            Level = Progress.mission.level;
            Progress.currentLevel = Level;
            Load(Campaign.Create(Level, Library), Progress.mission);
        }

        public void Pause()
        {
            if (Mode != GameMode.Playing || Flow.IsOver) return;
            SaveMission();
            SetMode(GameMode.Paused);
        }

        public void Continue()
        {
            if (Mode == GameMode.Paused) SetMode(GameMode.Playing);
        }

        public void Retry() => PlayLevel(Level);

        public void SkipLevel()
        {
            Progress.Skip(Level);
            GoTo(Level + 1);
        }

        public void NextLevel() => GoTo(Level + 1);

        private void GoTo(int level)
        {
            Progress.hasMission = false;
            if (level <= Campaign.Levels) PlayLevel(level);
            else ShowMenu();
        }

        /// <summary>Leaves the level. Unless it is over, it can be resumed from the menu.</summary>
        public void ShowMenu()
        {
            if (Mode != GameMode.Menu && Flow != null) SaveMission();
            else SaveStore.Save(Progress);
            RemoveMaze();
            squad.Withdraw();
            player.Frozen = true;
            SetMode(GameMode.Menu);
        }

        public void SetSound(int volume, bool muted)
        {
            Progress.volume = Mathf.Clamp(volume, 0, 10);
            Progress.muted = muted;
            ApplySound();
            SaveStore.Save(Progress);
        }

        private void ApplySound() => AudioListener.volume = Progress.muted ? 0f : Progress.volume / 10f;

        private void SetMode(GameMode mode)
        {
            Mode = mode;
            Time.timeScale = mode == GameMode.Playing ? 1f : 0f;
            view.enabled = mode != GameMode.Menu;
            stage.Show(mode == GameMode.Menu);
            ModeChanged?.Invoke();
        }

        // Leaving the app never costs progress: the level pauses and is saved.

        private void OnApplicationPause(bool paused) { if (paused) Pause(); }

        private void OnApplicationFocus(bool focused) { if (!focused && !Application.isEditor) Pause(); }

        private void SaveMission()
        {
            Progress.hasMission = Level > 0 && Flow != null && !Flow.IsOver;
            if (Progress.hasMission)
            {
                MissionSnapshot s = Progress.mission;
                s.level = Level;
                s.lives = Flow.Lives;
                s.defeated.Clear();
                for (int i = 0; i < Plan.Spawns.Count; i++) if (Flow.IsDefeated(i)) s.defeated.Add(i);
                bool down = Flow.State == MissionState.Respawning;
                s.health = down ? PlayerHealth.Max : health.Health;
                s.damageTaken = health.DamageTaken;
                s.magazine = weapon.Weapon.Magazine;
                s.reserve = weapon.Weapon.Reserve;
                s.shotsFired = weapon.ShotsFired;
                s.shotsHit = weapon.ShotsHit;
                s.silenced = weapon.Silenced;
                s.seconds = Seconds;
                s.cell = down ? Plan.Entrance : Maze.CellAt(player.transform.position);
                s.yaw = player.Yaw;
            }
            SaveStore.Save(Progress);
        }

        // The mission

        /// <summary>Builds and starts a mission, from the beginning or from where it was left.</summary>
        public void Load(MissionPlan plan, MissionSnapshot saved = null)
        {
            RemoveMaze();
            Plan = plan;
            Flow = saved == null ? new MissionFlow(plan.Spawns.Count) : new MissionFlow(plan.Spawns.Count, saved.lives, saved.defeated);
            Flow.Changed += OnFlowChanged;
            Seconds = saved?.seconds ?? 0f;
            _visited.Clear();
            Maze = BuiltMaze.Build(plan, materials);
            impacts.Clear();
            lanterns.Use(Maze.Lanterns);
            exit.Place(Maze.Center(plan.Exit));
            exit.SetOpen(Flow.State == MissionState.ExitActive);

            int cell = plan.Entrance;
            float yaw = plan.EntranceDir * 90f;
            if (saved == null)
            {
                weapon.ResetForMission();
                health.ResetForMission();
            }
            else
            {
                weapon.ResetForMission(saved);
                health.ResetForMission(saved, ProtectSeconds);
                if (saved.cell >= 0 && saved.cell < plan.Maze.Count && !plan.Maze.IsSolid(saved.cell)) (cell, yaw) = (saved.cell, saved.yaw);
            }
            PlacePlayer(cell, yaw);
            squad.Deploy(plan, Maze, Flow);
            Physics.SyncTransforms();
            Debug.Log("[Maze] Level " + Level + " " + plan.Id + " " + plan.Entry.Family);
            SetMode(GameMode.Playing);
            Changed?.Invoke();
        }

        private void RemoveMaze()
        {
            if (Maze == null) return;
            Maze.gameObject.SetActive(false); // Its colliders must be gone before a new maze appears.
            Destroy(Maze.gameObject);
            Maze = null;
        }

        private void PlacePlayer(int cell, float yaw)
        {
            player.Frozen = player.IsDown = false;
            player.Teleport(Maze.Center(cell) + Vector3.up * 0.05f, yaw);
        }

        private void Update()
        {
            if (Mode != GameMode.Playing) return;
            if (input.PausePressed)
            {
                Pause();
                return;
            }

            lanterns.Follow(player.transform.position);
            if (Flow.State == MissionState.Respawning && (_downFor += Time.deltaTime) >= DownSeconds) Respawn();
            if (!Flow.IsPlaying) return;
            Seconds += Time.deltaTime;
            _visited.Add(Maze.CellAt(player.transform.position));
            if (exit.IsOpen && exit.Contains(player.transform.position)) Flow.ReachExit();
        }

        private void OnNinjaDefeated(Ninja ninja)
        {
            if (Flow.Defeat(ninja.Id) && !Flow.IsOver) SaveMission();
        }

        private void OnFlowChanged()
        {
            if (Flow.State == MissionState.ExitActive && !exit.IsOpen) exit.SetOpen(true);
            if (Flow.State == MissionState.Victory)
            {
                player.Frozen = true;
                if (Level > 0)
                {
                    Progress.Complete(Level);
                    Progress.currentLevel = Mathf.Min(Level + 1, Campaign.Levels);
                }
            }
            if (Flow.IsOver) SaveMission();
            Changed?.Invoke();
        }

        private void OnDied()
        {
            player.Frozen = player.IsDown = true;
            _downFor = 0f;
            Flow.PlayerDied();
            SaveMission();
        }

        private void Respawn()
        {
            int cell = SafestVisitedCell(), dir = 0;
            while (!Plan.Maze.Linked(cell, dir)) dir++;
            health.Revive(ProtectSeconds);
            PlacePlayer(cell, dir * 90f);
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
