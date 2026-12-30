using System;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NightHawkKiller.UI
{
    /// <summary>Every screen outside the action: home, missions, settings, pause, results, questions and leaving.</summary>
    public sealed class MenuController : MonoBehaviour
    {
        public enum Screens { None, Main, Levels, Settings, Pause, Result, Exit, Confirm }

        /// <summary>What the Confirm screen is asking about.</summary>
        private enum Question { Restart, Leave, StartOver, Replace }

        private const float HomeAfterSeconds = 12f;
        private const float ArriveSeconds = 0.25f, HomeArriveSeconds = 0.6f, HomeSlide = 60f; // Short enough that nothing starts beyond the edge of the screen.

        [SerializeField] private MazeGame game;
        [SerializeField] private WeaponController weapon;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private PlayerAudio sounds;
        [SerializeField] private GameObject hud;
        [SerializeField] private TouchControls controls;
        [Tooltip("In the order of the Screens enum, without None")]
        [SerializeField] private CanvasGroup[] panels;
        [Header("Home")]
        [SerializeField] private RectTransform homeColumn;
        [SerializeField] private Text playInfo, completedText;
        [Header("Missions")]
        [SerializeField] private GameObject savedBar;
        [SerializeField] private Text savedInfo, levelsHint, levelsDone;
        [Tooltip("A few cards for the newest missions. There is no list of all, because there is no last one")]
        [SerializeField] private MenuButton[] missionCards;
        [SerializeField] private Sprite tick, padlock;
        [Header("Settings")]
        [Tooltip("The right-hand pages, in the order of the list on the left")]
        [SerializeField] private GameObject[] sections;
        [SerializeField] private Text soundLevel, lookLevel;
        [SerializeField] private Image soundPips, lookPips;
        [SerializeField] private MenuSwitch soundSwitch, vibrationSwitch, aimHelpSwitch;
        [SerializeField] private string contact;
        [Header("Other screens")]
        [SerializeField] private Text confirmTitle, confirmInfo;
        [SerializeField] private Text pauseTitle, pauseInfo;
        [SerializeField] private Text resultTitle, resultInfo;

        // Android sends its back button and back gesture as Escape. The gesture presses and releases at once,
        // so this must react to the event: looking at the key once per frame can miss it.
        private readonly InputAction _back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");

        private MenuButton[] _buttons;
        private Screens _below;
        private float _homeIn;
        private float _arrived;
        private Question _question;
        private int _askedLevel;

        public Screens Current { get; private set; }
        /// <summary>The settings page on show, counted from the top of the list.</summary>
        public int Section { get; private set; }
        /// <summary>Opens a link outside the game. Tests replace it.</summary>
        public Action<string> OpenLink { get; set; } = Application.OpenURL;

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
                case Screens.Pause: game.Continue(); break;
                case Screens.Confirm: SayNo(); break;
                case Screens.Result: game.ShowMenu(); break;
                default: Open(_below); break;
            }
        }

        private void OnModeChanged()
        {
            hud.SetActive(game.Mode == GameMode.Playing);
            controls.enabled = game.Mode == GameMode.Playing;
            if (game.Mode == GameMode.Menu) Open(Screens.Main);
            else if (game.Mode == GameMode.Playing) Open(Screens.None);
            else if (game.Reason == PauseReason.Pause) Open(Screens.Pause);
            else Ask(game.Reason == PauseReason.Restart ? Question.Restart : Question.Leave, game.Level);
        }

        private void OnMissionChanged()
        {
            if (!game.Flow.IsOver) return;
            controls.enabled = false;
            hud.SetActive(false);
            _homeIn = HomeAfterSeconds;
            Open(Screens.Result);
        }

        private void Update()
        {
            Arrive();
            // After a win the game goes home by itself.
            if (Current != Screens.Result || !Won) return;
            int before = Mathf.CeilToInt(_homeIn);
            _homeIn -= Time.unscaledDeltaTime;
            if (_homeIn <= 0f) game.ShowMenu();
            else if (Mathf.CeilToInt(_homeIn) != before) Refresh();
        }

        /// <summary>Screens fade in quickly, and the home page slides into place.</summary>
        private void Arrive()
        {
            if (Current == Screens.None) return;
            float seconds = Current == Screens.Main ? HomeArriveSeconds : ArriveSeconds;
            if (_arrived >= seconds) return;
            _arrived += Time.unscaledDeltaTime;
            float left = 1f - Mathf.Clamp01(_arrived / seconds);
            panels[(int)Current - 1].alpha = 1f - left * left;
            if (Current == Screens.Main) homeColumn.anchoredPosition = new Vector2(-HomeSlide * left * left * left, 0f);
        }

        private bool Won => game.Flow != null && game.Flow.State == MissionState.Victory;

        private void Open(Screens screen)
        {
            if (Current == Screens.Main || Current == Screens.Pause) _below = Current;
            Current = screen;
            for (int i = 0; i < panels.Length; i++) panels[i].gameObject.SetActive(i + 1 == (int)screen);
            if (screen != Screens.None) panels[(int)screen - 1].alpha = 0f;
            _arrived = 0f;
            Refresh();
        }

        private void Ask(Question question, int level)
        {
            _question = question;
            _askedLevel = level;
            Open(Screens.Confirm);
        }

        private void SayNo()
        {
            if (game.Mode == GameMode.Paused) game.Continue();
            else Open(Screens.Levels);
        }

        private void SayYes()
        {
            if (_question == Question.Leave) game.ShowMenu();
            else game.PlayLevel(_askedLevel);
        }

        /// <summary>Starts a level, but never throws away a half-played mission without asking.</summary>
        private void Choose(int level)
        {
            GameProgress progress = game.Progress;
            if (!progress.hasMission) game.PlayLevel(level);
            else if (progress.mission.level == level) game.ResumeSaved();
            else Ask(Question.Replace, level);
        }

        private void Press(MenuButton button)
        {
            GameProgress progress = game.Progress;
            sounds.PlayTap();
            switch (button.Action)
            {
                case MenuAction.Play:
                    if (progress.hasMission) game.ResumeSaved();
                    else game.PlayLevel(progress.currentLevel);
                    break;
                case MenuAction.StartOver: Ask(Question.StartOver, progress.mission.level); break;
                case MenuAction.Levels: Open(Screens.Levels); break;
                case MenuAction.Level: Choose(button.Level); break;
                case MenuAction.Settings: Open(Screens.Settings); break;
                case MenuAction.Section:
                    Section = button.Level;
                    Refresh();
                    break;
                case MenuAction.SlowerLook: ChangeControls(-1, progress.aimAssist); break;
                case MenuAction.FasterLook: ChangeControls(1, progress.aimAssist); break;
                case MenuAction.AimAssist: ChangeControls(0, !progress.aimAssist); break;
                case MenuAction.VolumeDown: ChangeVolume(-1); break;
                case MenuAction.VolumeUp: ChangeVolume(1); break;
                case MenuAction.Mute:
                    game.SetSound(progress.volume, !progress.muted);
                    Refresh();
                    break;
                case MenuAction.Vibration:
                    game.SetVibration(!progress.vibration);
                    Refresh();
                    break;
                case MenuAction.Graphics:
                    game.SetGraphics((GraphicsLevel)button.Level);
                    Refresh();
                    break;
                case MenuAction.Feedback:
                    OpenLink("mailto:" + contact + "?subject=" + Uri.EscapeDataString(Application.productName + " " + Application.version + " feedback"));
                    break;
                case MenuAction.Confirm: SayYes(); break;
                case MenuAction.Back: Open(_below); break;
                case MenuAction.Continue:
                    if (Current == Screens.Confirm) SayNo();
                    else game.Continue();
                    break;
                case MenuAction.Retry: game.Retry(); break;
                case MenuAction.Skip: game.SkipLevel(); break;
                case MenuAction.SaveAndQuit: game.ShowMenu(); break;
                case MenuAction.ExitConfirmed: Application.Quit(); break;
            }
        }

        private void ChangeVolume(int step)
        {
            game.SetSound(game.Progress.volume + step, false);
            Refresh();
        }

        private void ChangeControls(int look, bool aimAssist)
        {
            game.SetControls(game.Progress.sensitivity + look, aimAssist);
            Refresh();
        }

        private static float Speed(int setting) => 0.4f + 0.12f * setting;

        private void Refresh()
        {
            GameProgress progress = game.Progress;
            controls.Sensitivity = Speed(progress.sensitivity);
            if (Current == Screens.Levels) DealCards(progress);
            foreach (MenuButton button in _buttons) Refresh(button, progress);
            switch (Current)
            {
                case Screens.Main: ShowHome(progress); break;
                case Screens.Levels: ShowLevels(progress); break;
                case Screens.Settings: ShowSettings(progress); break;
                case Screens.Confirm: ShowQuestion(progress); break;
                case Screens.Pause: ShowPause(); break;
                case Screens.Result: ShowResult(); break;
            }
        }

        private void Refresh(MenuButton button, GameProgress progress)
        {
            bool shown = button.gameObject.activeInHierarchy; // Some actions stand on two screens, with other words on each.
            switch (button.Action)
            {
                case MenuAction.Play: button.Label.text = progress.hasMission ? "RESUME" : "PLAY"; break;
                case MenuAction.Continue: if (shown && Current == Screens.Confirm) button.Label.text = game.Mode == GameMode.Paused ? "KEEP PLAYING" : "CANCEL"; break;
                case MenuAction.SaveAndQuit:
                    if (!shown || Current != Screens.Result) break;
                    button.Label.text = Won ? "HOME (" + Mathf.CeilToInt(_homeIn) + ")" : "HOME";
                    break;
                case MenuAction.Retry:
                    if (!shown || Current != Screens.Result) break;
                    button.Label.text = Won ? "PLAY AGAIN" : "TRY AGAIN";
                    button.Face.color = Won ? Palette.Card : Palette.Chosen; // The bright button is the one most players want.
                    break;
                case MenuAction.Skip:
                    if (!shown) break;
                    // One mission can be left out. Before the next one, it has to be finished.
                    int owed = progress.Owed(game.Level);
                    bool next = Current == Screens.Result && Won;
                    button.Label.text = next ? "NEXT MISSION" : owed > 0 ? "FINISH MISSION " + owed + " FIRST" : "SKIP MISSION";
                    button.Label.color = owed > 0 ? Palette.Faint : Palette.Words;
                    button.Button.interactable = owed == 0;
                    button.Face.color = next ? Palette.Chosen : Palette.Card;
                    break;
                case MenuAction.Section: button.Face.color = button.Level == Section ? Palette.Chosen : Palette.Quiet; break;
                case MenuAction.Graphics: button.Face.color = button.Level == progress.graphics ? Palette.Chosen : Palette.Card; break;
                case MenuAction.Level:
                    bool open = progress.IsUnlocked(button.Level), done = progress.IsCompleted(button.Level);
                    button.Button.interactable = open;
                    button.Label.color = open ? Palette.Words : Palette.Faint;
                    button.Face.color = button.Level == progress.currentLevel ? Palette.Chosen : done ? Palette.Done : Palette.Card;
                    button.Mark.enabled = done || !open;
                    button.Mark.sprite = done ? tick : padlock;
                    button.Mark.color = done ? Palette.Words : Palette.Faint;
                    break;
            }
        }

        private void ShowHome(GameProgress progress)
        {
            playInfo.text = ("MISSION " + progress.currentLevel + "  ·  " + (progress.hasMission ? Saved(progress)
                : game.PlaceOf(progress.currentLevel).ToUpperInvariant() + "  ·  " + Name(LevelRules.For(progress.currentLevel).Difficulty))).Replace(' ', '\u00a0');
            completedText.text = Completed(progress);
        }

        /// <summary>The cards show the newest open missions and the one that comes next.</summary>
        private void DealCards(GameProgress progress)
        {
            int next = progress.unlocked + 1, first = Mathf.Max(1, next - missionCards.Length + 1);
            for (int i = 0; i < missionCards.Length; i++)
            {
                MenuButton card = missionCards[i];
                card.Level = first + i;
                card.gameObject.SetActive(card.Level <= next);
                card.Label.text = card.Level.ToString();
                card.Note.text = LevelRules.For(card.Level).Ninjas + " NINJAS";
            }
        }

        private void ShowLevels(GameProgress progress)
        {
            levelsDone.text = Completed(progress);
            savedBar.SetActive(progress.hasMission);
            levelsHint.enabled = !progress.hasMission;
            savedInfo.text = "MISSION " + progress.mission.level + " IN PROGRESS\n" + Saved(progress);
        }

        private void ShowSettings(GameProgress progress)
        {
            for (int i = 0; i < sections.Length; i++) sections[i].SetActive(i == Section);
            soundSwitch.Show(!progress.muted);
            soundLevel.text = progress.volume * 10 + "%";
            soundPips.fillAmount = progress.volume / 10f;
            vibrationSwitch.Show(progress.vibration);
            lookLevel.text = progress.sensitivity.ToString();
            lookPips.fillAmount = progress.sensitivity / 10f;
            aimHelpSwitch.Show(progress.aimAssist);
        }

        private void ShowQuestion(GameProgress progress)
        {
            const string fresh = "ALL THE NINJAS COME BACK TO PLAY.";
            (confirmTitle.text, confirmInfo.text) = _question switch
            {
                Question.Restart => ("START AGAIN?", fresh),
                Question.StartOver => ("START MISSION " + _askedLevel + " AGAIN?", fresh),
                Question.Replace => ("PLAY MISSION " + _askedLevel + " INSTEAD?", "MISSION " + progress.mission.level + " IS IN PROGRESS. IT WILL START FROM THE BEGINNING NEXT TIME."),
                _ => ("LEAVE THIS MISSION?", "YOUR GAME IS SAVED. GO ON ANY TIME FROM THE HOME PAGE.")
            };
        }

        private void ShowPause()
        {
            pauseTitle.text = "PAUSED";
            pauseInfo.text = Title() + "   ·   " + game.Flow.Defeated + " OF " + game.Flow.Total + " NINJAS TAGGED";
        }

        private void ShowResult()
        {
            resultTitle.text = Won ? "HOORAY!" : "SPLAT!";
            resultTitle.color = Won ? Palette.Pink : Palette.Words;
            int seconds = Mathf.FloorToInt(game.Seconds);
            int accuracy = weapon.ShotsFired == 0 ? 0 : Mathf.RoundToInt(100f * weapon.ShotsHit / weapon.ShotsFired);
            resultInfo.text = (Won ? "YOU TAGGED ALL " + game.Flow.Total + " AND FOUND THE RAINBOW IN MISSION " + game.Level
                    : "YOU ARE COVERED IN PAINT! YOU TAGGED " + game.Flow.Defeated + " OF " + game.Flow.Total + " NINJAS")
                + "\n\nTIME   " + seconds / 60 + ":" + (seconds % 60).ToString("00")
                + "\nCOLOR BALLS   " + weapon.ShotsFired + "     ON TARGET   " + accuracy + "%"
                + (Won ? "\nSTILL CLEAN   " + Mathf.CeilToInt(health.Health) + "%" : "");
        }

        private string Title() => "MISSION " + game.Level;

        private static string Saved(GameProgress progress) => progress.mission.defeated.Count + " OF " + LevelRules.For(progress.mission.level).Ninjas + " NINJAS TAGGED";

        private static string Completed(GameProgress progress) => progress.completed.Count + (progress.completed.Count == 1 ? " MISSION DONE" : " MISSIONS DONE");

        private static string Name(Difficulty difficulty) => difficulty.ToString().ToUpperInvariant();
    }
}
