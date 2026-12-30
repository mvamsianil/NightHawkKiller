using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.UI;
using NightHawkKiller.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NightHawkKiller.Tests
{
    /// <summary>Plays the real mission scene.</summary>
    public class MazeSceneTests
    {
        private MazeGame _game;
        private PlayerController _player;
        private PlayerHealth _health;
        private WeaponController _weapon;
        private MenuController _menus;
        private string _folder;
        private int _round;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _folder = Path.Combine(Application.temporaryCachePath, "progress-test");
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            Directory.CreateDirectory(_folder);
            SaveStore.Folder = _folder; // Never the player's own progress.
            _round = 1; // Every test already starts in level 1.
            yield return Open();
            _game.PlayLevel(1);
            yield return null;
        }

        private IEnumerator Open()
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("Maze");
            _game = Object.FindAnyObjectByType<MazeGame>();
            _player = Object.FindAnyObjectByType<PlayerController>();
            _health = _player.GetComponent<PlayerHealth>();
            _weapon = Object.FindAnyObjectByType<WeaponController>();
            _menus = Object.FindAnyObjectByType<MenuController>();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            SaveStore.Folder = null;
        }

        /// <summary>Another campaign level, going round all five difficulties and never repeating. The place changes every time.</summary>
        private void NextMaze()
        {
            int[] first = { 1, 6, 13, 21, 31 }, count = { 5, 7, 8, 10, 32 };
            int tier = _round % 5;
            _game.Load(Campaign.Create(first[tier] + _round / 5 % count[tier], _game.Library));
            _round++;
        }

        /// <summary>Presses a button the way a finger does: whatever is on top at that point gets the tap.</summary>
        private IEnumerator Tap(MenuAction action, int level = 0)
        {
            yield return null; // A screen can only be touched once it has been drawn.
            MenuButton button = _menus.GetComponentsInChildren<MenuButton>().Single(b => b.Action == action && b.Level == level);
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var scroll = button.GetComponentInParent<UnityEngine.UI.ScrollRect>();
            if (scroll != null)
            {
                float height = scroll.viewport.rect.height, room = Mathf.Max(0f, scroll.content.rect.height - height);
                scroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(-rect.localPosition.y - height * 0.5f, 0f, room));
                Canvas.ForceUpdateCanvases();
            }
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
                Assert.IsTrue(corner.x >= -1f && corner.y >= -1f && corner.x <= Screen.width + 1f && corner.y <= Screen.height + 1f, action + " is off the screen");
            var pointer = new PointerEventData(EventSystem.current) { position = rect.TransformPoint(rect.rect.center) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits, action.ToString());
            Assert.AreEqual(button, hits[0].gameObject.GetComponentInParent<MenuButton>(), action + " is covered");
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        private string[] Texts() => _menus.GetComponentsInChildren<UnityEngine.UI.Text>().Select(t => t.text).ToArray();

        private static float Width(TouchButton button) => ((RectTransform)button.transform).rect.width * button.transform.lossyScale.x;

        private TouchButton Touch(TouchControl control) => Object.FindAnyObjectByType<TouchControls>().GetComponentsInChildren<TouchButton>().Single(b => b.Control == control);

        private IEnumerator Press(TouchControl control)
        {
            var touch = Object.FindAnyObjectByType<TouchControls>();
            touch.BeginTouch(1, Touch(control).ScreenCenter);
            yield return null;
            touch.EndTouch(1);
            yield return null;
        }

        /// <summary>Walks onto a cell with nobody left to interfere.</summary>
        private IEnumerator StandOn(int cell)
        {
            _player.Teleport(_game.Maze.Center(cell) + Vector3.up * 0.05f, 0f);
            yield return null;
            yield return null;
        }

        private static void Kill(Ninja ninja) => ninja.GetComponent<Damageable>().ApplyDamage(1000f);

        /// <summary>Stands the player in the open, a few metres along a ninja's line of sight.</summary>
        private void Confront(Ninja ninja)
        {
            foreach (Ninja other in _game.Squad.Ninjas) if (other != ninja) other.Disappear();
            MazeLayout maze = _game.Plan.Maze;
            int cell = _game.Maze.CellAt(ninja.transform.position), dir = 0;
            while (!maze.Linked(cell, dir)) dir++;
            Vector3 at = _game.Maze.Center(maze.Neighbor(cell, dir));
            _player.Teleport(at + Vector3.up * 0.05f, MazeLayout.Opposite(dir) * 90f);
            ninja.transform.rotation = Quaternion.LookRotation(BuiltMaze.Direction(dir));
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator BuiltWalls_MatchTheGrid_InManyMazes()
        {
            for (int round = 0; round < 32; round++)
            {
                NextMaze();
                yield return null;
                BuiltMaze built = _game.Maze;
                MazeLayout maze = built.Maze;
                foreach (Ninja ninja in _game.Squad.Ninjas) ninja.Disappear();
                Physics.SyncTransforms();
                for (int cell = 0; cell < maze.Count; cell++)
                {
                    if (maze.IsSolid(cell)) continue;
                    Vector3 low = built.Center(cell) + Vector3.up * 0.45f, high = low + Vector3.up;
                    Assert.IsFalse(Physics.CheckCapsule(low, high, 0.35f), _game.Plan.Id + " centre " + cell);
                    for (int dir = 0; dir < 4; dir++)
                    {
                        // The player's own width must fit through every opening, and not even a ball through a wall.
                        Vector3 way = BuiltMaze.Direction(dir);
                        if (maze.Linked(cell, dir))
                            Assert.IsFalse(Physics.CapsuleCast(low, high, 0.35f, way, BuiltMaze.CellSize), _game.Plan.Id + " blocked " + cell);
                        else
                            Assert.IsTrue(Physics.Raycast(high, way, BuiltMaze.CellSize), _game.Plan.Id + " gap " + cell);
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator DefeatedNinja_IsRemovedForGood_AndCountedOnce()
        {
            Ninja ninja = _game.Squad.Ninjas[0];
            Kill(ninja);
            Kill(ninja);
            Assert.AreEqual(1, _game.Flow.Defeated);
            Assert.IsFalse(ninja.GetComponentsInChildren<Collider>().Any(c => c.enabled), "must not block shots");
            yield return new WaitForSeconds(1.4f);
            Assert.IsFalse(ninja.gameObject.activeSelf, "body must be gone");
            Assert.IsFalse(AimTarget.All.Any(a => a.gameObject == ninja.gameObject), "aim assist must forget it");
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(9, _game.Squad.Ninjas.Count(n => n.IsAlive));
        }

        [UnityTest]
        public IEnumerator Exit_StaysSealedUntilTheLastNinja_ThenWins_AndNextMazeStartsFresh()
        {
            Vector3 exit = _game.Maze.Center(_game.Plan.Exit) + Vector3.up * 0.05f;
            for (int i = 0; i < 9; i++) Kill(_game.Squad.Ninjas[i]);
            _player.Teleport(exit, 0f);
            yield return null;
            yield return null;
            Assert.IsFalse(_game.Exit.IsOpen);
            Assert.AreEqual(MissionState.Hunting, _game.Flow.State, "nine is not enough");

            Kill(_game.Squad.Ninjas[9]);
            Assert.IsTrue(_game.Exit.IsOpen);
            yield return null;
            yield return null;
            Assert.AreEqual(MissionState.Victory, _game.Flow.State);

            string id = _game.Plan.Id;
            GameObject old = _game.Maze.gameObject;
            NextMaze();
            yield return null;
            Assert.AreNotEqual(id, _game.Plan.Id);
            Assert.AreEqual(0, _game.Flow.Defeated);
            Assert.IsFalse(_game.Exit.IsOpen);
            Assert.IsFalse(_player.Frozen);
            Assert.AreEqual(_game.Plan.Rules.Ninjas, _game.Squad.Ninjas.Count(n => n.IsAlive));
            Assert.IsTrue(old == null, "old maze must be destroyed");
        }

        [UnityTest]
        public IEnumerator EveryArchetype_NoticesAndHurtsAPlayerInPlainView()
        {
            foreach (NinjaKind kind in new[] { NinjaKind.Scout, NinjaKind.Ambush, NinjaKind.Hunter, NinjaKind.Elite })
            {
                while (!_game.Plan.Kinds.Contains(kind)) { NextMaze(); yield return null; }
                _game.Load(_game.Plan);
                Time.timeScale = 3f; // Starting a level sets normal speed.
                yield return null;
                Ninja ninja = _game.Squad.Ninjas[_game.Plan.Kinds.IndexOf(kind)];
                Confront(ninja);
                float until = Time.time + 15f;
                while (_health.Health >= PlayerHealth.Max && Time.time < until) yield return null;
                Assert.Less(_health.Health, PlayerHealth.Max, kind + " never landed an attack, state " + ninja.Brain.State);
            }
        }

        [UnityTest]
        public IEnumerator PlayerBehindAWall_IsNeverSeen()
        {
            for (int round = 0; round < 12; round++)
            {
                NextMaze();
                yield return null;
                MazeLayout maze = _game.Plan.Maze;
                Ninja ninja = _game.Squad.Ninjas[0];
                foreach (Ninja other in _game.Squad.Ninjas) if (other != ninja) other.Disappear();
                int cell = _game.Maze.CellAt(ninja.transform.position), hidden = -1;
                for (int dir = 0; dir < 4; dir++)
                    if (!maze.Linked(cell, dir) && maze.Neighbor(cell, dir) >= 0 && !maze.IsSolid(maze.Neighbor(cell, dir))) hidden = dir;
                if (hidden < 0) continue;
                Vector3 way = BuiltMaze.Direction(hidden);
                _player.Teleport(_game.Maze.Center(maze.Neighbor(cell, hidden)) + Vector3.up * 0.05f, 0f);
                ninja.transform.rotation = Quaternion.LookRotation(way);
                Physics.SyncTransforms();
                yield return new WaitForSeconds(0.25f);
                Assert.IsFalse(ninja.SeesPlayer, _game.Plan.Id);
            }
        }

        [UnityTest]
        public IEnumerator Ninjas_NeverWalkThroughWalls_WhileHunting()
        {
            for (int round = 0; round < 3; round++)
            {
                NextMaze();
                Time.timeScale = 4f; // Starting a level sets normal speed.
                yield return null;
                foreach (Ninja ninja in _game.Squad.Ninjas) ninja.Brain.Hunt(_game.Plan.Entrance);
                float until = Time.time + 24f;
                while (Time.time < until)
                {
                    _health.Revive(0f);
                    foreach (Ninja ninja in _game.Squad.Ninjas)
                        Assert.IsFalse(Physics.CheckSphere(ninja.transform.position + Vector3.up * 0.8f, 0.12f, Ninja.SolidMask),
                            _game.Plan.Id + " ninja " + ninja.Id + " " + ninja.Brain.State + " at " + ninja.transform.position);
                    yield return null;
                }
                int arrived = _game.Squad.Ninjas.Count(n => _game.Squad.StepsFromPlayer(_game.Maze.CellAt(n.transform.position)) <= 6);
                Assert.GreaterOrEqual(arrived, 5, "most should have reached the player");
            }
        }

        [UnityTest]
        public IEnumerator Paint_TakesTheBarDown_AndNeverFadesByItself()
        {
            foreach (Ninja ninja in _game.Squad.Ninjas) ninja.Disappear();
            UnityEngine.UI.Image bar = _game.GetComponentsInChildren<UnityEngine.UI.Image>(true).Concat(Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsSortMode.None)).First(i => i.name == "CleanFill");
            yield return null;
            Assert.AreEqual(1f, bar.fillAmount, 0.001f, "full when clean");
            _health.Revive(0f);
            _health.Damage(30f, Vector3.zero);
            yield return null;
            Assert.AreEqual(0.7f, bar.fillAmount, 0.001f);
            yield return new WaitForSeconds(6f); // It used to begin to fade after four.
            Assert.AreEqual(70f, _health.Health);
            Assert.AreEqual(0.7f, bar.fillAmount, 0.001f);
        }

        [UnityTest]
        public IEnumerator CoveredInPaint_EndsTheMission_AndTryingAgainStartsFromTheBeginning()
        {
            Kill(_game.Squad.Ninjas[0]);
            _health.Revive(0f);
            _health.Damage(500f, Vector3.zero, PopColors.Rainbow[3]);
            Assert.AreEqual(MissionState.Covered, _game.Flow.State);
            Assert.AreEqual(PopColors.Rainbow[3], _health.HitColor);
            Assert.IsTrue(_player.Frozen);
            Assert.IsFalse(SaveStore.Load().hasMission, "closing the game now must not give the life back");
            yield return new WaitForSeconds(2.1f);
            Assert.AreEqual(MissionState.Lost, _game.Flow.State);
            Assert.AreEqual(MenuController.Screens.Result, _menus.Current);
            CollectionAssert.Contains(Texts(), "SPLAT!");
            CollectionAssert.Contains(Texts(), "TRY AGAIN");
            Assert.IsTrue(Texts().Any(t => t.Contains("YOU TAGGED 1 OF 10 NINJAS")));
            Assert.IsFalse(_game.Progress.hasMission);
            Assert.IsFalse(_game.Progress.IsCompleted(1));
            yield return new WaitForSecondsRealtime(1f);
            yield return Tap(MenuAction.Retry);
            yield return null;
            Assert.AreEqual(GameMode.Playing, _game.Mode);
            Assert.AreEqual(1, _game.Level);
            Assert.AreEqual(0, _game.Flow.Defeated);
            Assert.AreEqual(10, _game.Squad.Ninjas.Count(n => n.IsAlive));
            Assert.AreEqual(PlayerHealth.Max, _health.Health);
            Assert.AreEqual(60, _weapon.Weapon.Balls);
        }

        [UnityTest]
        public IEnumerator Menu_ShowsTheLevelAndTotal_AndPlays()
        {
            _game.ShowMenu();
            yield return null;
            Assert.AreEqual(MenuController.Screens.Main, _menus.Current);
            CollectionAssert.AreEquivalent(new[] { MenuAction.Play, MenuAction.Levels, MenuAction.Settings },
                _menus.GetComponentsInChildren<MenuButton>().Select(b => b.Action), "the home page has nothing else");
            Assert.IsTrue(Texts().Any(t => t.StartsWith("MISSION\u00a01\u00a0")));
            CollectionAssert.Contains(Texts(), "0 MISSIONS DONE");
            CollectionAssert.Contains(Texts(), "v" + Application.version);
            Assert.IsFalse(_game.Squad.Ninjas.Any(n => n.IsAlive), "no ninja may hunt behind the menu");
            yield return Tap(MenuAction.Levels);
            Assert.IsFalse(_menus.GetComponentsInChildren<MenuButton>().Single(b => b.Action == MenuAction.Level && b.Level == 2).Button.interactable, "locked");
            yield return Tap(MenuAction.Back);
            _menus.GoBack();
            Assert.AreEqual(MenuController.Screens.Exit, _menus.Current, "back on the main menu offers to leave the game");
            yield return Tap(MenuAction.Back);
            yield return Tap(MenuAction.Play);
            yield return null;
            Assert.AreEqual(GameMode.Playing, _game.Mode);
        }

        private string[] SettingsNames() => _menus.GetComponentsInChildren<MenuButton>().Where(b => b.Action == MenuAction.Section)
            .OrderBy(b => b.Level).Select(b => b.Label.text).ToArray();

        /// <summary>Taps an entry in the list on the left and waits for its page.</summary>
        private IEnumerator OpenSection(string name)
        {
            yield return Tap(MenuAction.Section, System.Array.IndexOf(SettingsNames(), name));
            yield return null;
            Assert.AreEqual(2, Texts().Count(t => t == name), name + " must be in the list and at the top of its page");
        }

        [UnityTest]
        public IEnumerator Settings_EverySectionOpens_AndEachControlWorks()
        {
            _game.ShowMenu();
            yield return Tap(MenuAction.Settings);
            CollectionAssert.AreEqual(new[] { "SOUNDS & VIBRATION", "CAMERA SPEED", "AIM HELP", "GRAPHICS", "GAME INFO", "PRIVACY", "DEVELOPER INFO", "FEEDBACK" }, SettingsNames());

            yield return OpenSection("SOUNDS & VIBRATION");
            yield return Tap(MenuAction.VolumeDown);
            Assert.AreEqual(0.9f, AudioListener.volume, 0.001f);
            yield return Tap(MenuAction.Mute);
            Assert.AreEqual(0f, AudioListener.volume);
            yield return Tap(MenuAction.Mute);
            yield return Tap(MenuAction.Vibration);
            Assert.IsFalse(Haptics.Enabled);

            var controls = Object.FindAnyObjectByType<TouchControls>(FindObjectsInactive.Include);
            float speed = controls.Sensitivity;
            yield return OpenSection("CAMERA SPEED");
            yield return Tap(MenuAction.FasterLook);
            Assert.AreEqual(6, _game.Progress.sensitivity);
            Assert.Greater(controls.Sensitivity, speed);
            yield return Tap(MenuAction.Section, System.Array.IndexOf(SettingsNames(), "AIM HELP"));
            yield return null;
            yield return Tap(MenuAction.AimAssist);
            Assert.IsFalse(_player.GetComponent<AimAssist>().enabled);

            yield return OpenSection("GRAPHICS");
            yield return Tap(MenuAction.Graphics, (int)GraphicsLevel.High);

            yield return OpenSection("GAME INFO");
            Assert.IsTrue(Texts().Any(t => t.Contains(Application.version) && t.Contains("Color blaster")));
            yield return OpenSection("PRIVACY");
            Assert.IsTrue(Texts().Any(t => t.Contains("mvamsianil@gmail.com") && t.Contains("It has no accounts")));
            yield return OpenSection("DEVELOPER INFO");
            Assert.IsTrue(Texts().Any(t => t.Contains("Vamsi Anil Modali") && t.Contains(Application.version)));
            yield return OpenSection("FEEDBACK");
            string opened = null;
            _menus.OpenLink = link => opened = link;
            yield return Tap(MenuAction.Feedback);
            StringAssert.StartsWith("mailto:mvamsianil@gmail.com?subject=Color%20Pop%20Ninjas%20" + Application.version, opened);

            GameProgress saved = SaveStore.Load();
            Assert.AreEqual(9, saved.volume);
            Assert.IsFalse(saved.vibration || saved.aimAssist);
            Assert.AreEqual((6, (int)GraphicsLevel.High), (saved.sensitivity, saved.graphics), "every change is saved at once");
            yield return Tap(MenuAction.Back);
            Assert.AreEqual(MenuController.Screens.Main, _menus.Current);
        }

        [UnityTest]
        public IEnumerator SettingsFromPause_ReturnToThePausedGame()
        {
            _game.Pause();
            yield return Tap(MenuAction.Settings);
            yield return OpenSection("PRIVACY");
            _menus.GoBack();
            Assert.AreEqual(MenuController.Screens.Pause, _menus.Current);
            Assert.AreEqual(GameMode.Paused, _game.Mode);
        }

        [UnityTest]
        public IEnumerator Graphics_ChangeThePicture_AndLeaveTheProjectAsItWas()
        {
            var pipeline = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            Light sun = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(l => l.type == LightType.Directional);
            _game.SetGraphics(GraphicsLevel.Low);
            Assert.AreEqual(0.6f, pipeline.renderScale, 0.01f);
            Assert.AreEqual(LightShadows.None, sun.shadows);
            _game.SetGraphics(GraphicsLevel.Medium);
            Assert.AreEqual(0.8f, pipeline.renderScale, 0.01f, "medium is the original picture");
            Assert.AreEqual(1, pipeline.msaaSampleCount);
            Assert.AreEqual(LightShadows.Hard, sun.shadows);
            _game.SetGraphics(GraphicsLevel.High);
            Assert.AreEqual(1f, pipeline.renderScale, 0.01f);
            PictureQuality.Restore();
            Assert.AreEqual(1, pipeline.msaaSampleCount);
            yield break;
        }

        [UnityTest]
        public IEnumerator Phone_BuzzesForHitsAndKills_UnlessSwitchedOff()
        {
            int before = Haptics.Count;
            _health.Revive(0f);
            _health.Damage(10f, Vector3.zero);
            Assert.AreEqual(before + 1, Haptics.Count);
            Kill(_game.Squad.Ninjas[0]);
            Assert.AreEqual(before + 2, Haptics.Count);
            _game.SetVibration(false);
            _health.Damage(10f, Vector3.zero);
            Assert.AreEqual(before + 2, Haptics.Count);
            yield break;
        }

        [UnityTest]
        public IEnumerator Missions_NeverThrowAwayAHalfPlayedOne_WithoutAsking()
        {
            _game.Progress.unlocked = 3;
            Kill(_game.Squad.Ninjas[0]);
            _game.Pause();
            _game.ShowMenu();
            CollectionAssert.Contains(Texts(), "RESUME");
            foreach (bool other in new[] { false, true })
            {
                yield return Tap(MenuAction.Levels);
                Assert.IsTrue(Texts().Any(t => t.StartsWith("MISSION 1 IN PROGRESS") && t.Contains("1 OF 10")));
                yield return other ? Tap(MenuAction.Level, 3) : Tap(MenuAction.StartOver);
                Assert.AreEqual(MenuController.Screens.Confirm, _menus.Current);
                yield return Tap(MenuAction.Continue);
                Assert.AreEqual(MenuController.Screens.Levels, _menus.Current);
                Assert.AreEqual(1, _game.Progress.mission.defeated.Count, "nothing lost by saying no");
                _menus.GoBack();
            }
            yield return Tap(MenuAction.Levels);
            yield return Tap(MenuAction.Level, 1);
            Assert.AreEqual(1, _game.Flow.Defeated, "its own card resumes it");
            _game.Pause();
            _game.ShowMenu();
            yield return Tap(MenuAction.Levels);
            yield return Tap(MenuAction.StartOver);
            yield return Tap(MenuAction.Confirm);
            Assert.AreEqual((GameMode.Playing, 1, 0), (_game.Mode, _game.Level, _game.Flow.Defeated));
            _game.Pause();
            _game.ShowMenu();
            yield return Tap(MenuAction.Levels);
            yield return Tap(MenuAction.Level, 3);
            yield return Tap(MenuAction.Confirm);
            Assert.AreEqual((GameMode.Playing, 3), (_game.Mode, _game.Level));
        }

        [UnityTest]
        public IEnumerator Pause_StopsEverything_ContinueGoesOn_SkipOpensTheNextLevel()
        {
            var touch = Object.FindAnyObjectByType<TouchControls>();
            TouchButton[] all = touch.GetComponentsInChildren<TouchButton>();
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            foreach (TouchButton a in all)
            {
                Assert.IsTrue(screen.Contains(a.ScreenCenter), a.name);
                foreach (TouchButton b in all)
                {
                    if (a == b) continue;
                    float reach = (Width(a) + Width(b)) * 0.5f;
                    Assert.GreaterOrEqual(Vector2.Distance(a.ScreenCenter, b.ScreenCenter), reach, a.name + " / " + b.name);
                }
            }
            touch.BeginTouch(1, all.Single(b => b.Control == TouchControl.Pause).ScreenCenter);
            yield return null;
            yield return null;
            Assert.AreEqual(GameMode.Paused, _game.Mode);
            float seconds = _game.Seconds;
            Vector3[] places = _game.Squad.Ninjas.Select(n => n.transform.position).ToArray();
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(seconds, _game.Seconds);
            CollectionAssert.AreEqual(places, _game.Squad.Ninjas.Select(n => n.transform.position).ToArray());

            yield return Tap(MenuAction.Continue);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(GameMode.Playing, _game.Mode);
            Assert.Greater(_game.Seconds, seconds);

            _menus.GoBack(); // Android's back button.
            Assert.AreEqual(GameMode.Paused, _game.Mode);
            yield return Tap(MenuAction.Skip);
            yield return null;
            Assert.AreEqual(2, _game.Level);
            Assert.AreEqual(GameMode.Playing, _game.Mode);
            Assert.IsFalse(_game.Progress.IsCompleted(1), "a skipped level is not a completed one");
        }

        [UnityTest]
        public IEnumerator BackGesture_IsNeverMissed_EvenWithinOneFrame()
        {
            InputSettings settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; // Tests run without a focused window.
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Keyboard keys = InputSystem.AddDevice<Keyboard>();
            try
            {
                for (int press = 1; press <= 6; press++)
                {
                    InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Escape));
                    InputSystem.QueueStateEvent(keys, new KeyboardState());
                    yield return null;
                    yield return null;
                    Assert.AreEqual(press % 2 == 1 ? GameMode.Paused : GameMode.Playing, _game.Mode, "press " + press);
                }
            }
            finally
            {
                InputSystem.RemoveDevice(keys);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editor;
            }
        }

        [UnityTest]
        public IEnumerator StopAndPlayLater_SurvivesRestartingTheGame()
        {
            Kill(_game.Squad.Ninjas[2]);
            Kill(_game.Squad.Ninjas[7]);
            _health.Revive(0f);
            _health.Damage(40f, Vector3.zero);
            _weapon.ResetForMission(new MissionSnapshot { shotsFired = 9, shotsHit = 4, weapons = new List<CarriedWeapon> { new CarriedWeapon { balls = 22 } } });
            int cell = Enumerable.Range(0, _game.Plan.Maze.Count).Last(c => !_game.Plan.Maze.IsSolid(c) && c != _game.Plan.Exit);
            _player.Teleport(_game.Maze.Center(cell) + Vector3.up * 0.05f, 90f);
            string id = _game.Plan.Id;
            _game.Pause();
            yield return Tap(MenuAction.SaveAndQuit);
            yield return null;
            Assert.AreEqual(GameMode.Menu, _game.Mode);

            yield return Open(); // As if the app had been closed.
            Assert.AreEqual(GameMode.Menu, _game.Mode);
            yield return Tap(MenuAction.Play);
            Assert.AreEqual(id, _game.Plan.Id);
            Assert.AreEqual(2, _game.Flow.Defeated);
            Assert.IsFalse(_game.Squad.Ninjas[2].IsAlive || _game.Squad.Ninjas[7].IsAlive, "the defeated stay defeated");
            Assert.AreEqual(8, _game.Squad.Ninjas.Count(n => n.IsAlive));
            Assert.AreEqual(60f, _health.Health, 0.5f);
            Assert.AreEqual(22, _weapon.Weapon.Balls);
            string[] shown = Object.FindAnyObjectByType<ArenaHud>().GetComponentsInChildren<UnityEngine.UI.Text>().Select(t => t.text).ToArray();
            CollectionAssert.Contains(shown, "22", "the screen must show the saved balls");
            CollectionAssert.Contains(shown, "POP PISTOL");
            Assert.AreEqual(9, _weapon.ShotsFired);
            Assert.AreEqual(cell, _game.Maze.CellAt(_player.transform.position));

            foreach (Ninja ninja in _game.Squad.Ninjas) if (ninja.IsAlive) Kill(ninja);
            Assert.IsTrue(_game.Exit.IsOpen);
            _player.Teleport(_game.Maze.Center(_game.Plan.Exit) + Vector3.up * 0.05f, 0f);
            yield return null;
            yield return null;
            Assert.AreEqual(MissionState.Victory, _game.Flow.State);
            Assert.IsTrue(_game.Progress.IsCompleted(1));
            Assert.IsFalse(_game.Progress.hasMission);
            Assert.IsTrue(Texts().Contains("HOORAY!"));
            yield return Tap(MenuAction.SaveAndQuit);
            yield return null;
            Assert.AreEqual(MenuController.Screens.Main, _menus.Current, "home after a win");
            Assert.AreEqual(2, _game.Progress.currentLevel);
        }

        [UnityTest]
        public IEnumerator DamagedSave_FallsBackToTheBackup()
        {
            _game.SkipLevel();
            _game.Pause(); // A second save, so the backup holds level 2 as well.
            File.WriteAllText(Path.Combine(_folder, "progress.json"), "{ broken");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Unreadable"));
            GameProgress progress = SaveStore.Load();
            Assert.AreEqual(2, progress.currentLevel);
            Assert.AreEqual(2, progress.unlocked);
            yield break;
        }

        [UnityTest]
        public IEnumerator SneakyPop_TagsTheUnaware_WithOneBall()
        {
            var input = _player.GetComponent<PlayerInputState>();
            var touch = Object.FindAnyObjectByType<TouchControls>();
            foreach (WeaponKind kind in new[] { WeaponKind.Pistol, WeaponKind.Blaster })
            {
                _game.PlayLevel(1);
                touch.enabled = false; // The test drives the input itself. Starting a mission switches this on.
                _health.Revive(100f);
                if (kind != WeaponKind.Pistol) _weapon.Collect(kind);
                yield return new WaitForSeconds(0.6f); // Until the toy is in the hand; the ninja must not walk off after that.
                bool sneaky = false;
                void Heard() => sneaky = true;
                _weapon.SneakyPop += Heard;
                Ninja target = _game.Squad.Ninjas.First(n => n.Brain.Stats.Kind == NinjaKind.Hunter || n.Brain.Stats.Kind == NinjaKind.Scout);
                Confront(target);
                target.transform.rotation *= Quaternion.Euler(0f, 180f, 0f); // Its back is turned.
                _health.Revive(100f); // Protected: nobody can notice the player.
                target.GetComponent<Damageable>().Restore(500f); // Far more than a normal ball does.
                Color ball = _weapon.NextColor;
                yield return AimAndPop(input, target);
                Assert.AreEqual(1, _weapon.ShotsHit, "the ball must land");
                bool expected = kind == WeaponKind.Pistol;
                Assert.AreEqual(expected, sneaky);
                Assert.AreEqual(ball, target.GetComponentInChildren<NinjaRig>().PaintOn, "painted in the colour of the ball");
                Assert.AreEqual(!expected, target.IsAlive, expected ? "one sneaky ball is enough" : "this toy is too loud for that");
                if (!expected) Assert.Less(target.GetComponent<Damageable>().Health, 500f);
                _weapon.SneakyPop -= Heard;
            }
            Assert.Greater(_weapon.ShotNoise, 3f * BuiltMaze.CellSize);
        }

        /// <summary>Turns to a ninja, pops once and waits until the ball has landed.</summary>
        private IEnumerator AimAndPop(PlayerInputState input, Ninja target)
        {
            yield return new WaitForSeconds(0.3f);
            target.enabled = false; // It stands still, or it could walk out of the way of the ball.
            Vector3 to = target.transform.position - _player.transform.position; // It may have walked on meanwhile.
            _player.Teleport(_player.transform.position, Quaternion.LookRotation(to).eulerAngles.y);
            // Down to its body: ninjas are smaller than the player, so a level ball may fly over the cap.
            Transform eye = Camera.main.transform;
            for (int i = 0; i < 30; i++)
            {
                Vector3 body = eye.InverseTransformPoint(target.GetComponent<AimTarget>().Point);
                float up = Mathf.Atan2(body.y, body.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(up) < 0.3f) break;
                input.Look = new Vector2(0f, up);
                yield return null;
            }
            input.Look = Vector2.zero;
            input.FirePressed = true;
            yield return null;
            input.FirePressed = false;
            Assert.AreEqual(0, _weapon.ShotsHit, "the ball is still in the air");
            yield return new WaitForSeconds(0.35f);
            target.enabled = true;
        }

        [UnityTest]
        public IEnumerator EveryPlace_IsComplete_AndSunny()
        {
            var titles = new HashSet<string>();
            foreach (int level in new[] { 1, 2, 3, 4, 5, 6, 31, 32, 33, 34, 35, 36 })
            {
                _game.Load(Campaign.Create(level, _game.Library));
                yield return null;
                Assert.AreEqual(Campaign.ThemeOf(level), _game.Scenery.Theme);
                titles.Add(_game.Scenery.Title);
                Assert.IsNotNull(RenderSettings.skybox);
                Assert.AreEqual(0f, RenderSettings.fogDensity);
                foreach (MeshRenderer part in _game.Maze.GetComponentsInChildren<MeshRenderer>())
                {
                    Assert.IsNotNull(part.sharedMaterial);
                    // What is painted needs a colour in every corner.
                    if (part.sharedMaterial == _game.Scenery.Trim) Assert.IsTrue(part.GetComponent<MeshFilter>().sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), _game.Scenery.Title);
                }
                foreach (Collider wall in _game.Maze.GetComponentsInChildren<Collider>()) Assert.IsTrue(wall is BoxCollider box && box.size.x > 0f && box.size.y > 0f && box.size.z > 0f);
            }
            Assert.AreEqual(6, titles.Count);
        }

        [UnityTest]
        public IEnumerator GardenLandmarks_NeverStandOnAPath()
        {
            foreach (int level in new[] { 1, 7, 13, 19, 25, 31, 61, 91 })
            {
                _game.Load(Campaign.Create(level, _game.Library));
                yield return null;
                Assert.AreEqual(Theme.Garden, _game.Scenery.Theme);
                BuiltMaze built = _game.Maze;
                Assert.AreEqual(3, built.Landmarks.Count);
                foreach (Vector3 at in built.Landmarks)
                {
                    bool outside = at.x < 0f || at.z < 0f || at.x > built.Maze.Width * BuiltMaze.CellSize || at.z > built.Maze.Height * BuiltMaze.CellSize;
                    Assert.IsTrue(outside || built.Maze.IsSolid(built.CellAt(at)), _game.Plan.Id);
                }
                int triangles = built.GetComponentsInChildren<MeshFilter>().Sum(m => (int)m.sharedMesh.GetIndexCount(0) / 3);
                Debug.Log($"[Garden] mission {level}: {built.Maze.Width}x{built.Maze.Height}, {triangles} triangles");
            }
        }

        [UnityTest]
        public IEnumerator AimHelp_StopsAfterMissionTwenty_AndComesBackBefore()
        {
            var assist = Object.FindAnyObjectByType<AimAssist>();
            _game.Progress.unlocked = 21;
            _game.SetControls(5, true);
            Assert.IsTrue(assist.enabled);
            _game.PlayLevel(20);
            yield return null;
            Assert.IsTrue(assist.enabled);
            _game.PlayLevel(21);
            yield return null;
            Assert.IsFalse(assist.enabled);
            _game.SetControls(6, true);
            Assert.IsFalse(assist.enabled, "changing a setting does not bring it back");
            _game.PlayLevel(1);
            yield return null;
            Assert.IsTrue(assist.enabled);
        }

        [UnityTest]
        public IEnumerator SecondSkip_IsRefused_UntilTheFirstMissionIsFinished()
        {
            _game.SkipLevel();
            yield return null;
            Assert.AreEqual(2, _game.Level);
            _game.Pause();
            yield return null;
            CollectionAssert.Contains(Texts(), "FINISH MISSION 1 FIRST");
            MenuButton skip = Object.FindObjectsByType<MenuButton>(FindObjectsSortMode.None).Single(b => b.Action == MenuAction.Skip);
            Assert.IsFalse(skip.Button.interactable);
            _game.SkipLevel();
            Assert.AreEqual((2, 2), (_game.Level, _game.Progress.unlocked));
            _game.PlayLevel(1);
            _game.Pause();
            yield return null;
            Assert.IsTrue(skip.Button.interactable, "the mission that was skipped can be left again");
        }

        [UnityTest]
        public IEnumerator Balls_LeavePaintOnTheHedge_InTheirOwnColour_AndANewMazeIsClean()
        {
            foreach (Ninja ninja in _game.Squad.Ninjas) ninja.Disappear();
            var splats = Object.FindAnyObjectByType<PaintSplats>();
            var input = _player.GetComponent<PlayerInputState>();
            Object.FindAnyObjectByType<TouchControls>().enabled = false;
            var used = new HashSet<Color>();
            for (int i = 1; i <= 4; i++)
            {
                used.Add(_weapon.NextColor);
                input.FirePressed = true;
                yield return null;
                input.FirePressed = false;
                yield return new WaitForSeconds(1.2f); // Down the longest corridor.
                Assert.AreEqual(i, splats.Count);
            }
            Assert.AreEqual(4, used.Count, "every ball has the next colour of the rainbow");
            NextMaze();
            Assert.AreEqual(0, splats.Count);
        }

        [UnityTest]
        public IEnumerator Pickups_GiveWeaponsAndMedkits_AndSurviveARestart()
        {
            foreach (Ninja ninja in _game.Squad.Ninjas) ninja.Disappear();
            const WeaponKind found = WeaponKind.Blaster;
            yield return StandOn(_game.Plan.Blaster);
            Assert.AreEqual(found, _weapon.Kind, "a new weapon goes straight into the hands");
            Assert.AreEqual(2, _weapon.CarriedCount);
            int balls = _weapon.Weapon.Balls;
            Assert.AreEqual(_weapon.Definition.Balls, balls);
            yield return StandOn(_game.Plan.AmmoPickups[0]);
            Assert.AreEqual(balls + _weapon.Definition.Bucket, _weapon.Weapon.Balls);

            yield return new WaitForSeconds(0.6f);
            yield return Press(TouchControl.Switch);
            Assert.AreEqual(WeaponKind.Pistol, _weapon.Kind);
            yield return new WaitForSeconds(0.6f);
            yield return Press(TouchControl.Switch);
            Assert.AreEqual(found, _weapon.Kind);

            foreach (int cell in _game.Plan.Medkits) yield return StandOn(cell);
            Assert.AreEqual(2, _game.Medkits);
            yield return Press(TouchControl.Heal);
            Assert.AreEqual(2, _game.Medkits, "nothing to heal, so nothing is used");
            _health.Revive(0f);
            _health.Damage(70f, Vector3.zero);
            yield return Press(TouchControl.Heal);
            Assert.AreEqual(PlayerHealth.Max, _health.Health);
            Assert.AreEqual(1, _game.Medkits);

            int left = _game.Pickups.Items.Count;
            _game.Pause();
            _game.ShowMenu();
            yield return Open();
            yield return Tap(MenuAction.Play);
            yield return null;
            Assert.AreEqual(1, _game.Medkits);
            Assert.AreEqual(found, _weapon.Kind);
            Assert.AreEqual(2, _weapon.CarriedCount);
            Assert.AreEqual(left, _game.Pickups.Items.Count, "what was taken stays taken");
        }

        [UnityTest]
        public IEnumerator HardestMission_HasTwentyNinjas_FewHelps_AndIsFollowedByAnother()
        {
            _game.Progress.unlocked = 41;
            _game.PlayLevel(41); // Beyond the forty there used to be.
            yield return null;
            yield return null;
            Assert.AreEqual((20, 20), (_game.Squad.Ninjas.Count(n => n.IsAlive), Object.FindAnyObjectByType<MiniMap>().GetComponentsInChildren<RectTransform>().Count(m => m.name == "Ninja")));
            string[] hud = Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None).Select(t => t.text).ToArray();
            CollectionAssert.Contains(hud, "NINJAS TAGGED 0/20");
            Assert.IsTrue(hud.Any(t => t.StartsWith("MISSION 41\n")));
            Assert.AreEqual((1, 2, 0), (_game.Pickups.Items.Count(i => i.Kind == PickupKind.Weapon), _game.Pickups.Items.Count(i => i.Kind == PickupKind.Ammo), _game.Pickups.Items.Count(i => i.Kind == PickupKind.Medkit)));
            for (int i = 0; i < 19; i++) Kill(_game.Squad.Ninjas[i]);
            yield return StandOn(_game.Plan.Exit);
            Assert.AreEqual(MissionState.Hunting, _game.Flow.State, "nineteen are not enough");
            Kill(_game.Squad.Ninjas[19]);
            yield return StandOn(_game.Plan.Exit);
            Assert.AreEqual(MissionState.Victory, _game.Flow.State);
            yield return new WaitForSecondsRealtime(0.4f);
            CollectionAssert.Contains(Texts(), "NEXT MISSION");
            yield return Tap(MenuAction.Skip);
            yield return null;
            Assert.AreEqual((GameMode.Playing, 42, true), (_game.Mode, _game.Level, _game.Progress.IsCompleted(41)));
            Assert.IsEmpty(_game.Progress.skipped);

            _game.PlayLevel(1); // Back to fewer: nothing of the other ten may stay behind.
            yield return null;
            yield return null;
            Assert.AreEqual((10, 10), (_game.Squad.Ninjas.Count, Object.FindObjectsByType<Ninja>(FindObjectsSortMode.None).Length));
        }

        [UnityTest]
        public IEnumerator MissionsPage_ShowsOnlyTheNewest_AndOneThatIsStillLocked()
        {
            _game.ShowMenu();
            foreach ((int unlocked, int first, int last) in new[] { (1, 1, 2), (6, 1, 7), (57, 49, 58) })
            {
                _game.Progress.unlocked = unlocked;
                yield return Tap(MenuAction.Levels);
                MenuButton[] cards = _menus.GetComponentsInChildren<MenuButton>().Where(b => b.Action == MenuAction.Level).OrderBy(b => b.Level).ToArray();
                CollectionAssert.AreEqual(Enumerable.Range(first, last - first + 1), cards.Select(b => b.Level));
                CollectionAssert.AreEqual(cards.Select(b => b.Level.ToString()), cards.Select(b => b.Label.text));
                Assert.IsTrue(cards.All(b => b.Button.interactable == b.Level <= unlocked), "only the last one is locked");
                Assert.AreEqual(LevelRules.For(last).Ninjas + " NINJAS", cards[cards.Length - 1].Note.text);
                yield return Tap(MenuAction.Back);
            }
            yield return Tap(MenuAction.Levels);
            yield return Tap(MenuAction.Level, 50);
            yield return Tap(MenuAction.Confirm); // Mission 1 is still in progress.
            yield return null;
            Assert.AreEqual((GameMode.Playing, 50), (_game.Mode, _game.Level));
        }

        [UnityTest]
        public IEnumerator EveryWeapon_FiresAndHurts()
        {
            var input = _player.GetComponent<PlayerInputState>();
            var touch = Object.FindAnyObjectByType<TouchControls>();
            foreach (WeaponKind kind in new[] { WeaponKind.Pistol, WeaponKind.Blaster })
            {
                _game.PlayLevel(1);
                touch.enabled = false;
                if (kind != WeaponKind.Pistol) _weapon.Collect(kind);
                Ninja target = _game.Squad.Ninjas[0];
                Confront(target);
                _health.Revive(100f);
                target.GetComponent<Damageable>().Restore(5000f);
                yield return new WaitForSeconds(0.6f);
                yield return AimAndPop(input, target);
                Assert.AreEqual(1, _weapon.ShotsHit, kind + " must land one hit");
                Assert.Less(target.GetComponent<Damageable>().Health, 5000f);
            }
        }

        [UnityTest]
        public IEnumerator Map_TurnsWithThePlayer_AndShowsNinjasAndExitWhereTheyAre()
        {
            yield return null;
            var map = Object.FindAnyObjectByType<MiniMap>();
            RectTransform[] marks = map.GetComponentsInChildren<RectTransform>();
            Assert.AreEqual(10, marks.Count(m => m.name == "Ninja"));
            RectTransform player = marks.Single(m => m.name == "Player"), exit = marks.Single(m => m.name == "Exit");
            float half = ((RectTransform)map.transform).rect.width * 0.5f;
            RectTransform maze = marks.Single(m => m.name == "Maze");
            foreach (float yaw in new[] { 0f, 90f, 200f, 315f })
            {
                _player.Teleport(_player.transform.position, yaw);
                yield return null;
                yield return null;
                // Up on the map is straight ahead, and right is right.
                Vector3 ahead = Quaternion.Euler(0f, -yaw, 0f) * (_game.Exit.transform.position - _player.transform.position);
                Assert.AreEqual(Vector2.zero, player.anchoredPosition);
                Assert.Less(Quaternion.Angle(Quaternion.identity, player.localRotation), 0.1f);
                Assert.Less(Vector2.Angle(new Vector2(ahead.x, ahead.z), exit.anchoredPosition), 1f, "looking " + yaw);
                Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 0f, yaw), maze.localRotation), 0.5f);
                foreach (RectTransform mark in marks.Where(m => m.name == "Ninja"))
                    Assert.IsTrue(Mathf.Abs(mark.anchoredPosition.x) < half && Mathf.Abs(mark.anchoredPosition.y) < half);
            }
            Kill(_game.Squad.Ninjas[0]);
            yield return null;
            Assert.AreEqual(9, map.GetComponentsInChildren<RectTransform>().Count(m => m.name == "Ninja"));
        }

        [UnityTest]
        public IEnumerator RestartAndExitButtons_AskFirst()
        {
            Kill(_game.Squad.Ninjas[0]);
            yield return Press(TouchControl.Restart);
            Assert.AreEqual(MenuController.Screens.Confirm, _menus.Current);
            CollectionAssert.Contains(Texts(), "KEEP PLAYING");
            yield return Tap(MenuAction.Continue);
            Assert.AreEqual(1, _game.Flow.Defeated, "nothing lost by saying no");
            _game.Pause();
            yield return null;
            CollectionAssert.Contains(Texts(), "CONTINUE", "the question must not change the words on the pause screen");
            yield return Tap(MenuAction.Continue);
            yield return null;
            yield return Press(TouchControl.Restart);
            yield return Tap(MenuAction.Confirm);
            yield return null;
            Assert.AreEqual(0, _game.Flow.Defeated);
            Assert.AreEqual(GameMode.Playing, _game.Mode);
            yield return Press(TouchControl.Exit);
            yield return Tap(MenuAction.Confirm);
            yield return null;
            Assert.AreEqual(MenuController.Screens.Main, _menus.Current);
        }

        [UnityTest]
        public IEnumerator AfterAWin_TheHomePageOpensByItself()
        {
            foreach (Ninja ninja in _game.Squad.Ninjas) Kill(ninja);
            yield return StandOn(_game.Plan.Exit);
            Assert.AreEqual(MenuController.Screens.Result, _menus.Current);
            Assert.IsTrue(Texts().Contains("HOORAY!"));
            float until = Time.realtimeSinceStartup + 15f;
            while (_menus.Current == MenuController.Screens.Result && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(MenuController.Screens.Main, _menus.Current);
        }
    }
}
