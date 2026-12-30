using System.Linq;
using System.Collections;
using System.IO;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.UI;
using NightHawkKiller.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NightHawkKiller.Tests
{
    /// <summary>
    /// Saves a picture of the menus to Logs/screens, for judging how they look. Not a check, so it only runs
    /// when asked for by name: unity test . --mode PlayMode --filter ScreenPictures
    /// </summary>
    [Explicit]
    public class ScreenPictures
    {
        private MenuController _menus;
        private MazeGame _game;

        [UnityTest]
        public IEnumerator Menus() => InTheScene(TakeMenus());

        [UnityTest]
        public IEnumerator Play() => InTheScene(TakePlay());

        [UnityTest]
        public IEnumerator Places() => InTheScene(TakePlaces());

        private IEnumerator InTheScene(IEnumerator pictures)
        {
            string folder = Path.Combine(Application.temporaryCachePath, "progress-pictures-" + System.Diagnostics.Process.GetCurrentProcess().Id);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            SaveStore.Folder = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Maze");
                _game = Object.FindAnyObjectByType<MazeGame>();
                _menus = Object.FindAnyObjectByType<MenuController>();
                yield return null;
                yield return pictures;
            }
            finally
            {
                SaveStore.Folder = null;
                Time.timeScale = 1f;
                Directory.Delete(folder, true);
            }
        }

        private void StartSeven()
        {
            for (int level = 1; level <= 6; level++) _game.Progress.Complete(level);
            _game.PlayLevel(7);
            for (int i = 0; i < 4; i++) _game.Squad.Ninjas[i].GetComponent<Damageable>().ApplyDamage(1000f);
        }

        private IEnumerator TakePlay()
        {
            StartSeven();
            yield return new WaitForSeconds(0.5f);
            yield return Take("hud-tagging");
            yield return new WaitForSeconds(1.4f);
            yield return Take("hud");
            yield return Portraits();
        }

        /// <summary>Every place: down a long path, at a crossing, close to a wall, and from above.</summary>
        private IEnumerator TakePlaces()
        {
            for (int level = 1; level < 12; level++) _game.Progress.Complete(level);
            string only = System.Environment.GetEnvironmentVariable("PICTURE_PLACE"); // Such as Garden, for a quick look at one.
            for (int level = 7; level <= 12; level++)
            {
                if (!string.IsNullOrEmpty(only) && Campaign.ThemeOf(level).ToString() != only) continue;
                _game.PlayLevel(level);
                yield return null;
                yield return null;
                string name = "place-" + _game.Scenery.Theme.ToString().ToLowerInvariant();
                int triangles = 0;
                foreach (MeshFilter part in _game.Maze.GetComponentsInChildren<MeshFilter>()) triangles += (int)part.sharedMesh.GetIndexCount(0) / 3;
                Debug.Log("[Pictures] " + name + " has " + triangles + " triangles in " + _game.Maze.GetComponentsInChildren<MeshFilter>().Length + " parts");
                foreach (Ninja ninja in _game.Squad.Ninjas) ninja.gameObject.SetActive(false);
                PlayerController player = _game.Player;
                MazeLayout maze = _game.Plan.Maze;
                int Reach(int c, int d)
                {
                    int steps = 0;
                    for (int at = c; maze.Linked(at, d); at = maze.Neighbor(at, d)) steps++;
                    return steps;
                }
                var views = (from c in Enumerable.Range(0, maze.Count) where !maze.IsSolid(c) from d in Enumerable.Range(0, 4) orderby Reach(c, d) descending, c select (cell: c, dir: d)).ToArray();
                var chosen = new[] { views[0], views.First(v => Mathf.Abs(maze.X(v.cell) - maze.X(views[0].cell)) + Mathf.Abs(maze.Y(v.cell) - maze.Y(views[0].cell)) > 5) };
                for (int i = 0; i < 2; i++)
                {
                    player.Teleport(_game.Maze.Center(chosen[i].cell) + Vector3.up * 0.05f - BuiltMaze.Direction(chosen[i].dir) * 0.9f, chosen[i].dir * 90f + (i == 0 ? 6f : -14f));
                    yield return new WaitForSeconds(0.2f);
                    yield return Take(name + "-" + (i + 1));
                }
                int near = views.First(v => !maze.Linked(v.cell, v.dir + 1 & 3) && Reach(v.cell, v.dir) > 0).cell;
                int facing = Enumerable.Range(0, 4).First(d => !maze.Linked(near, d));
                player.Teleport(_game.Maze.Center(near) + Vector3.up * 0.05f - BuiltMaze.Direction(facing) * 1.2f, facing * 90f + 22f);
                yield return new WaitForSeconds(0.2f);
                yield return Take(name + "-3");
                player.enabled = false;
                Camera view = Camera.main;
                Vector3 local = view.transform.localPosition;
                Quaternion turned = view.transform.localRotation;
                float width = maze.Width * BuiltMaze.CellSize;
                view.transform.SetPositionAndRotation(new Vector3(width * 0.5f, 15f, -5f), Quaternion.Euler(33f, 0f, 0f));
                yield return Take(name + "-4");
                Vector3 heart = new Vector3(width, 0f, maze.Height * BuiltMaze.CellSize) * 0.5f;
                for (int i = 0; i < _game.Maze.Landmarks.Count; i++)
                {
                    Vector3 at = _game.Maze.Landmarks[i], from = at + Vector3.up * 4.4f + (heart - at).normalized * 8f;
                    view.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at + Vector3.up * 5f - from));
                    yield return Take(name + "-landmark-" + (i + 1));
                }
                for (int i = 0; i < Mathf.Min(2, _game.Maze.Arches.Count); i++)
                {
                    (Vector3 at, Vector3 way) = _game.Maze.Arches[i];
                    if (!maze.Linked(_game.Maze.CellAt(at - way * 4f), way.x > 0.5f ? 1 : 0)) way = -way;
                    view.transform.SetPositionAndRotation(at - way * 4.2f + Vector3.up * 1.5f, Quaternion.LookRotation(way + Vector3.up * 0.06f));
                    yield return Take(name + "-arch-" + (i + 1));
                }
                Obstacle[] stands = _game.Plan.Obstacles.Where(o => o.Kind == ObstacleKind.AgainstWall).ToArray();
                for (int i = 0; _game.Maze.Arches.Count > 0 && i < Mathf.Min(6, stands.Length); i++)
                {
                    Vector3 way = BuiltMaze.Direction(stands[i].Dir), at = _game.Maze.Center(stands[i].Cell) + way * 1.2f, from = at - way * 2.6f + Vector3.Cross(Vector3.up, way) * 1f + Vector3.up * 1.5f;
                    view.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at + Vector3.up * 0.7f - from));
                    yield return Take(name + "-cover-" + (i + 1));
                }
                view.transform.localPosition = local;
                view.transform.localRotation = turned;
                player.enabled = true;
            }
        }

        private IEnumerator TakeMenus()
        {
            yield return Take("home-new");
            StartSeven();
            yield return null;
            _game.Pause();
            yield return Take("pause");
            _game.ShowMenu();
            yield return Take("home");
            yield return Take("home-tablet", 1440, 1080);
            yield return Tap(MenuAction.Levels);
            yield return Take("missions");
            yield return Take("missions-tablet", 1440, 1080);
            yield return Tap(MenuAction.StartOver);
            yield return Take("confirm");
            _menus.GoBack();
            _menus.GoBack();
            yield return Tap(MenuAction.Settings);
            for (int section = 0; section < 8; section++)
            {
                yield return Tap(MenuAction.Section, section);
                yield return Take("settings-" + section);
            }
            foreach (int section in new[] { 0, 2 })
            {
                yield return Tap(MenuAction.Section, section);
                yield return Take("settings-tablet-" + section, 1440, 1080);
            }
            _menus.GoBack();
            _menus.GoBack();
            yield return Take("exit");
            _game.PlayLevel(1);
            yield return null;
            _game.Player.GetComponent<PlayerHealth>().Damage(1f, Vector3.zero);
            foreach (Ninja ninja in _game.Squad.Ninjas) ninja.GetComponent<Damageable>().ApplyDamage(1000f);
            _game.Flow.ReachExit();
            yield return Take("result");
            _game.Progress.skipped.Add(3);
            _game.Progress.completed.Remove(3);
            _game.Progress.completed.Remove(1);
            _game.PlayLevel(1);
            yield return null;
            for (int i = 0; i < 6; i++) _game.Squad.Ninjas[i].GetComponent<Damageable>().ApplyDamage(1000f);
            _game.Flow.Cover();
            _game.Flow.Lose();
            yield return Take("result-lost");
        }

        /// <summary>The four ninjas side by side in a corridor, the toys, and some paint on a hedge.</summary>
        private IEnumerator Portraits()
        {
            PlayerController player = _game.Player;
            player.GetComponent<PlayerHealth>().Revive(1000f);
            MazeLayout maze = _game.Plan.Maze;
            int cell = 0, dir = 0;
            for (int c = 0; c < maze.Count; c++) // Somewhere with a long view.
                for (int d = 0; d < 4 && !maze.IsSolid(c) && !_game.Plan.Medkits.Contains(c); d++)
                    if (maze.Distances(_game.Plan.Exit)[c] > 5 && maze.Linked(c, d) && maze.Linked(maze.Neighbor(c, d), d) && maze.Linked(maze.Neighbor(maze.Neighbor(c, d), d), d)) (cell, dir) = (c, d);
            int corners = 0;
            foreach (MeshFilter part in _game.Maze.GetComponentsInChildren<MeshFilter>()) corners += part.sharedMesh.vertexCount;
            Debug.Log("[Pictures] The maze has " + corners + " corners, a ninja " + _game.Squad.Ninjas[5].GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh.vertexCount);
            Vector3 way = BuiltMaze.Direction(dir), side = Vector3.Cross(Vector3.up, way);
            player.Teleport(_game.Maze.Center(cell) + Vector3.up * 0.05f - way, dir * 90f);
            var shown = new System.Collections.Generic.HashSet<NinjaKind>();
            foreach (Ninja ninja in _game.Squad.Ninjas)
            {
                if (ninja.IsAlive && shown.Add(ninja.Brain.Stats.Kind))
                {
                    ninja.enabled = false;
                    ninja.transform.SetPositionAndRotation(_game.Maze.Center(cell) + way * (2.2f + 0.35f * (shown.Count % 2)) + side * (1.15f * (shown.Count - 2.5f)), Quaternion.LookRotation(-way));
                }
                else if (ninja.IsAlive) ninja.gameObject.SetActive(false);
            }
            yield return Take("ninjas");
            Ninja[] two = System.Array.FindAll(_game.Squad.Ninjas.ToArray(), n => n.IsAlive && n.gameObject.activeSelf);
            two[0].enabled = two[1].enabled = true;
            two[0].GetComponent<Damageable>().ApplyDamage(20f, PopColors.Rainbow[1]);
            two[1].GetComponent<Damageable>().ApplyDamage(1000f, PopColors.Rainbow[6]);
            yield return new WaitForSeconds(0.3f);
            yield return Take("ninja-spins");
            yield return new WaitForSeconds(0.35f);
            yield return Take("ninja-waves");
            yield return new WaitForSeconds(0.4f);
            yield return Take("ninja-gone");
            var input = player.GetComponent<PlayerInputState>();
            var touch = Object.FindAnyObjectByType<TouchControls>();
            foreach (Ninja ninja in _game.Squad.Ninjas) ninja.gameObject.SetActive(false);
            touch.enabled = false;
            var weapon = player.GetComponent<WeaponController>();
            int face = (dir + 1) % 4;
            foreach (WeaponKind kind in new[] { WeaponKind.Pistol, WeaponKind.Blaster })
            {
                if (kind != WeaponKind.Pistol) weapon.Collect(kind);
                yield return new WaitForSeconds(0.6f);
                for (int i = 0; i < 4; i++)
                {
                    player.Teleport(_game.Maze.Center(cell) + Vector3.up * 0.05f, face % 4 * 90f - 24f + 14f * i);
                    input.FirePressed = true;
                    yield return null;
                    input.FirePressed = false;
                    yield return new WaitForSeconds(0.25f);
                }
                yield return Take("toy-" + kind);
            }
            _game.Exit.SetOpen(true);
            for (int d = 0; d < 4; d++)
                if (maze.Linked(_game.Plan.Exit, d)) player.Teleport(_game.Maze.Center(_game.Plan.Exit) + BuiltMaze.Direction(d) * 4.5f + Vector3.up * 0.05f, MazeLayout.Opposite(d) * 90f);
            player.GetComponent<PlayerHealth>().Revive(0f);
            player.GetComponent<PlayerHealth>().Damage(80f, Vector3.zero, PopColors.Rainbow[4]);
            yield return Take("exit-open");
            player.GetComponent<PlayerHealth>().Revive(1000f);
            touch.enabled = true;
        }

        private IEnumerator Tap(MenuAction action, int level = 0)
        {
            foreach (MenuButton button in _menus.GetComponentsInChildren<MenuButton>())
                if (button.Action == action && button.Level == level) { button.Button.onClick.Invoke(); break; }
            yield return null;
        }

        private IEnumerator Take(string name, int width = 2340, int height = 1080)
        {
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            var picture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
            Camera camera = Camera.allCameras[0];
            foreach (Canvas canvas in canvases)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane * 1.5f;
            }
            camera.targetTexture = picture;
            yield return new WaitForSecondsRealtime(name.StartsWith("home") ? 0.9f : 0.35f); // Let anything that moves into place arrive.
            Canvas.ForceUpdateCanvases();
            camera.Render();

            RenderTexture.active = picture;
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory("Logs/screens");
            File.WriteAllBytes("Logs/screens/" + name + ".jpg", pixels.EncodeToJPG(90));

            camera.targetTexture = null;
            foreach (Canvas canvas in canvases) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Object.Destroy(pixels);
            Object.Destroy(picture);
            yield return null;
        }
    }
}
