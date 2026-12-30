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
        private static readonly Vector2 TopLeft = Vector2.up, Left = new Vector2(0f, 0.5f), Right = new Vector2(1f, 0.5f);

        private const float Full = 1f; // The questions and results let the maze show through instead.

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
                HomePage(menus, canvas.transform), MissionsPage(menus, canvas.transform), SettingsPage(menus, canvas.transform),
                PausePage(menus, canvas.transform), ResultPage(menus, canvas.transform), ExitPage(canvas.transform), ConfirmPage(menus, canvas.transform)
            });
        }

        // Home

        /// <summary>Everything stands on the left. The ninjas have the right to themselves.</summary>
        private static CanvasGroup HomePage(MenuController menus, Transform canvas)
        {
            CanvasGroup page = Panel("Main", canvas, 0f);
            Transform safe = SafeArea(page.transform);
            RectTransform column = Rect("Column", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // These words stand over the sky, so they are white or bright, with a dark edge.
            _overWorld = true;
            Text first = Label("Title", column, Rainbow("COLOR POP"), 176, TextAnchor.MiddleLeft, Left, new Vector2(84f, 336f), new Vector2(900f, 170f));
            Text second = Label("Title2", column, "NINJAS", 176, TextAnchor.MiddleLeft, Left, new Vector2(84f, 178f), new Vector2(900f, 170f));
            Edged(first, 5f);
            Edged(second, 5f);
            Label("Version", column, "v" + AndroidBuild.Version, 32, TextAnchor.LowerLeft, Left, new Vector2(690f, 122f), new Vector2(200f, 44f));

            Text completed = Label("Completed", column, "", 36, TextAnchor.MiddleLeft, Left, new Vector2(92f, 28f), new Vector2(560f, 48f));
            _overWorld = false;

            MenuButton play = Item(MenuAction.Play, Rect("Play", column, Left, Left, new Vector2(384f, -118f), new Vector2(600f, 178f)), "PLAY", 88, "Panel", true);
            Place(play.Label.rectTransform, Left, new Vector2(170f, 24f), new Vector2(400f, 90f));
            play.Label.alignment = TextAnchor.MiddleLeft;
            Picture("Icon", play.transform, MenuSprite("IconPlay"), Palette.Words, Left, new Vector2(96f, 4f), Vector2.one * 84f);
            Text info = Label("Info", play.transform, "", 28, TextAnchor.MiddleLeft, Left, new Vector2(172f, -46f), new Vector2(404f, 36f));
            FitOneLine(info, 16, 28);

            MenuButton missions = Item(MenuAction.Levels, Rect("Missions", column, Left, Left, new Vector2(384f, -296f), new Vector2(600f, 124f)), "MISSIONS", 52, "Panel");
            Place(missions.Label.rectTransform, Left, new Vector2(60f, 0f), new Vector2(400f, 90f));
            missions.Label.alignment = TextAnchor.MiddleLeft;
            Picture("Next", missions.transform, MenuSprite("IconNext"), Palette.Words, Right, new Vector2(-58f, 0f), Vector2.one * 52f);

            MenuButton gear = Item(MenuAction.Settings, Rect("Settings", safe, Vector2.one, Vector2.one, new Vector2(-104f, -104f), Vector2.one * 124f), null, 0, "Panel");
            Picture("Icon", gear.transform, MenuSprite("IconGear"), Palette.Words, Half, Vector2.zero, Vector2.one * 72f);

            Set(menus, "homeColumn", column);
            Set(menus, "playInfo", info);
            Set(menus, "completedText", completed);
            return page;
        }

        // Missions

        private static CanvasGroup MissionsPage(MenuController menus, Transform canvas)
        {
            CanvasGroup page = Panel("Levels", canvas, Full);
            Transform safe = SafeArea(page.transform);
            BackButton(safe);
            Heading(safe, "MISSIONS", new Vector2(210f, -96f));
            Text done = Label("Done", safe, "", 32, TextAnchor.MiddleRight, Vector2.one, new Vector2(-70f, -76f), new Vector2(700f, 44f));
            done.color = Palette.Soft;

            // The mission in progress, or a hint in the same place.
            RectTransform saved = Rect("Saved", safe, TopLeft, Vector2.one, new Vector2(0f, -226f), new Vector2(-140f, 128f));
            Box(saved.gameObject.AddComponent<Image>(), "Panel", Palette.Card);
            Edge(saved);
            Text info = Label("Info", saved, "", 34, TextAnchor.MiddleLeft, Left, new Vector2(44f, 0f), new Vector2(760f, 100f));
            info.lineSpacing = 1.05f;
            Item(MenuAction.Play, Rect("Resume", saved, Right, Right, new Vector2(-452f, 0f), new Vector2(270f, 100f)), "RESUME", 40, "Panel", true);
            Item(MenuAction.StartOver, Rect("StartOver", saved, Right, Right, new Vector2(-162f, 0f), new Vector2(284f, 100f)), "START OVER", 40, "Panel");
            Text hint = Label("Hint", safe, "FINISH A MISSION TO OPEN THE NEXT ONE. YOU CAN SKIP ONE AT A TIME!", 34, TextAnchor.MiddleLeft, TopLeft, new Vector2(74f, -200f), new Vector2(1200f, 50f));
            hint.color = Palette.Soft;

            // Large cards for the newest missions only. What they say is decided when the page opens.
            const int columns = 5, rows = 2;
            RectTransform grid = Rect("Grid", safe, Vector2.zero, Vector2.one, new Vector2(0f, -134f), new Vector2(-128f, -340f));
            var cards = new Object[columns * rows];
            for (int i = 0; i < cards.Length; i++)
            {
                int x = i % columns, y = rows - 1 - i / columns;
                RectTransform cell = Rect("Mission", grid, new Vector2(x / (float)columns, y / (float)rows), new Vector2((x + 1f) / columns, (y + 1f) / rows), Vector2.zero, new Vector2(-20f, -20f));
                MenuButton item = Item(MenuAction.Level, cell, "", 128, "Panel");
                item.Label.font = _titleFont;
                item.Label.alignment = TextAnchor.MiddleLeft;
                Place(item.Label.rectTransform, Left, new Vector2(38f, 26f), new Vector2(260f, 130f));
                Image mark = Picture("Mark", cell, MenuSprite("IconTick"), Palette.Words, Vector2.one, new Vector2(-54f, -56f), Vector2.one * 56f);
                Text note = Label("Note", cell, "", 34, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(42f, 28f), new Vector2(260f, 44f));
                note.color = Palette.Soft;
                Set(item, "mark", mark);
                Set(item, "note", note);
                cards[i] = item;
            }

            SetArray(menus, "missionCards", cards);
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
            CanvasGroup page = Panel("Settings", canvas, Full);
            Transform safe = SafeArea(page.transform);
            BackButton(safe);
            Heading(safe, "SETTINGS", new Vector2(210f, -96f), 58);

            RectTransform area = Rect("List", safe, Vector2.zero, new Vector2(SettingsSplit, 1f), new Vector2(20f, -84f), new Vector2(-100f, -228f));
            RectTransform list = Scroll(area, 14f);
            var column = list.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 8f;
            column.childControlWidth = column.childControlHeight = column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            RectTransform pane = Rect("Pane", safe, new Vector2(SettingsSplit, 0f), Vector2.one, new Vector2(-10f, 0f), new Vector2(-120f, -104f));
            Box(pane.gameObject.AddComponent<Image>(), "Panel", Palette.Card);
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
                Picture("Icon", row, MenuSprite("Icon" + icon), Palette.Words, Left, new Vector2(58f, 0f), Vector2.one * 50f);
                Set(item, "level", sections.Count);

                RectTransform content = Rect(name, pane, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-120f, -92f));
                Text title = Label("Title", content, name, 64, TextAnchor.MiddleLeft, TopLeft, new Vector2(0f, 4f), new Vector2(900f, 76f));
                title.font = _titleFont;
                Picture("Stroke", content, MenuSprite("BrushLine"), Palette.Orange, TopLeft, new Vector2(210f, -90f), new Vector2(420f, 14f));
                sections.Add(content.gameObject);
                return content;
            }

            RectTransform at = Section("Sounds", "SOUNDS & VIBRATION");
            Set(menus, "soundSwitch", SwitchRow(at, 130f, "Sounds", "SOUND", MenuAction.Mute));
            Stepper(menus, at, 300f, "VOLUME", MenuAction.VolumeDown, MenuAction.VolumeUp, "soundLevel", "soundPips");
            Set(menus, "vibrationSwitch", SwitchRow(at, 532f, "Vibration", "VIBRATION", MenuAction.Vibration));
            Note(at, 682f, "A short buzz when paint hits you, when you tag a ninja and when you pick something up.");

            at = Section("Camera", "CAMERA SPEED");
            Stepper(menus, at, 130f, "WHEN LOOKING AROUND", MenuAction.SlowerLook, MenuAction.FasterLook, "lookLevel", "lookPips");
            Note(at, 340f, "How far the view turns when you slide your thumb. 5 is the original speed.");

            at = Section("Aim", "AIM HELP");
            Set(menus, "aimHelpSwitch", SwitchRow(at, 130f, "AimHelp", "AIM HELP", MenuAction.AimAssist));
            Note(at, 278f, "Slows the view when your aim is already close to a ninja, and pulls it slightly towards them. It never pops for you.\n\nIt works up to mission " + LevelRules.LastAimHelp + ". From mission " + (LevelRules.LastAimHelp + 1) + " on you aim all by yourself, whatever you choose here.");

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
            Picture("Icon", write.transform, MenuSprite("IconMail"), Palette.Words, Left, new Vector2(66f, 0f), Vector2.one * 54f);
            Note(at, 420f, "Or write to  " + AndroidBuild.Contact);

            SetArray(menus, "sections", sections.ToArray());
            return page;
        }

        private static string Rainbow(string word)
        {
            var letters = new System.Text.StringBuilder();
            int next = 0;
            foreach (char letter in word)
                letters.Append(letter == ' ' ? " " : "<color=#" + ColorUtility.ToHtmlStringRGB(PopColors.Rainbow[next++ % PopColors.Rainbow.Length]) + ">" + letter + "</color>");
            return letters.ToString();
        }

        private static string Topic(string title, string text) => "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Pink) + ">" + title + "</color>\n" + text + "\n\n";

        private static string GameInfo => Topic("THE GAME", "Cheeky ninjas are hiding in a maze: in a garden, a Chinese courtyard, an Indian market, an American street, a jungle or the mountains. Every mission takes you to another place. Tag them all with color pop balls, and the rainbow gate wakes up. Then run to the rainbow!")
            + Topic("MOVING", "Slide your left thumb to walk, and push all the way forward to run. Slide your right thumb to look around. Tap HIDE once to duck or stand, and twice quickly to jump. Ninjas hear running from further away.")
            + Topic("POPPING", "Hold POP! to shoot color balls. The number shows how many are left. Tag a ninja that has not noticed you with a single ball, and it is a SNEAKY POP! That does not work on ninjas with a purple headband.")
            + Topic("PAINT ON YOU", "The ninjas throw color balls too. Step aside! Every ball that hits you takes some of the ALL CLEAN bar, and it does not fill up again by itself. When it is empty you are covered in paint, and the mission starts from the beginning.")
            + Topic("MISSIONS", "There is always a next one, and it is a little harder: EASY up to mission 5, NORMAL up to 12, HARD up to 20, EXPERT up to 30, and EXTREME after that. You start with 10 ninjas in a small maze. From mission 30 there are 20. They notice you sooner, help each other and throw faster, while there are fewer buckets and towels. From mission 21 there is no aim help.")
            + Topic("SKIPPING", "Stuck? You can skip a mission, but only one at a time. Go back and finish it before you skip another.")
            + Topic("TOYS", "You start with the Pop pistol. The Color blaster lies somewhere in every maze: it is faster, but loud. Walk over it to take it, and tap SWAP TOY to change. A bucket has color balls for both. There is nothing to refill.")
            + Topic("TOWELS", "Tap TOWEL to wipe all the paint off and fill the ALL CLEAN bar. The first missions have two, later ones have one, and from mission 25 you must do without. Save them for when you need them!")
            + Topic("THE MAP", "At the top left. You are the dark arrow, ninjas are pink dots, the Color blaster is orange, towels are blue crosses and the rainbow gate is the purple ring.")
            + Topic("STOPPING", "Your game is saved as you play. Stop whenever you like, and tap RESUME on the home page to go on.")
            + Topic("VERSION", AndroidBuild.Product + " " + AndroidBuild.Version);

        private static string PrivacyPolicy => Topic("WHAT THE GAME COLLECTS", "Nothing. It has no accounts, no advertising and no tracking, and it never asks for your name, location, contacts, photos, camera or microphone.")
            + Topic("WHAT STAYS ON YOUR DEVICE", "Your progress, the mission you left in the middle and your settings are kept in the game's own storage on this device. They are not sent to the developer or to anyone else.")
            + Topic("IF YOU SEND FEEDBACK", "Your email app sends the message, not the game. The developer then has your email address and what you wrote, and uses them only to read and answer your message.")
            + Topic("HOW TO DELETE YOUR DATA", "Uninstall the game, or clear its storage in Android settings. If you have turned on Android's own backup, Google may keep a copy in your account, under your control. To have an email you sent deleted, write to the address below.")
            + Topic("CHANGES", "If a later version adds online play, advertising or purchases, this page will say what changes before you use them.")
            + Topic("CONTACT", AndroidBuild.Developer + "\n" + AndroidBuild.Contact + "\nEffective 25 December 2026");

        private static string DeveloperInfo => Topic("DESIGNED AND DEVELOPED BY", AndroidBuild.Developer + "\n" + AndroidBuild.Contact)
            + Topic("VERSION", AndroidBuild.Product + " " + AndroidBuild.Version)
            + Topic("WITH THANKS TO", "The walls, floors, plants and sky are made from public-domain (CC0) photographs by Poly Haven and ambientCG. Footsteps and garden sounds are built from public-domain (CC0) recordings. Everything else you see and hear was made for this game.\n\n"
                + "The lettering is Lilita One, copyright 2011 Juan Montoreano, and Balsamiq Sans, copyright 2011 The Balsamiq Sans Project Authors, both under the SIL Open Font License 1.1.");

        // The other screens

        private static CanvasGroup PausePage(MenuController menus, Transform canvas)
        {
            CanvasGroup page = Panel("Pause", canvas, 0.8f);
            Transform safe = SafeArea(page.transform);
            Set(menus, "pauseTitle", Banner(safe, 390f, 118));
            Set(menus, "pauseInfo", Label("Info", safe, "", 36, TextAnchor.MiddleCenter, Half, new Vector2(0f, 296f), new Vector2(1200f, 50f)));
            MenuItem(MenuAction.Continue, "CONTINUE", safe, new Vector2(0f, 186f), new Vector2(580f, 112f), true);
            MenuItem(MenuAction.Retry, "START AGAIN", safe, new Vector2(0f, 62f), new Vector2(580f, 104f));
            Shrink(MenuItem(MenuAction.Skip, "SKIP MISSION", safe, new Vector2(0f, -54f), new Vector2(580f, 104f)));
            MenuItem(MenuAction.Settings, "SETTINGS", safe, new Vector2(0f, -170f), new Vector2(580f, 104f));
            MenuItem(MenuAction.SaveAndQuit, "PLAY LATER", safe, new Vector2(0f, -286f), new Vector2(580f, 104f));
            Label("Hint", safe, "YOUR GAME IS SAVED", 28, TextAnchor.MiddleCenter, Half, new Vector2(0f, -372f), new Vector2(900f, 40f)).color = Palette.Soft;
            return page;
        }

        /// <summary>Smaller letters when the words are long.</summary>
        private static void Shrink(MenuButton button)
        {
            button.Label.resizeTextMaxSize = button.Label.fontSize;
            button.Label.resizeTextMinSize = 24;
            button.Label.resizeTextForBestFit = true;
        }

        private static CanvasGroup ResultPage(MenuController menus, Transform canvas)
        {
            CanvasGroup page = Panel("Result", canvas, 0.84f);
            Transform safe = SafeArea(page.transform);
            Set(menus, "resultTitle", Banner(safe, 370f, 130));
            Text info = Label("Info", safe, "", 42, TextAnchor.MiddleCenter, Half, new Vector2(0f, 104f), new Vector2(1300f, 340f));
            info.lineSpacing = 1.1f;
            Set(menus, "resultInfo", info);
            Shrink(MenuItem(MenuAction.Skip, "SKIP MISSION", safe, new Vector2(0f, -168f), new Vector2(560f, 110f)));
            MenuItem(MenuAction.Retry, "PLAY AGAIN", safe, new Vector2(-250f, -310f), new Vector2(460f, 112f));
            MenuItem(MenuAction.SaveAndQuit, "HOME", safe, new Vector2(250f, -310f), new Vector2(460f, 112f));
            return page;
        }

        private static CanvasGroup ExitPage(Transform canvas)
        {
            CanvasGroup page = Panel("Exit", canvas, 0.84f);
            Transform safe = SafeArea(page.transform);
            Banner(safe, 160f, 104).text = "STOP PLAYING?";
            Label("Info", safe, "YOUR GAME IS SAVED", 36, TextAnchor.MiddleCenter, Half, new Vector2(0f, 60f), new Vector2(1200f, 50f)).color = Palette.Soft;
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
            info.color = Palette.Soft;
            Set(menus, "confirmInfo", info);
            MenuItem(MenuAction.Confirm, "YES", safe, new Vector2(-230f, -90f), new Vector2(420f, 116f));
            MenuItem(MenuAction.Continue, "KEEP PLAYING", safe, new Vector2(230f, -90f), new Vector2(420f, 116f), true);
            return page;
        }

        // Parts

        private static CanvasGroup Panel(string name, Transform parent, float shade)
        {
            RectTransform panel = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            if (shade > 0f) panel.gameObject.AddComponent<Image>().color = new Color(Palette.Page.r, Palette.Page.g, Palette.Page.b, shade); // Also stops touches reaching the game.
            return panel.gameObject.AddComponent<CanvasGroup>();
        }

        private static Transform SafeArea(Transform panel)
        {
            RectTransform safe = Rect("SafeArea", panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safe.gameObject.AddComponent<ScreenSafeArea>();
            return safe;
        }

        /// <summary>Uses smaller letters where the words would not fit. The text itself must not contain ordinary spaces.</summary>
        private static void FitOneLine(Text text, int smallest, int largest)
        {
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = smallest;
            text.resizeTextMaxSize = largest;
        }

        private static Text Heading(Transform parent, string text, Vector2 position, int size = 78)
        {
            Text title = Label("Title", parent, text, size, TextAnchor.MiddleLeft, TopLeft, position + Vector2.up * 48f, new Vector2(600f, 96f));
            title.font = _titleFont;
            return title;
        }

        /// <summary>A large title in the middle.</summary>
        private static Text Banner(Transform safe, float y, int size)
        {
            Text title = Label("Title", safe, "", size, TextAnchor.MiddleCenter, Half, new Vector2(0f, y), new Vector2(1500f, 130f));
            title.font = _titleFont;
            return title;
        }

        private static void BackButton(Transform safe)
        {
            MenuButton back = Item(MenuAction.Back, Rect("Back", safe, TopLeft, TopLeft, new Vector2(124f, -96f), new Vector2(116f, 108f)), null, 0, "Panel");
            Picture("Icon", back.transform, MenuSprite("IconBack"), Palette.Words, Half, new Vector2(-3f, 0f), Vector2.one * 56f);
        }

        private static MenuButton MenuItem(MenuAction action, string text, Transform parent, Vector2 position, Vector2 size, bool primary = false) =>
            Item(action, Rect(action.ToString(), parent, Half, Half, position, size), text, size.y > 110f ? 46 : 42, "Panel", primary);

        /// <summary>Turns a rectangle into a button. Without text it is up to the caller to add an icon.</summary>
        private static MenuButton Item(MenuAction action, RectTransform rect, string text, int size, string shape, bool primary = false, bool edge = true)
        {
            var face = rect.gameObject.AddComponent<Image>();
            if (shape != null)
            {
                Box(face, shape, primary ? Palette.Chosen : Palette.Card);
                if (edge) Edge(rect);
            }
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(0.82f, 0.82f, 0.9f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.55f);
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
            Box(edge, "PanelEdge", Palette.Line);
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
            Picture("Icon", row, MenuSprite("Icon" + icon), Palette.Words, Left, new Vector2(62f, 0f), Vector2.one * 54f);
            Image track = Picture("Track", row, null, White, Right, new Vector2(-114f, 0f), new Vector2(140f, 66f));
            Box(track, "Panel", Palette.Green);
            Image knob = Picture("Knob", track.transform, _disc, White, Half, Vector2.zero, Vector2.one * 52f);
            Text word = Label("Word", row, "", 40, TextAnchor.MiddleRight, Right, new Vector2(-210f, 0f), new Vector2(120f, 60f));
            var toggle = row.gameObject.AddComponent<MenuSwitch>();
            Set(toggle, "track", track);
            Set(toggle, "knob", knob.rectTransform);
            Set(toggle, "word", word);
            Set(toggle, "on", Palette.Green);
            Set(toggle, "off", new Color(0.68f, 0.72f, 0.82f));
            Set(toggle, "travel", 32f);
            return toggle;
        }

        /// <summary>A minus button, ten steps, a plus button and the value.</summary>
        private static void Stepper(MenuController menus, RectTransform page, float top, string name, MenuAction down, MenuAction up, string value, string pips)
        {
            RectTransform row = Strip(name, page, top, 180f);
            Label("Name", row, name, 36, TextAnchor.MiddleLeft, TopLeft, Vector2.zero, new Vector2(700f, 50f)).color = Palette.Soft;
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
            Bar("Steps", Palette.Line);
            Image filled = Bar("Filled", Palette.Orange);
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
            text.color = Palette.Words;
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
            rail.gameObject.AddComponent<Image>().color = Palette.Line;
            RectTransform handle = Rect("Handle", rail, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var grip = handle.gameObject.AddComponent<Image>();
            grip.color = Palette.Orange;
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
