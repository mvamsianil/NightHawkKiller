using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NightHawkKiller.UI
{
    /// <summary>Every screen outside the action: home, levels, settings, developer, privacy, pause, results and leaving.</summary>
    public sealed class MenuController : MonoBehaviour
    {
        public enum Screens { None, Main, Levels, Settings, Pause, Result, Exit, Developer, Privacy, Confirm }

        private const float HomeAfterSeconds = 12f;

        private static readonly Color Paper = new Color(0.96f, 0.93f, 0.86f);
        private static readonly Color Ink = new Color(0.09f, 0.1f, 0.14f, 0.92f);
        private static readonly Color Vermilion = new Color(0.78f, 0.2f, 0.13f, 0.96f);
        private static readonly Color Done = new Color(0.16f, 0.42f, 0.27f, 0.96f);

        [SerializeField] private MazeGame game;
        [SerializeField] private WeaponController weapon;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private GameObject hud;
        [SerializeField] private TouchControls controls;
        [Tooltip("In the order of the Screens enum, without None")]
        [SerializeField] private GameObject[] panels;
        [SerializeField] private Text mainLevel, mainProgress;
        [SerializeField] private Text levelsHint;
        [SerializeField] private Text soundLevel, lookLevel;
        [SerializeField] private Text confirmTitle, confirmInfo;
        [SerializeField] private Text pauseTitle, pauseInfo;
        [SerializeField] private Text resultTitle, resultInfo;

        // Android sends its back button and back gesture as Escape. The gesture presses and releases at once,
        // so this must react to the event: looking at the key once per frame can miss it.
        private readonly InputAction _back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");

        private MenuButton[] _buttons;
        private Screens _below;
        private float _homeIn;

        public Screens Current { get; private set; }

        private void Awake()
        {
            _buttons = GetComponentsInChildren<MenuButton>(true);
            foreach (MenuButton button in _buttons) button.Button.onClick.AddListener(() => Press(button));
            _back.performed += _ => GoBack();
            game.ModeChanged += OnModeChanged;
            game.Changed += OnMissionChanged;
        }

        private void OnDestroy()
        {
            game.ModeChanged -= OnModeChanged;
            game.Changed -= OnMissionChanged;
            _back.Dispose();
        }

        private void OnEnable() => _back.Enable();
        private void OnDisable() => _back.Disable();

        /// <summary>One step back from wherever the player is.</summary>
        public void GoBack()
        {
            switch (Current)
            {
                case Screens.None: game.Pause(); break;
                case Screens.Main: Open(Screens.Exit); break;
                case Screens.Pause:
                case Screens.Confirm: game.Continue(); break;
                case Screens.Result: game.ShowMenu(); break;
                default: Open(_below); break;
            }
        }

        private void OnModeChanged()
        {
            hud.SetActive(game.Mode == GameMode.Playing);
            controls.enabled = game.Mode == GameMode.Playing;
            Open(game.Mode == GameMode.Menu ? Screens.Main : game.Mode == GameMode.Playing ? Screens.None
                : game.Reason == PauseReason.Pause ? Screens.Pause : Screens.Confirm);
        }

        private void OnMissionChanged()
        {
            if (!game.Flow.IsOver) return;
            controls.enabled = false;
            hud.SetActive(false);
            _homeIn = HomeAfterSeconds;
            Open(Screens.Result);
        }

        /// <summary>After a win the game goes home by itself.</summary>
        private void Update()
        {
            if (Current != Screens.Result || !Won) return;
            int before = Mathf.CeilToInt(_homeIn);
            _homeIn -= Time.unscaledDeltaTime;
            if (_homeIn <= 0f) game.ShowMenu();
            else if (Mathf.CeilToInt(_homeIn) != before) Refresh();
        }

        private bool Won => game.Flow != null && game.Flow.State == MissionState.Victory;

        private void Open(Screens screen)
        {
            if (Current == Screens.Main || Current == Screens.Pause) _below = Current;
            Current = screen;
            for (int i = 0; i < panels.Length; i++) panels[i].SetActive(i + 1 == (int)screen);
            Refresh();
        }

        private void Press(MenuButton button)
        {
            switch (button.Action)
            {
                case MenuAction.Play:
                    if (game.Progress.hasMission) game.ResumeSaved();
                    else game.PlayLevel(game.Progress.currentLevel);
                    break;
                case MenuAction.StartOver: game.PlayLevel(game.Progress.currentLevel); break;
                case MenuAction.Levels: Open(Screens.Levels); break;
                case MenuAction.Level:
                    if (game.Progress.hasMission && game.Progress.mission.level == button.Level) game.ResumeSaved();
                    else game.PlayLevel(button.Level);
                    break;
                case MenuAction.Settings: Open(Screens.Settings); break;
                case MenuAction.Developer: Open(Screens.Developer); break;
                case MenuAction.Privacy: Open(Screens.Privacy); break;
                case MenuAction.SlowerLook: ChangeControls(-1, game.Progress.aimAssist); break;
                case MenuAction.FasterLook: ChangeControls(1, game.Progress.aimAssist); break;
                case MenuAction.AimAssist: ChangeControls(0, !game.Progress.aimAssist); break;
                case MenuAction.Confirm:
                    if (game.Reason == PauseReason.Restart) game.Retry();
                    else game.ShowMenu();
                    break;
                case MenuAction.VolumeDown: ChangeVolume(-1); break;
                case MenuAction.VolumeUp: ChangeVolume(1); break;
                case MenuAction.Mute:
                    game.SetSound(game.Progress.volume, !game.Progress.muted);
                    Refresh();
                    break;
                case MenuAction.Back: Open(_below); break;
                case MenuAction.Continue: game.Continue(); break;
                case MenuAction.Retry: game.Retry(); break;
                case MenuAction.Skip: game.SkipLevel(); break;
                case MenuAction.SaveAndQuit: game.ShowMenu(); break;
                case MenuAction.Exit: Open(Screens.Exit); break;
                case MenuAction.ExitConfirmed: Application.Quit(); break;
            }
        }

        private void ChangeVolume(int step)
        {
            game.SetSound(game.Progress.volume + step, false);
            Refresh();
        }

        private void ChangeControls(int step, bool aimAssist)
        {
            game.SetControls(game.Progress.sensitivity + step, aimAssist);
            Refresh();
        }

        private void Refresh()
        {
            GameProgress progress = game.Progress;
            controls.Sensitivity = 0.4f + 0.12f * progress.sensitivity;
            bool won = Won;
            bool last = game.Level >= Campaign.Levels;
            foreach (MenuButton button in _buttons)
            {
                switch (button.Action)
                {
                    case MenuAction.Play: button.Label.text = (progress.hasMission ? "RESUME MISSION " : "PLAY MISSION ") + progress.currentLevel; break;
                    case MenuAction.StartOver: button.gameObject.SetActive(progress.hasMission); break;
                    case MenuAction.Mute: button.Label.text = progress.muted ? "SOUND IS OFF" : "SOUND IS ON"; break;
                    case MenuAction.AimAssist: button.Label.text = progress.aimAssist ? "AIM HELP IS ON" : "AIM HELP IS OFF"; break;
                    case MenuAction.SaveAndQuit:
                        if (Current == Screens.Result) button.Label.text = won ? "HOME (" + Mathf.CeilToInt(_homeIn) + ")" : "HOME";
                        break;
                    case MenuAction.Skip: button.gameObject.SetActive(!won && !last); break;
                    case MenuAction.Level:
                        bool open = progress.IsUnlocked(button.Level);
                        button.Button.interactable = open;
                        button.Label.color = open ? Paper : new Color(1f, 1f, 1f, 0.25f);
                        button.Face.color = button.Level == progress.currentLevel ? Vermilion : progress.IsCompleted(button.Level) ? Done : Ink;
                        break;
                }
            }

            mainLevel.text = "LEVEL " + progress.currentLevel + " OF " + Campaign.Levels;
            mainProgress.text = Name(Campaign.DifficultyOf(progress.currentLevel)) + "   ·   " + progress.completed.Count + " COMPLETED"
                + (progress.hasMission ? "\n" + progress.mission.defeated.Count + "/" + MissionPlan.EnemyCount + " NINJAS DOWN, "
                    + progress.mission.lives + " LIVES LEFT" : "");
            levelsHint.text = progress.hasMission
                ? "LEVEL " + progress.mission.level + " IS SAVED IN THE MIDDLE. STARTING ANOTHER LEVEL REPLACES IT." : "";
            soundLevel.text = progress.muted ? "OFF" : progress.volume * 10 + "%";
            lookLevel.text = progress.sensitivity.ToString();
            bool restart = game.Reason == PauseReason.Restart;
            confirmTitle.text = restart ? "RESTART THIS LEVEL?" : "LEAVE THIS LEVEL?";
            confirmInfo.text = restart ? "ALL TEN NINJAS COME BACK, AND YOU START WITH THREE LIVES." : "YOUR PROGRESS IS SAVED. YOU CAN RESUME FROM THE HOME PAGE.";
            if (game.Flow == null || Current != Screens.Pause && Current != Screens.Result) return;

            string title = "LEVEL " + game.Level + " OF " + Campaign.Levels;
            pauseTitle.text = "PAUSED";
            pauseInfo.text = title + "   ·   " + game.Flow.Defeated + "/" + MissionPlan.EnemyCount + " NINJAS DOWN";
            resultTitle.text = won ? "MISSION COMPLETE" : "GAME OVER";
            resultTitle.color = won ? new Color(0.45f, 1f, 0.65f) : new Color(0.95f, 0.25f, 0.16f);
            int seconds = Mathf.FloorToInt(game.Seconds);
            int accuracy = weapon.ShotsFired == 0 ? 0 : Mathf.RoundToInt(100f * weapon.ShotsHit / weapon.ShotsFired);
            resultInfo.text = (won ? "WELL DONE! YOU CLEARED LEVEL " + game.Level + " AND GOT OUT ALIVE." : title) + "\n\nNINJAS ELIMINATED   " + game.Flow.Defeated + "/" + MissionPlan.EnemyCount
                + "\nTIME   " + seconds / 60 + ":" + (seconds % 60).ToString("00")
                + "\nACCURACY   " + accuracy + "%     SHOTS   " + weapon.ShotsFired
                + "\nLIVES LEFT   " + game.Flow.Lives + "     DAMAGE TAKEN   " + Mathf.RoundToInt(health.DamageTaken);
        }

        private static string Name(Difficulty difficulty) => difficulty.ToString().ToUpperInvariant();
    }
}
