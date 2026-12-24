using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.UI;
using NightHawkKiller.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace NightHawkKiller.Editor
{
    /// <summary>Generates the menu screens and the ninja line-up behind them.</summary>
    public static partial class ArenaBuilder
    {
        private static readonly Color Ink = new Color(0.09f, 0.1f, 0.14f, 0.92f);
        private static readonly Color Vermilion = new Color(0.78f, 0.2f, 0.13f, 0.96f);

        private static void BuildMenus(MazeGame game, WeaponController weapon, PlayerHealth health, GameObject hud, TouchControls controls)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvasObject = new GameObject("Menus", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            // Main: everything on the left, the ninjas stay visible on the right.
            var left = new Vector2(0f, 0.5f);
            RectTransform main = Panel("Main", canvas.transform, 0f);
            Transform safe = SafeArea(main);
            Label("Title", safe, "NIGHTHAWK", 104, TextAnchor.MiddleLeft, left, new Vector2(90f, 400f), new Vector2(800f, 120f));
            Label("Title2", safe, "KILLER", 104, TextAnchor.MiddleLeft, left, new Vector2(90f, 295f), new Vector2(800f, 120f)).color = new Color(0.92f, 0.27f, 0.17f);
            Text mainLevel = Label("Level", safe, "", 50, TextAnchor.MiddleLeft, left, new Vector2(94f, 195f), new Vector2(800f, 60f));
            Text mainProgress = Label("Progress", safe, "", 28, TextAnchor.UpperLeft, left, new Vector2(96f, 125f), new Vector2(800f, 74f));
            MenuItem(MenuAction.Play, "PLAY", safe, left, new Vector2(350f, 5f), new Vector2(520f, 110f), true);
            MenuItem(MenuAction.StartOver, "START OVER", safe, left, new Vector2(790f, 5f), new Vector2(320f, 110f));
            MenuItem(MenuAction.Levels, "ALL MISSIONS", safe, left, new Vector2(350f, -120f), new Vector2(520f, 96f));
            MenuItem(MenuAction.Settings, "SETTINGS", safe, left, new Vector2(790f, -120f), new Vector2(320f, 96f));
            MenuItem(MenuAction.Developer, "DEVELOPER INFO", safe, left, new Vector2(350f, -232f), new Vector2(520f, 96f));
            MenuItem(MenuAction.Privacy, "PRIVACY", safe, left, new Vector2(790f, -232f), new Vector2(320f, 96f));
            MenuItem(MenuAction.Exit, "EXIT GAME", safe, left, new Vector2(350f, -344f), new Vector2(520f, 96f));
            Label("Version", safe, "VERSION " + AndroidBuild.Version + "   ·   DEVELOPER: " + AndroidBuild.Developer.ToUpperInvariant(), 26, TextAnchor.MiddleLeft,
                left, new Vector2(94f, -440f), new Vector2(1000f, 40f));

            RectTransform levels = Panel("Levels", canvas.transform, 0.96f);
            safe = SafeArea(levels);
            Label("Title", safe, "ALL LEVELS", 64, TextAnchor.MiddleCenter, Half, new Vector2(0f, 445f), new Vector2(900f, 80f));
            for (int i = 0; i < Campaign.Levels; i++)
            {
                MenuButton item = MenuItem(MenuAction.Level, (i + 1).ToString(), safe, Half,
                    new Vector2((i % 8 - 3.5f) * 172f, 325f - i / 8 * 138f), new Vector2(152f, 118f));
                Set(item, "level", i + 1);
            }
            Text levelsHint = Label("Hint", safe, "", 26, TextAnchor.MiddleCenter, Half, new Vector2(0f, -338f), new Vector2(1300f, 40f));
            MenuItem(MenuAction.Back, "BACK", safe, Half, new Vector2(0f, -430f), new Vector2(380f, 96f));

            RectTransform settings = Panel("Settings", canvas.transform, 0.96f);
            safe = SafeArea(settings);
            Label("Title", safe, "SETTINGS", 64, TextAnchor.MiddleCenter, Half, new Vector2(0f, 420f), new Vector2(900f, 80f));
            Text soundLevel = Stepper("SOUND", safe, 265f, MenuAction.VolumeDown, MenuAction.VolumeUp);
            Text lookLevel = Stepper("CAMERA SPEED", safe, 115f, MenuAction.SlowerLook, MenuAction.FasterLook);
            MenuItem(MenuAction.Mute, "", safe, Half, new Vector2(-260f, -35f), new Vector2(480f, 100f));
            MenuItem(MenuAction.AimAssist, "", safe, Half, new Vector2(260f, -35f), new Vector2(480f, 100f));
            Label("Hint", safe, "TAP CROUCH ONCE TO CROUCH OR STAND, AND TWICE QUICKLY TO JUMP.\n"
                + "AIM ALSO ZOOMS IN. THE SNIPER RIFLE HAS A SCOPE.\n"
                + "ONE SILENCED HIT KILLS A NINJA THAT HAS NOT NOTICED YOU, EXCEPT ELITES.",
                28, TextAnchor.MiddleCenter, Half, new Vector2(0f, -185f), new Vector2(1400f, 120f));
            MenuItem(MenuAction.Back, "BACK", safe, Half, new Vector2(0f, -340f), new Vector2(380f, 96f));

            RectTransform developer = TextPage("Developer", canvas.transform, "DEVELOPER INFO", 34, TextAnchor.MiddleCenter,
                "NIGHTHAWK KILLER\nVERSION " + AndroidBuild.Version + "\n\nDESIGNED AND DEVELOPED BY\n" + AndroidBuild.Developer.ToUpperInvariant()
                + "\n\nHUMAN MODELS, SURFACES, FOOTSTEPS AND GUNSHOTS ARE BUILT FROM\nPUBLIC-DOMAIN (CC0) WORK BY MAKEHUMAN, POLY HAVEN,\n"
                + "THE FREE FIREARM SOUND LIBRARY AND CONTRIBUTORS TO OPENGAMEART.");
            RectTransform privacy = TextPage("Privacy", canvas.transform, "PRIVACY POLICY", 30, TextAnchor.MiddleLeft,
                "<b>What the game collects.</b>  Nothing. It has no accounts, no advertising and no tracking, and it never asks for your name, "
                + "location, contacts, photos, camera or microphone.\n\n"
                + "<b>What stays on your device.</b>  Your progress, the mission you left in the middle, and your settings are kept in the game's own "
                + "storage on this device. They are not sent to the developer or to anyone else.\n\n"
                + "<b>How to delete it.</b>  Uninstall the game, or clear its storage in Android settings. If you have turned on Android's own backup, "
                + "Google may keep a copy in your account, under your control.\n\n"
                + "<b>Changes.</b>  If a later version adds advertising or purchases, this page will say what changes before you use them.\n\n"
                + "Developer: " + AndroidBuild.Developer + ".  Effective 25 December 2026.");

            RectTransform pause = Panel("Pause", canvas.transform, 0.78f);
            safe = SafeArea(pause);
            Text pauseTitle = Label("Title", safe, "", 84, TextAnchor.MiddleCenter, Half, new Vector2(0f, 400f), new Vector2(900f, 100f));
            Text pauseInfo = Label("Info", safe, "", 34, TextAnchor.MiddleCenter, Half, new Vector2(0f, 315f), new Vector2(1200f, 50f));
            MenuItem(MenuAction.Continue, "CONTINUE", safe, Half, new Vector2(0f, 200f), new Vector2(560f, 104f), true);
            MenuItem(MenuAction.Retry, "RETRY LEVEL", safe, Half, new Vector2(0f, 80f), new Vector2(560f, 96f));
            MenuItem(MenuAction.Skip, "SKIP LEVEL", safe, Half, new Vector2(0f, -32f), new Vector2(560f, 96f));
            MenuItem(MenuAction.Settings, "SETTINGS", safe, Half, new Vector2(0f, -144f), new Vector2(560f, 96f));
            MenuItem(MenuAction.SaveAndQuit, "STOP AND PLAY LATER", safe, Half, new Vector2(0f, -256f), new Vector2(560f, 96f));
            Label("Hint", safe, "YOUR PROGRESS IN THIS LEVEL IS SAVED", 26, TextAnchor.MiddleCenter, Half, new Vector2(0f, -330f), new Vector2(900f, 40f));

            RectTransform result = Panel("Result", canvas.transform, 0.82f);
            safe = SafeArea(result);
            Text resultTitle = Label("Title", safe, "", 88, TextAnchor.MiddleCenter, Half, new Vector2(0f, 370f), new Vector2(1400f, 110f));
            Text resultInfo = Label("Info", safe, "", 38, TextAnchor.MiddleCenter, Half, new Vector2(0f, 120f), new Vector2(1300f, 340f));
            MenuItem(MenuAction.Skip, "SKIP LEVEL", safe, Half, new Vector2(0f, -160f), new Vector2(560f, 110f));
            MenuItem(MenuAction.Retry, "PLAY AGAIN", safe, Half, new Vector2(-250f, -300f), new Vector2(440f, 104f));
            MenuItem(MenuAction.SaveAndQuit, "HOME", safe, Half, new Vector2(250f, -300f), new Vector2(440f, 104f), true);

            RectTransform exit = Panel("Exit", canvas.transform, 0.96f);
            safe = SafeArea(exit);
            Label("Title", safe, "LEAVE THE GAME?", 72, TextAnchor.MiddleCenter, Half, new Vector2(0f, 150f), new Vector2(1200f, 100f));
            Label("Info", safe, "YOUR PROGRESS IS SAVED", 34, TextAnchor.MiddleCenter, Half, new Vector2(0f, 60f), new Vector2(1200f, 50f));
            MenuItem(MenuAction.ExitConfirmed, "EXIT", safe, Half, new Vector2(-230f, -90f), new Vector2(400f, 110f));
            MenuItem(MenuAction.Back, "STAY", safe, Half, new Vector2(230f, -90f), new Vector2(400f, 110f), true);

            RectTransform confirm = Panel("Confirm", canvas.transform, 0.82f);
            safe = SafeArea(confirm);
            Text confirmTitle = Label("Title", safe, "", 72, TextAnchor.MiddleCenter, Half, new Vector2(0f, 150f), new Vector2(1300f, 100f));
            Text confirmInfo = Label("Info", safe, "", 32, TextAnchor.MiddleCenter, Half, new Vector2(0f, 60f), new Vector2(1500f, 50f));
            MenuItem(MenuAction.Confirm, "YES", safe, Half, new Vector2(-230f, -90f), new Vector2(400f, 110f));
            MenuItem(MenuAction.Continue, "KEEP PLAYING", safe, Half, new Vector2(230f, -90f), new Vector2(400f, 110f), true);

            var menus = canvasObject.AddComponent<MenuController>();
            Set(menus, "game", game);
            Set(menus, "weapon", weapon);
            Set(menus, "health", health);
            Set(menus, "hud", hud);
            Set(menus, "controls", controls);
            SetArray(menus, "panels", new Object[]
            {
                main.gameObject, levels.gameObject, settings.gameObject, pause.gameObject, result.gameObject, exit.gameObject,
                developer.gameObject, privacy.gameObject, confirm.gameObject
            });
            Set(menus, "mainLevel", mainLevel);
            Set(menus, "mainProgress", mainProgress);
            Set(menus, "levelsHint", levelsHint);
            Set(menus, "soundLevel", soundLevel);
            Set(menus, "lookLevel", lookLevel);
            Set(menus, "confirmTitle", confirmTitle);
            Set(menus, "confirmInfo", confirmInfo);
            Set(menus, "pauseTitle", pauseTitle);
            Set(menus, "pauseInfo", pauseInfo);
            Set(menus, "resultTitle", resultTitle);
            Set(menus, "resultInfo", resultInfo);
        }

        /// <summary>A name, a minus button, the value and a plus button. Returns the value.</summary>
        private static Text Stepper(string name, Transform safe, float y, MenuAction down, MenuAction up)
        {
            Label("Name", safe, name, 34, TextAnchor.MiddleRight, Half, new Vector2(-460f, y), new Vector2(420f, 60f));
            MenuItem(down, "–", safe, Half, new Vector2(-140f, y), new Vector2(130f, 120f));
            Text value = Label("Value", safe, "", 60, TextAnchor.MiddleCenter, Half, new Vector2(70f, y), new Vector2(260f, 90f));
            MenuItem(up, "+", safe, Half, new Vector2(280f, y), new Vector2(130f, 120f));
            return value;
        }

        private static RectTransform TextPage(string name, Transform parent, string title, int size, TextAnchor align, string content)
        {
            RectTransform page = Panel(name, parent, 0.96f);
            Transform safe = SafeArea(page);
            Label("Title", safe, title, 64, TextAnchor.MiddleCenter, Half, new Vector2(0f, 435f), new Vector2(1200f, 80f));
            Text text = Label("Content", safe, content, size, align, Half, new Vector2(0f, 30f), new Vector2(1560f, 700f));
            text.fontStyle = FontStyle.Normal;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.lineSpacing = 1.12f;
            MenuItem(MenuAction.Back, "BACK", safe, Half, new Vector2(0f, -425f), new Vector2(380f, 96f), true);
            return page;
        }

        private static RectTransform Panel(string name, Transform parent, float shade)
        {
            RectTransform panel = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            if (shade <= 0f) return panel;
            var image = panel.gameObject.AddComponent<Image>(); // Also stops touches reaching the game.
            image.color = new Color(0.03f, 0.04f, 0.07f, shade);
            return panel;
        }

        private static Transform SafeArea(RectTransform panel)
        {
            RectTransform safe = Rect("SafeArea", panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safe.gameObject.AddComponent<ScreenSafeArea>();
            return safe;
        }

        private static MenuButton MenuItem(MenuAction action, string text, Transform parent, Vector2 anchor, Vector2 position,
            Vector2 size, bool primary = false)
        {
            Image face = Picture(action.ToString(), parent, null, primary ? Vermilion : Ink, anchor, position, size);
            face.raycastTarget = true;
            Picture("Accent", face.transform, null, primary ? Paper : Vermilion, new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(8f, size.y));
            Text label = Label("Label", face.transform, text, size.y > 105f ? 42 : 34, TextAnchor.MiddleCenter, Half, Vector2.zero, size);
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(0.6f, 0.6f, 0.6f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            var item = face.gameObject.AddComponent<MenuButton>();
            Set(item, "action", action);
            Set(item, "label", label);
            Set(item, "face", face);
            return item;
        }

        private static MenuStage BuildStage()
        {
            var root = new GameObject("MenuStage");
            root.transform.position = new Vector3(0f, -200f, 0f);
            GameObject floor = Box("Floor", root.transform, new Vector3(0f, -0.05f, 1f), new Vector3(14f, 0.1f, 9f), _floor, false);
            Object.DestroyImmediate(floor.GetComponent<Collider>());

            var figures = new Object[_bodies.Length];
            // The Elite stands in front; the others flank it.
            Vector3[] places = { new Vector3(2.4f, 0f, 2.4f), new Vector3(0.45f, 0f, 1.6f), new Vector3(2.65f, 0f, 1.4f), new Vector3(1.3f, 0f, 0.8f) };
            float[] turns = { 205f, 183f, 210f, 197f };
            for (int i = 0; i < figures.Length; i++)
            {
                var figure = new GameObject("Figure") { layer = Ninja.Layer };
                figure.transform.SetParent(root.transform, false);
                figure.transform.localPosition = places[i];
                figure.transform.localRotation = Quaternion.Euler(0f, turns[i], 0f);
                figures[i] = BuildFigure(figure, i).rig;
            }

            var camera = new GameObject("MenuCamera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.transform.localPosition = new Vector3(0.1f, 1.42f, -2.35f);
            camera.transform.localRotation = Quaternion.Euler(4f, 2f, 0f);
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 30f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.045f, 0.06f, 0.1f);

            StageLight(root.transform, new Vector3(-0.6f, 2.5f, -1.8f), new Color(1f, 0.8f, 0.6f), 9f);
            StageLight(root.transform, new Vector3(3.2f, 2.2f, -0.6f), new Color(1f, 0.45f, 0.3f), 5f);

            var stage = root.AddComponent<MenuStage>();
            Set(stage, "view", camera);
            SetArray(stage, "figures", figures);
            SetArray(stage, "outfits", _outfits);
            SetArray(stage, "bodies", _bodies);
            return stage;
        }

        private static void StageLight(Transform parent, Vector3 position, Color color, float intensity)
        {
            var light = new GameObject("StageLight").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.range = 9f;
            light.color = color;
            light.intensity = intensity;
        }
    }
}
