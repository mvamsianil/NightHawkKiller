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
        public IEnumerator Menus()
        {
            string folder = Path.Combine(Application.temporaryCachePath, "progress-pictures");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            SaveStore.Folder = folder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Maze");
                _game = Object.FindAnyObjectByType<MazeGame>();
                _menus = Object.FindAnyObjectByType<MenuController>();
                yield return null;
                yield return Take("home-new");
                GameProgress progress = _game.Progress;
                for (int level = 1; level <= 6; level++) progress.Complete(level);
                _game.PlayLevel(7);
                yield return null;
                for (int i = 0; i < 4; i++) _game.Squad.Ninjas[i].GetComponent<Damageable>().ApplyDamage(1000f);
                yield return Take("hud");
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
            }
            finally
            {
                SaveStore.Folder = null;
                Time.timeScale = 1f;
            }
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
