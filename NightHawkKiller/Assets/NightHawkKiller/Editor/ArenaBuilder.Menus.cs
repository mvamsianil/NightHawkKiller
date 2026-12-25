using System;
using System.Collections.Generic;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.UI;
using NightHawkKiller.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NightHawkKiller.Editor
{
    /// <summary>Generates the menu screens. The scene behind the home page is in ArenaBuilder.Stage.cs.</summary>
    public static partial class ArenaBuilder
    {
        private static readonly Color Ink = new Color(0.07f, 0.075f, 0.11f, 0.88f);
        private static readonly Color Vermilion = new Color(0.84f, 0.23f, 0.14f, 0.97f);
        private static readonly Color Hairline = new Color(0.96f, 0.93f, 0.86f, 0.2f);
        private static readonly Color Soft = new Color(0.96f, 0.93f, 0.86f, 0.72f);
        private static readonly Vector2 TopLeft = Vector2.up, Left = new Vector2(0f, 0.5f), Right = new Vector2(1f, 0.5f);

        private const float Night = 0.95f; // How dark a full screen is. The questions and results let the maze show through.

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

            var menus = canvasObject.AddComponent<MenuController>();
            Set(menus, "game", game);
            Set(menus, "weapon", weapon);
            Set(menus, "health", health);
            Set(menus, "sounds", health.GetComponent<PlayerAudio>());
            Set(menus, "hud", hud);
            Set(menus, "controls", controls);
            Set(menus, "contact", AndroidBuild.Contact);
            SetArray(menus, "panels", new Object[]
            {
                HomePage(menus, canvas.transform), MissionsPage(menus, canvas.transform, game), SettingsPage(menus, canvas.transform),
                PausePage(menus, canvas.transform), ResultPage(menus, canvas.transform), ExitPage(canvas.transform), ConfirmPage(menus, canvas.transform)
            });
        }

        // Home

        /// <summary>Everything stands on the left, over a shade. The ninjas and the moon stay clear on the right.</summary>
        private static CanvasGroup HomePage(MenuController menus, Transform canvas)
        {
            CanvasGroup page = Panel("Main", canvas, 0f);
            Shade("ShadeLeft", page.transform, "FadeRight", Vector2.zero, new Vector2(0.62f, 1f), 0.92f);
            Shade("ShadeBottom", page.transform, "FadeUp", Vector2.zero, new Vector2(1f, 0.32f), 0.6f);
            Transform safe = SafeArea(page.transform);
            RectTransform column = Rect("Column", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            Text first = Label("Title", column, "NIGHTHAWK", 186, TextAnchor.MiddleLeft, Left, new Vector2(84f, 322f), new Vector2(900f, 170f));
            Text second = Label("Title2", column, "KILLER", 186, TextAnchor.MiddleLeft, Left, new Vector2(84f, 172f), new Vector2(900f, 170f));
            first.font = second.font = _titleFont;
            second.color = new Color(0.96f, 0.29f, 0.17f);
            Label("Version", column, "v" + AndroidBuild.Version, 34, TextAnchor.LowerLeft, Left, new Vector2(568f, 112f), new Vector2(200f, 44f)).color = Color.white;
            Picture("Stroke", column, MenuSprite("BrushLine"), Vermilion, Left, new Vector2(384f, 72f), new Vector2(590f, 20f));

            Text completed = Label("Completed", column, "", 30, TextAnchor.MiddleLeft, Left, new Vector2(92f, 26f), new Vector2(560f, 40f));
            completed.color = Soft;
            Picture("Track", column, _white, Hairline, Left, new Vector2(392f, -6f), new Vector2(600f, 6f));
            Image bar = Picture("Done", column, _white, Vermilion, Left, new Vector2(392f, -6f), new Vector2(600f, 6f));
            Fill(bar);

            // One loaded brush stroke is the button that matters.
            MenuButton play = Item(MenuAction.Play, Rect("Play", column, Left, Left, new Vector2(440f, -136f), new Vector2(740f, 196f)), "PLAY", 88, null);
            play.Face.sprite = MenuSprite("Brush");
            play.Face.color = Vermilion;
            play.Label.font = _titleFont;
            Place(play.Label.rectTransform, Left, new Vector2(150f, 20f), new Vector2(440f, 90f));
            play.Label.alignment = TextAnchor.MiddleLeft;
            Picture("Icon", play.transform, MenuSprite("IconPlay"), Paper, Left, new Vector2(92f, 4f), Vector2.one * 74f);
            Text info = Label("Info", play.transform, "", 28, TextAnchor.MiddleLeft, Left, new Vector2(152f, -45f), new Vector2(560f, 36f));

            MenuButton missions = Item(MenuAction.Levels, Rect("Missions", column, Left, Left, new Vector2(392f, -306f), new Vector2(600f, 116f)), "MISSIONS", 52, "Panel");
            Place(missions.Label.rectTransform, Left, new Vector2(60f, 0f), new Vector2(400f, 90f));
            missions.Label.alignment = TextAnchor.MiddleLeft;
            Picture("Next", missions.transform, MenuSprite("IconNext"), Paper, Right, new Vector2(-58f, 0f), Vector2.one * 52f);

            MenuButton gear = Item(MenuAction.Settings, Rect("Settings", safe, Vector2.one, Vector2.one, new Vector2(-104f, -104f), Vector2.one * 124f), null, 0, "Panel");
            Picture("Icon", gear.transform, MenuSprite("IconGear"), Paper, Half, Vector2.zero, Vector2.one * 72f);

            Set(menus, "homeColumn", column);
            Set(menus, "playInfo", info);
            Set(menus, "completedText", completed);
            Set(menus, "completedBar", bar);
            return page;
        }

        // Missions

        private static CanvasGroup MissionsPage(MenuController menus, Transform canvas, MazeGame game)
        {
            CanvasGroup page = Panel("Levels", canvas, Night);
            Transform safe = SafeArea(page.transform);
            BackButton(safe);
            Heading(safe, "MISSIONS", new Vector2(210f, -96f));
            Text done = Label("Done", safe, "", 32, TextAnchor.MiddleRight, Vector2.one, new Vector2(-70f, -76f), new Vector2(700f, 44f));
            done.color = Soft;

            // The mission in progress, or a hint in the same place.
            RectTransform saved = Rect("Saved", safe, TopLeft, Vector2.one, new Vector2(0f, -226f), new Vector2(-140f, 128f));
            Box(saved.gameObject.AddComponent<Image>(), "Panel", Ink);
            Edge(saved);
            Text info = Label("Info", saved, "", 34, TextAnchor.MiddleLeft, Left, new Vector2(44f, 0f), new Vector2(760f, 100f));
            info.lineSpacing = 1.05f;
            Item(MenuAction.Play, Rect("Resume", saved, Right, Right, new Vector2(-452f, 0f), new Vector2(270f, 100f)), "RESUME", 40, "Panel", true);
            Item(MenuAction.StartOver, Rect("StartOver", saved, Right, Right, new Vector2(-162f, 0f), new Vector2(284f, 100f)), "START OVER", 40, "Panel");
            Text hint = Label("Hint", safe, "FINISH OR SKIP A MISSION TO OPEN THE NEXT ONE.", 34, TextAnchor.MiddleLeft, TopLeft, new Vector2(74f, -200f), new Vector2(1200f, 50f));
            hint.color = Soft;

            const int columns = 8, rows = Campaign.Levels / columns;
            RectTransform grid = Rect("Grid", safe, Vector2.zero, Vector2.one, new Vector2(0f, -134f), new Vector2(-128f, -340f));
            for (int i = 0; i < Campaign.Levels; i++)
            {
                int level = i + 1, x = i % columns, y = rows - 1 - i / columns;
                RectTransform cell = Rect("Mission" + level, grid, new Vector2(x / (float)columns, y / (float)rows), new Vector2((x + 1f) / columns, (y + 1f) / rows), Vector2.zero, new Vector2(-14f, -14f));
                MenuButton item = Item(MenuAction.Level, cell, level.ToString(), 58, "Panel");
                item.Label.font = _titleFont;
                item.Label.alignment = TextAnchor.MiddleLeft;
                Place(item.Label.rectTransform, Left, new Vector2(22f, 16f), new Vector2(90f, 60f));
                Image mark = Picture("Mark", cell, MenuSprite("IconTick"), Paper, Vector2.one, new Vector2(-32f, -34f), Vector2.one * 34f);
                Text place = Label("Place", cell, game.PlaceOf(level).ToUpperInvariant().Replace(' ', '\u00a0'), 23, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero, Vector2.zero);
                place.rectTransform.anchorMax = Vector2.right; // As wide as the card, on one line, with smaller letters where that is not enough.
                place.rectTransform.anchoredPosition = new Vector2(24f, 12f);
                place.rectTransform.sizeDelta = new Vector2(-36f, 28f);
                place.horizontalOverflow = HorizontalWrapMode.Wrap;
                place.resizeTextForBestFit = true;
                place.resizeTextMinSize = 14;
                place.resizeTextMaxSize = 23;
                place.color = Soft;
                Set(item, "level", level);
                Set(item, "mark", mark);
            }

            Set(menus, "savedBar", saved.gameObject);
            Set(menus, "savedInfo", info);
            Set(menus, "levelsHint", hint);
            Set(menus, "levelsDone", done);
            Set(menus, "tick", MenuSprite("IconTick"));
            Set(menus, "padlock", MenuSprite("IconLock"));
            return page;
        }

        // Settings: the list on the left, the chosen page on the right

        private const float SettingsSplit = 0.33f;

        private static CanvasGroup SettingsPage(MenuController menus, Transform canvas)
        {
            CanvasGroup page = Panel("Settings", canvas, Night);
            Transform safe = SafeArea(page.transform);
            BackButton(safe);
            Heading(safe, "SETTINGS", new Vector2(210f, -96f));

            RectTransform area = Rect("List", safe, Vector2.zero, new Vector2(SettingsSplit, 1f), new Vector2(20f, -84f), new Vector2(-100f, -228f));
            RectTransform list = Scroll(area, 14f);
            var column = list.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 8f;
            column.childControlWidth = column.childControlHeight = column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            RectTransform pane = Rect("Pane", safe, new Vector2(SettingsSplit, 0f), Vector2.one, new Vector2(-10f, 0f), new Vector2(-120f, -104f));
            Box(pane.gameObject.AddComponent<Image>(), "Panel", new Color(0.075f, 0.08f, 0.115f, 0.9f));
            Edge(pane);

            var sections = new List<Object>();
            RectTransform Section(string icon, string name)
            {
                RectTransform row = Rect(name, list, TopLeft, TopLeft, Vector2.zero, Vector2.zero);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 98f; // All eight fit without scrolling.
                MenuButton item = Item(MenuAction.Section, row, name, 38, "Panel", false, false);
                item.Label.alignment = TextAnchor.MiddleLeft;
                item.Label.rectTransform.anchorMin = Vector2.zero; // As wide as the row, so a long name takes two lines on a narrow screen.
                item.Label.rectTransform.anchorMax = Vector2.one;
                item.Label.rectTransform.offsetMin = new Vector2(108f, 0f);
                item.Label.rectTransform.offsetMax = new Vector2(-24f, 0f);
                item.Label.horizontalOverflow = HorizontalWrapMode.Wrap;
                item.Label.lineSpacing = 0.9f;
                Picture("Icon", row, MenuSprite("Icon" + icon), Paper, Left, new Vector2(58f, 0f), Vector2.one * 50f);
                Set(item, "level", sections.Count);

                RectTransform content = Rect(name, pane, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-120f, -92f));
                Text title = Label("Title", content, name, 64, TextAnchor.MiddleLeft, TopLeft, new Vector2(0f, 4f), new Vector2(900f, 76f));
                title.font = _titleFont;
                Picture("Stroke", content, MenuSprite("BrushLine"), Vermilion, TopLeft, new Vector2(210f, -90f), new Vector2(420f, 14f));
                sections.Add(content.gameObject);
                return content;
            }

            RectTransform at = Section("Sounds", "SOUNDS & VIBRATION");
            Set(menus, "soundSwitch", SwitchRow(at, 130f, "Sounds", "SOUND", MenuAction.Mute));
            Stepper(menus, at, 300f, "VOLUME", MenuAction.VolumeDown, MenuAction.VolumeUp, "soundLevel", "soundPips");
            Set(menus, "vibrationSwitch", SwitchRow(at, 532f, "Vibration", "VIBRATION", MenuAction.Vibration));
            Note(at, 682f, "A short buzz when you are hit, when a ninja goes down and when you pick something up.");

            at = Section("Camera", "CAMERA SPEED");
            Stepper(menus, at, 130f, "WHEN LOOKING AROUND", MenuAction.SlowerLook, MenuAction.FasterLook, "lookLevel", "lookPips");
            Note(at, 340f, "How far the view turns when you slide your thumb. 5 is the original speed.");

            at = Section("Aim", "AIM HELP & SENSITIVITY");
            Set(menus, "aimHelpSwitch", SwitchRow(at, 130f, "AimHelp", "AIM HELP", MenuAction.AimAssist));
            Note(at, 278f, "Slows the view when your aim is already close to a ninja, and pulls it slightly towards them. It never fires for you.");
            Stepper(menus, at, 462f, "SENSITIVITY WHEN AIMING WITH ZOOM", MenuAction.SlowerAim, MenuAction.FasterAim, "aimLevel", "aimPips");
            Note(at, 666f, "How far the view turns while you aim. Lower is steadier, higher is quicker. The sniper scope is always finer than the rest.");

            at = Section("Graphics", "GRAPHICS");
            for (int i = 0; i < 3; i++)
            {
                RectTransform third = Rect("Choice", at, new Vector2(i / 3f, 1f), new Vector2((i + 1) / 3f, 1f), new Vector2(0f, -190f), new Vector2(-16f, 120f));
                Set(Item(MenuAction.Graphics, third, ((GraphicsLevel)i).ToString().ToUpperInvariant(), 44, "Panel"), "level", i);
            }
            Note(at, 290f, "<b>LOW</b>  no shadows and a softer picture. The coolest and longest-lasting choice, for older phones.\n\n"
                + "<b>MEDIUM</b>  the original picture, with shadows.\n\n<b>HIGH</b>  the sharpest picture with smooth edges, for fast phones.");

            TextPage(Section("Info", "GAME INFO"), GameInfo);
            TextPage(Section("Privacy", "PRIVACY"), PrivacyPolicy);
            TextPage(Section("Person", "DEVELOPER INFO"), DeveloperInfo);

            at = Section("Mail", "FEEDBACK");
            Note(at, 130f, "Found a problem, or have an idea? Tell the developer. The button opens your email app with the address filled in.");
            MenuButton write = Item(MenuAction.Feedback, Rect("Write", at, TopLeft, TopLeft, new Vector2(260f, -320f), new Vector2(520f, 120f)), "WRITE AN EMAIL", 44, "Panel", true);
            write.Label.rectTransform.anchoredPosition = new Vector2(34f, 0f);
            Picture("Icon", write.transform, MenuSprite("IconMail"), Paper, Left, new Vector2(66f, 0f), Vector2.one * 54f);
            Note(at, 420f, "Or write to  " + AndroidBuild.Contact);

            SetArray(menus, "sections", sections.ToArray());
            return page;
        }

        private static string Topic(string title, string text) => "<color=#F5603F>" + title + "</color>\n" + text + "\n\n";

        private static string GameInfo => Topic("THE MISSION", "Ten ninjas are hiding in the maze. Defeat all ten, then leave through the exit. The exit stays sealed until the last one is down. You have three lives.")
            + Topic("MOVING", "Slide your left thumb to walk, and push all the way forward to run. Slide your right thumb to look around. Tap CROUCH once to crouch or stand, and twice quickly to jump. Ninjas hear running from further away.")
            + Topic("SHOOTING", "Hold FIRE to shoot. AIM steadies the gun and zooms in, and the sniper rifle has a scope. One silenced hit kills a ninja that has not noticed you, except the elite ones.")
            + Topic("WEAPONS", "You start with the Beretta M9. Three more guns lie in every maze: an Uzi, an AK-47, a shotgun or a sniper rifle. Walk over one to take it, and tap SWITCH GUN to change. An ammunition box has rounds for every weapon you carry.")
            + Topic("MEDICAL KITS", "There are two in every maze. Carry them with you and tap HEAL when you are hurt, to go back to 100% health.")
            + Topic("THE MAP", "At the top left. You are the blue arrow, ninjas are red dots, weapons are amber, medical kits are white crosses and the exit is the green ring.")
            + Topic("STOPPING", "Your progress is saved as you play. Leave whenever you like, and tap RESUME on the home page to go on.")
            + Topic("VERSION", "NightHawkKiller " + AndroidBuild.Version);

        private static string PrivacyPolicy => Topic("WHAT THE GAME COLLECTS", "Nothing. It has no accounts, no advertising and no tracking, and it never asks for your name, location, contacts, photos, camera or microphone.")
            + Topic("WHAT STAYS ON YOUR DEVICE", "Your progress, the mission you left in the middle and your settings are kept in the game's own storage on this device. They are not sent to the developer or to anyone else.")
            + Topic("IF YOU SEND FEEDBACK", "Your email app sends the message, not the game. The developer then has your email address and what you wrote, and uses them only to read and answer your message.")
            + Topic("HOW TO DELETE YOUR DATA", "Uninstall the game, or clear its storage in Android settings. If you have turned on Android's own backup, Google may keep a copy in your account, under your control. To have an email you sent deleted, write to the address below.")
            + Topic("CHANGES", "If a later version adds online play, advertising or purchases, this page will say what changes before you use them.")
            + Topic("CONTACT", AndroidBuild.Developer + "\n" + AndroidBuild.Contact + "\nEffective 25 December 2026");

        private static string DeveloperInfo => Topic("DESIGNED AND DEVELOPED BY", AndroidBuild.Developer + "\n" + AndroidBuild.Contact)
            + Topic("VERSION", "NightHawkKiller " + AndroidBuild.Version)
            + Topic("WITH THANKS TO", "Human models, surfaces, footsteps and gunshots are built from public-domain (CC0) work by MakeHuman, Poly Haven, the Free Firearm Sound Library and contributors to OpenGameArt.\n\n"
                + "The lettering is Barlow Condensed, copyright 2017 The Barlow Project Authors, under the SIL Open Font License 1.1.");

        // The other screens

        private static CanvasGroup PausePage(MenuController menus, Transform canvas)
        {
            CanvasGroup page = Panel("Pause", canvas, 0.8f);
            Transform safe = SafeArea(page.transform);
            Set(menus, "pauseTitle", Banner(safe, 390f, 118));
            Set(menus, "pauseInfo", Label("Info", safe, "", 36, TextAnchor.MiddleCenter, Half, new Vector2(0f, 296f), new Vector2(1200f, 50f)));
            MenuItem(MenuAction.Continue, "CONTINUE", safe, new Vector2(0f, 186f), new Vector2(580f, 112f), true);
            MenuItem(MenuAction.Retry, "RETRY MISSION", safe, new Vector2(0f, 62f), new Vector2(580f, 104f));
            MenuItem(MenuAction.Skip, "SKIP MISSION", safe, new Vector2(0f, -54f), new Vector2(580f, 104f));
            MenuItem(MenuAction.Settings, "SETTINGS", safe, new Vector2(0f, -170f), new Vector2(580f, 104f));
            MenuItem(MenuAction.SaveAndQuit, "STOP AND PLAY LATER", safe, new Vector2(0f, -286f), new Vector2(580f, 104f));
            Label("Hint", safe, "YOUR PROGRESS IN THIS MISSION IS SAVED", 28, TextAnchor.MiddleCenter, Half, new Vector2(0f, -372f), new Vector2(900f, 40f)).color = Soft;
            return page;
        }

        private static CanvasGroup ResultPage(MenuController menus, Transform canvas)
        {
            CanvasGroup page = Panel("Result", canvas, 0.84f);
            Transform safe = SafeArea(page.transform);
            Set(menus, "resultTitle", Banner(safe, 370f, 130));
            Text info = Label("Info", safe, "", 42, TextAnchor.MiddleCenter, Half, new Vector2(0f, 104f), new Vector2(1300f, 340f));
            info.lineSpacing = 1.1f;
            Set(menus, "resultInfo", info);
            MenuItem(MenuAction.Skip, "SKIP MISSION", safe, new Vector2(0f, -168f), new Vector2(560f, 110f));
            MenuItem(MenuAction.Retry, "PLAY AGAIN", safe, new Vector2(-250f, -310f), new Vector2(460f, 112f));
            MenuItem(MenuAction.SaveAndQuit, "HOME", safe, new Vector2(250f, -310f), new Vector2(460f, 112f), true);
            return page;
        }

        private static CanvasGroup ExitPage(Transform canvas)
        {
            CanvasGroup page = Panel("Exit", canvas, 0.84f);
            Transform safe = SafeArea(page.transform);
            Banner(safe, 160f, 104).text = "LEAVE THE GAME?";
            Label("Info", safe, "YOUR PROGRESS IS SAVED", 36, TextAnchor.MiddleCenter, Half, new Vector2(0f, 60f), new Vector2(1200f, 50f)).color = Soft;
            MenuItem(MenuAction.ExitConfirmed, "EXIT", safe, new Vector2(-230f, -90f), new Vector2(420f, 116f));
            MenuItem(MenuAction.Back, "STAY", safe, new Vector2(230f, -90f), new Vector2(420f, 116f), true);
            return page;
        }

        private static CanvasGroup ConfirmPage(MenuController menus, Transform canvas)
        {
            CanvasGroup page = Panel("Confirm", canvas, 0.86f);
            Transform safe = SafeArea(page.transform);
            Set(menus, "confirmTitle", Banner(safe, 160f, 104));
            Text info = Label("Info", safe, "", 36, TextAnchor.MiddleCenter, Half, new Vector2(0f, 60f), new Vector2(1500f, 50f));
            info.color = Soft;
            Set(menus, "confirmInfo", info);
            MenuItem(MenuAction.Confirm, "YES", safe, new Vector2(-230f, -90f), new Vector2(420f, 116f));
            MenuItem(MenuAction.Continue, "KEEP PLAYING", safe, new Vector2(230f, -90f), new Vector2(420f, 116f), true);
            return page;
        }

        // Parts

        private static CanvasGroup Panel(string name, Transform parent, float shade)
        {
            RectTransform panel = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            if (shade > 0f) panel.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.022f, 0.04f, shade); // Also stops touches reaching the game.
            return panel.gameObject.AddComponent<CanvasGroup>();
        }

        private static Transform SafeArea(Transform panel)
        {
            RectTransform safe = Rect("SafeArea", panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safe.gameObject.AddComponent<ScreenSafeArea>();
            return safe;
        }

        private static void Shade(string name, Transform page, string picture, Vector2 min, Vector2 max, float strength)
        {
            Image shade = Rect(name, page, min, max, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            shade.sprite = MenuSprite(picture);
            shade.color = new Color(0.02f, 0.02f, 0.04f, strength);
            shade.raycastTarget = false;
        }

        private static Text Heading(Transform parent, string text, Vector2 position)
        {
            Text title = Label("Title", parent, text, 78, TextAnchor.MiddleLeft, TopLeft, position + Vector2.up * 48f, new Vector2(600f, 96f));
            title.font = _titleFont;
            return title;
        }

        /// <summary>A large title in the middle, over a brush stroke.</summary>
        private static Text Banner(Transform safe, float y, int size)
        {
            Text title = Label("Title", safe, "", size, TextAnchor.MiddleCenter, Half, new Vector2(0f, y), new Vector2(1500f, 130f));
            title.font = _titleFont;
            return title;
        }

        private static void BackButton(Transform safe)
        {
            MenuButton back = Item(MenuAction.Back, Rect("Back", safe, TopLeft, TopLeft, new Vector2(124f, -96f), new Vector2(116f, 108f)), null, 0, "Panel");
            Picture("Icon", back.transform, MenuSprite("IconBack"), Paper, Half, new Vector2(-3f, 0f), Vector2.one * 56f);
        }

        private static MenuButton MenuItem(MenuAction action, string text, Transform parent, Vector2 position, Vector2 size, bool primary = false) =>
            Item(action, Rect(action.ToString(), parent, Half, Half, position, size), text, size.y > 110f ? 46 : 42, "Panel", primary);

        /// <summary>Turns a rectangle into a button. Without text it is up to the caller to add an icon.</summary>
        private static MenuButton Item(MenuAction action, RectTransform rect, string text, int size, string shape, bool primary = false, bool edge = true)
        {
            var face = rect.gameObject.AddComponent<Image>();
            if (shape != null)
            {
                Box(face, shape, primary ? Vermilion : Ink);
                if (edge) Edge(rect);
            }
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(0.68f, 0.68f, 0.68f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.5f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            var item = rect.gameObject.AddComponent<MenuButton>();
            Set(item, "action", action);
            Set(item, "face", face);
            if (text != null) Set(item, "label", Label("Label", rect, text, size, TextAnchor.MiddleCenter, Half, Vector2.zero, new Vector2(400f, 80f)));
            return item;
        }

        private static void Box(Image image, string shape, Color color)
        {
            image.sprite = MenuSprite(shape);
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        private static void Edge(RectTransform box)
        {
            Image edge = Rect("Edge", box, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            Box(edge, "PanelEdge", Hairline);
            edge.raycastTarget = false;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Fill(Image image)
        {
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
        }

        /// <summary>A strip across a settings page, measured from its top.</summary>
        private static RectTransform Strip(string name, RectTransform page, float top, float height)
        {
            RectTransform strip = Rect(name, page, TopLeft, Vector2.one, Vector2.zero, new Vector2(0f, height));
            strip.pivot = new Vector2(0.5f, 1f);
            strip.anchoredPosition = new Vector2(0f, -top);
            return strip;
        }

        /// <summary>A whole row that can be tapped, with a switch at its end.</summary>
        private static MenuSwitch SwitchRow(RectTransform page, float top, string icon, string name, MenuAction action)
        {
            RectTransform row = Strip(name, page, top, 128f);
            MenuButton item = Item(action, row, name, 44, "Panel");
            item.Label.alignment = TextAnchor.MiddleLeft;
            Place(item.Label.rectTransform, Left, new Vector2(112f, 0f), new Vector2(400f, 80f));
            Picture("Icon", row, MenuSprite("Icon" + icon), Paper, Left, new Vector2(62f, 0f), Vector2.one * 54f);
            Image track = Picture("Track", row, _white, Ink, Right, new Vector2(-114f, 0f), new Vector2(136f, 60f));
            Image knob = Picture("Knob", track.transform, _white, Paper, Half, Vector2.zero, new Vector2(56f, 44f));
            Text word = Label("Word", row, "", 40, TextAnchor.MiddleRight, Right, new Vector2(-210f, 0f), new Vector2(120f, 60f));
            var toggle = row.gameObject.AddComponent<MenuSwitch>();
            Set(toggle, "track", track);
            Set(toggle, "knob", knob.rectTransform);
            Set(toggle, "word", word);
            Set(toggle, "on", Vermilion);
            Set(toggle, "off", new Color(0.3f, 0.31f, 0.36f));
            Set(toggle, "travel", 32f);
            return toggle;
        }

        /// <summary>A minus button, ten steps, a plus button and the value.</summary>
        private static void Stepper(MenuController menus, RectTransform page, float top, string name, MenuAction down, MenuAction up, string value, string pips)
        {
            RectTransform row = Strip(name, page, top, 180f);
            Label("Name", row, name, 36, TextAnchor.MiddleLeft, TopLeft, Vector2.zero, new Vector2(700f, 50f)).color = Soft;
            Text number = Label("Value", row, "", 64, TextAnchor.LowerRight, Vector2.one, new Vector2(0f, 6f), new Vector2(200f, 64f));
            number.font = _titleFont;
            Item(down, Rect("Less", row, Vector2.zero, Vector2.zero, new Vector2(70f, 56f), new Vector2(140f, 112f)), "–", 96, "Panel");
            Item(up, Rect("More", row, Vector2.right, Vector2.right, new Vector2(-70f, 56f), new Vector2(140f, 112f)), "+", 96, "Panel");
            Image Bar(string part, Color color)
            {
                Image bar = Rect(part, row, Vector2.zero, Vector2.right, new Vector2(0f, 56f), new Vector2(-340f, 60f)).gameObject.AddComponent<Image>();
                bar.sprite = MenuSprite("Pips");
                bar.color = color;
                bar.raycastTarget = false;
                return bar;
            }
            Bar("Steps", Hairline);
            Image filled = Bar("Filled", Vermilion);
            Fill(filled);
            Set(menus, value, number);
            Set(menus, pips, filled);
        }

        private static Text Body(RectTransform rect, string content)
        {
            var text = rect.gameObject.AddComponent<Text>();
            text.font = _bodyFont;
            text.fontSize = 36;
            text.lineSpacing = 1.12f;
            text.color = new Color(Paper.r, Paper.g, Paper.b, 0.9f);
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = content;
            return text;
        }

        private static void Note(RectTransform page, float top, string content) => Body(Strip("Note", page, top, 300f), content);

        private static void TextPage(RectTransform page, string content)
        {
            RectTransform area = Rect("Text", page, Vector2.zero, Vector2.one, new Vector2(0f, -62f), new Vector2(0f, -124f));
            RectTransform inside = Scroll(area, 44f);
            Body(inside, content.TrimEnd());
        }

        /// <summary>Makes an area that scrolls up and down, with a thin bar that shows there is more. Returns what moves.</summary>
        private static RectTransform Scroll(RectTransform area, float gutter)
        {
            area.gameObject.AddComponent<Image>().color = Color.clear; // Something to drag.
            RectTransform window = Rect("Window", area, Vector2.zero, Vector2.one, new Vector2(-gutter * 0.5f, 0f), new Vector2(-gutter, 0f));
            window.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Rect("Content", window, TopLeft, Vector2.one, Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(0.5f, 1f);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform rail = Rect("Rail", area, Vector2.right, Vector2.one, Vector2.zero, new Vector2(6f, 0f));
            rail.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.06f);
            RectTransform handle = Rect("Handle", rail, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var grip = handle.gameObject.AddComponent<Image>();
            grip.color = Vermilion;
            var bar = rail.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle;
            bar.targetGraphic = grip;

            var scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = window;
            scroll.content = content;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            scroll.scrollSensitivity = 30f;
            return content;
        }
    }
}
