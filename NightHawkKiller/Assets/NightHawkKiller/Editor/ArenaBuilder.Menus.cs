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
            MenuItem(MenuAction.Play, "PLAY", safe, left, new Vector2(330f, 5f), new Vector2(480f, 110f), true);
            MenuItem(MenuAction.StartOver, "START OVER", safe, left, new Vector2(760f, 5f), new Vector2(340f, 110f));
            MenuItem(MenuAction.Levels, "ALL LEVELS", safe, left, new Vector2(330f, -125f), new Vector2(480f, 96f));
            MenuItem(MenuAction.Sound, "SOUND", safe, left, new Vector2(330f, -240f), new Vector2(480f, 96f));
            MenuItem(MenuAction.Exit, "EXIT GAME", safe, left, new Vector2(330f, -355f), new Vector2(480f, 96f));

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

            RectTransform sound = Panel("Sound", canvas.transform, 0.96f);
            safe = SafeArea(sound);
            Label("Title", safe, "SOUND", 64, TextAnchor.MiddleCenter, Half, new Vector2(0f, 320f), new Vector2(900f, 80f));
            MenuItem(MenuAction.VolumeDown, "–", safe, Half, new Vector2(-260f, 130f), new Vector2(150f, 130f));
            Text soundLevel = Label("Volume", safe, "", 72, TextAnchor.MiddleCenter, Half, new Vector2(0f, 130f), new Vector2(340f, 100f));
            MenuItem(MenuAction.VolumeUp, "+", safe, Half, new Vector2(260f, 130f), new Vector2(150f, 130f));
            MenuItem(MenuAction.Mute, "", safe, Half, new Vector2(0f, -40f), new Vector2(480f, 100f));
            Label("Hint", safe, "TIP: THE SILENCER BUTTON KEEPS SHOTS QUIET.\nONE SILENCED HIT KILLS A NINJA THAT HAS NOT NOTICED YOU, EXCEPT ELITES.",
                28, TextAnchor.MiddleCenter, Half, new Vector2(0f, -170f), new Vector2(1300f, 90f));
            MenuItem(MenuAction.Back, "BACK", safe, Half, new Vector2(0f, -330f), new Vector2(380f, 96f));

            RectTransform pause = Panel("Pause", canvas.transform, 0.78f);
            safe = SafeArea(pause);
            Text pauseTitle = Label("Title", safe, "", 84, TextAnchor.MiddleCenter, Half, new Vector2(0f, 400f), new Vector2(900f, 100f));
            Text pauseInfo = Label("Info", safe, "", 34, TextAnchor.MiddleCenter, Half, new Vector2(0f, 315f), new Vector2(1200f, 50f));
            MenuItem(MenuAction.Continue, "CONTINUE", safe, Half, new Vector2(0f, 200f), new Vector2(560f, 104f), true);
            MenuItem(MenuAction.Retry, "RETRY LEVEL", safe, Half, new Vector2(0f, 80f), new Vector2(560f, 96f));
            MenuItem(MenuAction.Skip, "SKIP LEVEL", safe, Half, new Vector2(0f, -32f), new Vector2(560f, 96f));
            MenuItem(MenuAction.Sound, "SOUND", safe, Half, new Vector2(0f, -144f), new Vector2(560f, 96f));
            MenuItem(MenuAction.SaveAndQuit, "STOP AND PLAY LATER", safe, Half, new Vector2(0f, -256f), new Vector2(560f, 96f));
            Label("Hint", safe, "YOUR PROGRESS IN THIS LEVEL IS SAVED", 26, TextAnchor.MiddleCenter, Half, new Vector2(0f, -330f), new Vector2(900f, 40f));

            RectTransform result = Panel("Result", canvas.transform, 0.82f);
            safe = SafeArea(result);
            Text resultTitle = Label("Title", safe, "", 88, TextAnchor.MiddleCenter, Half, new Vector2(0f, 370f), new Vector2(1400f, 110f));
            Text resultInfo = Label("Info", safe, "", 38, TextAnchor.MiddleCenter, Half, new Vector2(0f, 120f), new Vector2(1300f, 340f));
            MenuItem(MenuAction.Next, "NEXT LEVEL", safe, Half, new Vector2(0f, -160f), new Vector2(560f, 110f), true);
            MenuItem(MenuAction.Skip, "SKIP LEVEL", safe, Half, new Vector2(0f, -160f), new Vector2(560f, 110f));
            MenuItem(MenuAction.Retry, "RETRY", safe, Half, new Vector2(-250f, -300f), new Vector2(440f, 104f), true);
            MenuItem(MenuAction.SaveAndQuit, "MAIN MENU", safe, Half, new Vector2(250f, -300f), new Vector2(440f, 104f));

            RectTransform exit = Panel("Exit", canvas.transform, 0.96f);
            safe = SafeArea(exit);
            Label("Title", safe, "LEAVE THE GAME?", 72, TextAnchor.MiddleCenter, Half, new Vector2(0f, 150f), new Vector2(1200f, 100f));
            Label("Info", safe, "YOUR PROGRESS IS SAVED", 34, TextAnchor.MiddleCenter, Half, new Vector2(0f, 60f), new Vector2(1200f, 50f));
            MenuItem(MenuAction.ExitConfirmed, "EXIT", safe, Half, new Vector2(-230f, -90f), new Vector2(400f, 110f));
            MenuItem(MenuAction.Back, "STAY", safe, Half, new Vector2(230f, -90f), new Vector2(400f, 110f), true);

            var menus = canvasObject.AddComponent<MenuController>();
            Set(menus, "game", game);
            Set(menus, "weapon", weapon);
            Set(menus, "health", health);
            Set(menus, "hud", hud);
            Set(menus, "controls", controls);
            SetArray(menus, "panels", new Object[]
            {
                main.gameObject, levels.gameObject, sound.gameObject, pause.gameObject, result.gameObject, exit.gameObject
            });
            Set(menus, "mainLevel", mainLevel);
            Set(menus, "mainProgress", mainProgress);
            Set(menus, "levelsHint", levelsHint);
            Set(menus, "soundLevel", soundLevel);
            Set(menus, "pauseTitle", pauseTitle);
            Set(menus, "pauseInfo", pauseInfo);
            Set(menus, "resultTitle", resultTitle);
            Set(menus, "resultInfo", resultInfo);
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

            Object[] outfits = Outfits();
            var figures = new Object[outfits.Length];
            // The Elite stands in front; the others flank it.
            Vector3[] places = { new Vector3(2.4f, 0f, 2.4f), new Vector3(0.45f, 0f, 1.6f), new Vector3(2.65f, 0f, 1.4f), new Vector3(1.3f, 0f, 0.8f) };
            float[] turns = { 205f, 183f, 210f, 197f };
            for (int i = 0; i < figures.Length; i++)
            {
                var figure = new GameObject("Figure") { layer = Ninja.Layer };
                figure.transform.SetParent(root.transform, false);
                figure.transform.localPosition = places[i];
                figure.transform.localRotation = Quaternion.Euler(0f, turns[i], 0f);
                figures[i] = BuildFigure(figure, (Material)outfits[i]).rig;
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
            SetArray(stage, "outfits", outfits);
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
