using System;
using System.Collections.Generic;
using System.IO;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.UI;
using NightHawkKiller.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace NightHawkKiller.Editor
{
    /// <summary>Generates the Milestone 3 test arena, so the scene is always reproducible from code.</summary>
    public static partial class ArenaBuilder
    {
        public const string ScenePath = Root + "/Scenes/TestArena.unity";
        private const string Root = "Assets/NightHawkKiller";
        private const string Generated = Root + "/Generated";
        private const float WallHeight = 3.2f;
        private const int PlayerLayer = 2; // Ignore Raycast, so the player never blocks their own shots.

        private static Material _stone, _wood, _floor, _target, _targetHead, _lamp, _puff, _drop;
        private static Material[] _splats;
        private static Sprite _disc, _ring, _arc, _vignette, _white;
        private static bool _overWorld; // Whether words are being placed straight over the 3D picture, where they need an edge.
        private static Font _font, _bodyFont, _titleFont;

        [MenuItem("NightHawkKiller/Build Test Arena")]
        public static void Build()
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Generated);
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateAssets();
            BuildLighting();
            BuildWorld();
            BuildTargets();
            BuildPlayerAndHud(null);

            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("Could not save " + ScenePath);
            ListScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[ArenaBuilder] Saved " + ScenePath);
        }

        // Assets

        private static void CreateAssets()
        {
            _stone = Lit("Stone", new Color(0.36f, 0.38f, 0.43f), 0.15f);
            _wood = Lit("Wood", new Color(0.36f, 0.2f, 0.12f), 0.25f);
            _floor = Lit("Floor", new Color(0.2f, 0.21f, 0.23f), 0.35f);
            _target = Lit("Target", new Color(0.62f, 0.12f, 0.1f), 0.2f);
            _targetHead = Lit("TargetHead", new Color(0.92f, 0.78f, 0.5f), 0.2f);
            _lamp = Unlit("Lamp", new Color(1f, 0.72f, 0.36f), null);
            Texture2D discTexture = Circle("Disc", false);
            _puff = Unlit("PopPuff", Color.white, discTexture);
            _drop = SaveMaterial("PaintDrop", "Universal Render Pipeline/Particles/Unlit", m =>
            {
                m.SetTexture("_BaseMap", discTexture);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            });
            _splats = new Material[4];
            for (int i = 0; i < _splats.Length; i++)
            {
                Texture2D picture = KidsArt("Splat" + (i + 1));
                _splats[i] = SaveMaterial("Splat" + (i + 1), "NightHawkKiller/Splat", m => m.SetTexture("_BaseMap", picture));
            }
            CreateBalls();
            CreatePlastic();
            CreateGarden();
            _disc = SpriteOf("Disc");
            Circle("Ring", true);
            _ring = SpriteOf("Ring");
            _arc = Shape("Arc", (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y), angle = Mathf.Abs(Mathf.Atan2(x, y) * Mathf.Rad2Deg);
                float thickness = Mathf.Lerp(0.07f, 0.015f, angle / 16f);
                return Mathf.Clamp01((thickness - Mathf.Abs(d - 0.9f)) * 60f) * Mathf.Clamp01((16f - angle) * 0.6f);
            });
            // Paint that has run in from the edges of the screen.
            _vignette = Shape("SplashEdge", (x, y) =>
            {
                float angle = Mathf.Atan2(y, x), wave = 0.07f * Mathf.Sin(angle * 9f) + 0.05f * Mathf.Sin(angle * 17f + 1f) + 0.04f * Mathf.Sin(angle * 5f + 2f);
                float edge = Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 4f) + Mathf.Pow(Mathf.Abs(y), 4f), 0.25f);
                return Mathf.SmoothStep(0f, 1f, (edge + wave - 0.94f) / 0.05f);
            });
            _white = Shape("White", (x, y) => 1f);
            _font = Typeface("LilitaOne-Regular");
            _bodyFont = Typeface("BalsamiqSans-Bold");
            _titleFont = Typeface("LilitaOne-Regular");
        }

        private static Font Typeface(string name) =>
            AssetDatabase.LoadAssetAtPath<Font>($"{Root}/Art/Fonts/{name}.ttf") ?? throw new Exception("Missing font " + name);

        private static Material Lit(string name, Color color, float smoothness, float metallic = 0f) =>
            SaveMaterial(name, "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", metallic);
            });

        private static Material Unlit(string name, Color color, Texture2D cutout) =>
            SaveMaterial(name, "Universal Render Pipeline/Unlit", m =>
            {
                m.SetColor("_BaseColor", color);
                if (cutout == null) return;
                m.SetTexture("_BaseMap", cutout);
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            });

        private static Material SaveMaterial(string name, string shaderName, Action<Material> setup)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new Exception("Missing shader " + shaderName);
            string path = $"{Generated}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            setup(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D Circle(string name, bool ring)
        {
            const int size = 256;
            string path = $"{Generated}/{name}.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float outer = size * 0.5f - 2f, inner = ring ? outer - 12f : -10f;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * size * 0.5f);
                    float a = Mathf.Clamp01(outer - d) * Mathf.Clamp01(d - inner);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>A white sprite whose opacity is a function of position, from -1 to 1 on both axes.</summary>
        private static Sprite Shape(string name, Func<float, float, float> opacity)
        {
            const int size = 256;
            string path = $"{Generated}/{name}.png";
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, opacity((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f)));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return SpriteOf(name);
        }

        private static Sprite SpriteOf(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{Generated}/{name}.png")
            ?? throw new Exception("Missing sprite " + name);

        // World

        private static Light BuildLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.25f, 0.31f, 0.43f);
            RenderSettings.ambientEquatorColor = new Color(0.19f, 0.21f, 0.27f);
            RenderSettings.ambientGroundColor = new Color(0.1f, 0.09f, 0.09f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.022f;
            RenderSettings.fogColor = new Color(0.07f, 0.1f, 0.16f);

            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.62f, 0.74f, 1f);
            moon.intensity = 1.1f;
            moon.shadows = LightShadows.Hard;
            moon.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            return moon;
        }

        private static void BuildWorld()
        {
            Transform world = new GameObject("World").transform;
            Box("Floor", world, new Vector3(0f, -0.25f, 0f), new Vector3(40f, 0.5f, 30f), _floor);

            Wall(world, 0f, 15f, 40.4f, 0.4f);
            Wall(world, 0f, -15f, 40.4f, 0.4f);
            Wall(world, 20f, 0f, 0.4f, 30f);
            Wall(world, -20f, 0f, 0.4f, 30f);

            // Maze section on the west side: corridors with 3.6 m of clear width.
            Wall(world, -4f, 7f, 0.4f, 16f);
            Wall(world, -4f, -11f, 0.4f, 8f);
            Wall(world, -8f, -3f, 0.4f, 16f);
            Wall(world, -12f, 5f, 0.4f, 12f);
            Wall(world, -12f, -11f, 0.4f, 8f);
            Wall(world, -16f, -1f, 0.4f, 20f);
            Wall(world, -10f, 11f, 4f, 0.4f);

            // Cover in the open yard on the east side.
            Crate(world, 3f, 2f, 1.2f, 1.2f);
            Crate(world, 7f, -4f, 2f, 1.1f);
            Crate(world, 11f, 4f, 1.4f, 1.8f);
            Crate(world, 14f, -7f, 2.4f, 1.1f);
            Crate(world, 2f, 9f, 1.6f, 1.1f);
            Box("LowBeam", world, new Vector3(12f, 1.5f, 11f), new Vector3(5f, 0.3f, 2f), _wood);
            Box("BeamPostA", world, new Vector3(9.6f, 0.7f, 11f), new Vector3(0.2f, 1.4f, 2f), _wood);
            Box("BeamPostB", world, new Vector3(14.4f, 0.7f, 11f), new Vector3(0.2f, 1.4f, 2f), _wood);

            Lantern(world, new Vector3(-6f, 2.4f, -10f));
            Lantern(world, new Vector3(-14f, 2.4f, 8f));
            Lantern(world, new Vector3(8f, 2.4f, 9f));
            Lantern(world, new Vector3(15f, 2.4f, -10f));
        }

        private static void Wall(Transform parent, float x, float z, float width, float depth)
        {
            Box("Wall", parent, new Vector3(x, WallHeight * 0.5f, z), new Vector3(width, WallHeight, depth), _stone);
            GameObject cap = Box("WallCap", parent, new Vector3(x, WallHeight + 0.06f, z),
                new Vector3(width + 0.16f, 0.12f, depth + 0.16f), _wood);
            UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
        }

        private static void Crate(Transform parent, float x, float z, float size, float height) =>
            Box("Crate", parent, new Vector3(x, height * 0.5f, z), new Vector3(size, height, size), _wood);

        private static void Lantern(Transform parent, Vector3 position)
        {
            GameObject lamp = Box("Lantern", parent, position, new Vector3(0.28f, 0.4f, 0.28f), _lamp);
            UnityEngine.Object.DestroyImmediate(lamp.GetComponent<Collider>());
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(parent);
            light.transform.position = position;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.62f, 0.3f);
            light.range = 9f;
            light.intensity = 7f;
        }

        private static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material,
            bool isStatic = true)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(box, StaticEditorFlags.BatchingStatic);
            return box;
        }

        private static void BuildTargets()
        {
            Target(new Vector3(6f, 0f, 6f), 180f, 0f);
            Target(new Vector3(16f, 0f, 2f), 250f, 0f);
            Target(new Vector3(10f, 0f, -11f), 0f, 3f);
            Target(new Vector3(4f, 0f, 13f), 180f, 2f);
            Target(new Vector3(17f, 0f, 10f), 220f, 0f);
            Target(new Vector3(-6f, 0f, 12f), 180f, 0f);
            Target(new Vector3(-14f, 0f, -8f), 0f, 0f);
            Target(new Vector3(-18f, 0f, 12f), 180f, 0f);
        }

        private static void Target(Vector3 position, float yaw, float slide)
        {
            (GameObject root, Transform pivot) = TargetBody(position, yaw);
            var dummy = root.AddComponent<TargetDummy>();
            Set(dummy, "pivot", pivot);
            Set(dummy, "slideDistance", slide);
        }

        private static (GameObject root, Transform pivot) TargetBody(Vector3 position, float yaw)
        {
            var root = new GameObject("Target");
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var health = root.AddComponent<Damageable>();
            Transform pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root.transform, false);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(pivot, false);
            body.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            body.transform.localScale = new Vector3(0.6f, 0.75f, 0.4f);
            body.GetComponent<Renderer>().sharedMaterial = _target;
            Set(body.AddComponent<Hitbox>(), "owner", health);

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(pivot, false);
            head.transform.localPosition = new Vector3(0f, 1.63f, 0f);
            head.transform.localScale = Vector3.one * 0.34f;
            head.GetComponent<Renderer>().sharedMaterial = _targetHead;
            var headBox = head.AddComponent<Hitbox>();
            Set(headBox, "owner", health);
            Set(headBox, "isHead", true);

            Transform aim = new GameObject("AimPoint").transform;
            aim.SetParent(pivot, false);
            aim.localPosition = new Vector3(0f, 1.2f, 0f);
            Set(root.AddComponent<AimTarget>(), "aimPoint", aim);
            return (root, pivot);
        }

        // Player

        private static void BuildPlayerAndHud(MazeGame maze)
        {
            var root = new GameObject("Player") { layer = PlayerLayer, tag = "Player" };
            root.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -10f), Quaternion.identity);
            var body = root.AddComponent<CharacterController>();
            body.radius = 0.35f;
            body.height = 1.8f;
            body.center = Vector3.up * 0.9f;
            body.stepOffset = 0.3f;
            var input = root.AddComponent<PlayerInputState>();
            var assist = root.AddComponent<AimAssist>();
            var player = root.AddComponent<PlayerController>();

            var camera = new GameObject("View") { tag = "MainCamera", layer = PlayerLayer }.AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.transform.localPosition = Vector3.up * 1.65f;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 90f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            camera.gameObject.AddComponent<AudioListener>();
            Set(player, "view", camera);
            Set(player, "aimAssist", assist);

            Transform gun = new GameObject("Weapon") { layer = PlayerLayer }.transform;
            gun.SetParent(camera.transform, false);
            UnityEngine.Object[] models = HeldToys(gun);

            Transform muzzle = new GameObject("Muzzle") { layer = PlayerLayer }.transform;
            muzzle.SetParent(gun, false);
            muzzle.localPosition = new Vector3(0f, 0.045f, 0.15f);

            GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Quad);
            puff.name = "Puff";
            puff.layer = PlayerLayer;
            UnityEngine.Object.DestroyImmediate(puff.GetComponent<Collider>());
            puff.transform.SetParent(muzzle, false);
            puff.transform.localPosition = new Vector3(0f, 0f, 0.05f);
            var puffRenderer = puff.GetComponent<Renderer>();
            puffRenderer.sharedMaterial = _puff;
            puffRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var weapon = root.AddComponent<WeaponController>();
            SetArray(weapon, "arsenal", Arsenal());
            Set(weapon, "input", input);
            Set(weapon, "player", player);
            Set(weapon, "view", camera.transform);
            Set(weapon, "muzzle", muzzle);
            PaintSplats splats = BuildSplats();
            Set(weapon, "balls", BuildPopBalls(splats));

            var weaponView = gun.gameObject.AddComponent<WeaponView>();
            Set(weaponView, "weapon", weapon);
            Set(weaponView, "player", player);
            Set(weaponView, "view", camera.transform);
            Set(weaponView, "puff", puffRenderer);
            Set(weaponView, "muzzle", muzzle);
            SetArray(weaponView, "models", models);

            AudioSource Speaker()
            {
                var speaker = root.AddComponent<AudioSource>();
                speaker.playOnAwake = false;
                speaker.spatialBlend = 0f;
                return speaker;
            }
            AudioSource ambience = Speaker();
            ambience.loop = true;
            ambience.volume = 0.35f;
            var audio = root.AddComponent<PlayerAudio>();
            Set(audio, "source", Speaker());
            Set(audio, "feet", Speaker());
            Set(audio, "ambience", ambience);
            SetArray(audio, "steps", Clips("StepStone", 6));
            foreach ((string field, string clip) in new[] { ("dry", "EmptyToy"), ("change", "SwapToy"), ("pickup", "PickupToy"), ("heal", "Towel"), ("hit", "TagDing"), ("hurt", "SplatOnMe"), ("tap", "Tap"), ("win", "Hooray") })
                Set(audio, field, Clip(clip));
            Set(audio, "weapon", weapon);
            Set(audio, "player", player);

            var arena = new GameObject("Arena");
            Set(arena.AddComponent<TestArena>(), "weapon", weapon);
            var performance = arena.AddComponent<PerformanceLog>();

            if (maze != null)
            {
                Set(maze, "player", player);
                Set(maze, "view", camera);
                Set(maze, "assist", assist);
                Set(maze, "input", input);
                Set(maze, "weapon", weapon);
                Set(maze, "sounds", audio);
                Set(maze, "splats", splats);
                Set(maze, "butterflies", Butterflies()[0]);
                var health = root.AddComponent<PlayerHealth>();
                Set(health, "weapon", weapon);
                Set(maze, "health", health);
                Set(maze, "squad", BuildSquad(player, health, weapon, camera.transform, body, splats));
            }
            BuildHud(input, player, weapon, performance, maze);
        }

        private static PopBalls BuildPopBalls(PaintSplats splats)
        {
            var root = new GameObject("PopBalls");
            var balls = new UnityEngine.Object[28];
            for (int i = 0; i < balls.Length; i++) balls[i] = ColorBall("PopBall", root.transform, 0.13f, 0);
            var pool = root.AddComponent<PopBalls>();
            SetArray(pool, "balls", balls);
            Set(pool, "splats", splats);
            return pool;
        }

        /// <summary>Round specks of colour that get smaller until they are gone.</summary>
        private static ParticleSystem Specks(string name, Transform parent, int most, float gravity)
        {
            var specks = new GameObject(name).AddComponent<ParticleSystem>();
            specks.transform.SetParent(parent);
            ParticleSystem.MainModule main = specks.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.gravityModifier = gravity;
            main.maxParticles = most;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = specks.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = specks.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = specks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));
            specks.GetComponent<ParticleSystemRenderer>().sharedMaterial = _drop;
            return specks;
        }

        /// <summary>The cloud of colour in which a tagged ninja vanishes.</summary>
        private static ParticleSystem Puff()
        {
            ParticleSystem puff = Specks("Puff", null, 260, -0.12f);
            ParticleSystem.MainModule main = puff.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.42f);
            ParticleSystem.ShapeModule shape = puff.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;
            return puff;
        }

        private static PaintSplats BuildSplats()
        {
            var root = new GameObject("PaintSplats");
            var marks = new UnityEngine.Object[48];
            for (int i = 0; i < marks.Length; i++)
            {
                GameObject mark = GameObject.CreatePrimitive(PrimitiveType.Quad);
                mark.name = "Splat";
                UnityEngine.Object.DestroyImmediate(mark.GetComponent<Collider>());
                mark.transform.SetParent(root.transform);
                var renderer = mark.GetComponent<Renderer>();
                renderer.sharedMaterial = _splats[0];
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                marks[i] = renderer;
            }
            var speaker = new GameObject("Speaker").AddComponent<AudioSource>();
            speaker.transform.SetParent(root.transform);
            speaker.playOnAwake = false;
            speaker.spatialBlend = 1f;
            speaker.minDistance = 3f;
            speaker.maxDistance = 30f;
            speaker.rolloffMode = AudioRolloffMode.Linear;
            speaker.dopplerLevel = 0f;
            speaker.volume = 0.6f;

            var splats = root.AddComponent<PaintSplats>();
            Set(splats, "drops", Specks("Drops", root.transform, 200, 1.2f));
            SetArray(splats, "marks", marks);
            SetArray(splats, "shapes", _splats);
            Set(splats, "speaker", speaker);
            SetArray(splats, "sounds", Clips("Splat", 3));
            return splats;
        }

        // HUD

        private static void BuildHud(PlayerInputState input, PlayerController player, WeaponController weapon,
            PerformanceLog performance, MazeGame maze)
        {
            var canvasObject = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            _overWorld = true;
            GameObject scope = Scope(canvas.transform);

            // The crosshair stays at the true screen centre, outside the safe area.
            RectTransform center = Rect("Crosshair", canvas.transform, Half, Half, Vector2.zero, Vector2.zero);
            var lines = new UnityEngine.Object[4];
            for (int i = 0; i < 4; i++)
                lines[i] = Picture("Line", center, _white, White, Half, Vector2.zero,
                    i < 2 ? new Vector2(6f, 16f) : new Vector2(16f, 6f)).rectTransform;

            RectTransform marker = Rect("HitMarker", center, Half, Half, Vector2.zero, Vector2.zero);
            var markerGroup = marker.gameObject.AddComponent<CanvasGroup>();
            var parts = new UnityEngine.Object[4];
            for (int i = 0; i < 4; i++)
            {
                float angle = 45f + i * 90f;
                Image part = Picture("Tick", marker, null, Color.white, Half,
                    Quaternion.Euler(0f, 0f, angle) * Vector3.right * 26f, new Vector2(16f, 3f));
                part.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                parts[i] = part;
            }

            Image ring = Picture("ReloadRing", center, _ring, Sunny, Half, Vector2.zero, Vector2.one * 96f);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillAmount = 0f;

            RectTransform safe = Rect("SafeArea", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safe.gameObject.AddComponent<ScreenSafeArea>();

            Text score = Label("Score", safe, "", 30, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(800f, 50f));
            Text fps = Label("Fps", safe, "", 28, TextAnchor.UpperRight, Vector2.one, new Vector2(-405f, -72f), new Vector2(110f, 34f));
            Text weaponName = Label("WeaponName", safe, "", 34, TextAnchor.LowerRight, new Vector2(0.5f, 0f), new Vector2(200f, 96f), new Vector2(300f, 40f));
            Text magazine = Label("Magazine", safe, "", 80, TextAnchor.LowerRight, new Vector2(0.5f, 0f), new Vector2(120f, 20f), new Vector2(160f, 84f));
            Text reserve = Label("Reserve", safe, "", 42, TextAnchor.LowerLeft, new Vector2(0.5f, 0f), new Vector2(290f, 26f), new Vector2(150f, 48f));

            Image stick = Picture("Stick", safe, _ring, new Color(1f, 1f, 1f, 0.7f), Vector2.zero, new Vector2(300f, 270f), Vector2.one * 270f);
            Image knob = Picture("Knob", stick.transform, _disc, new Color(1f, 1f, 1f, 0.75f), Half, Vector2.zero, Vector2.one * 110f);

            var corner = new Vector2(1f, 0f);
            var buttons = new List<UnityEngine.Object>
            {
                Button("POP!", safe, TouchControl.Fire, corner, new Vector2(-270f, 280f), 210f, true),
                Button("AIM", safe, TouchControl.Aim, corner, new Vector2(-120f, 470f), 150f, true),
                Button("REFILL", safe, TouchControl.Reload, corner, new Vector2(-480f, 180f), 140f, false),
                Button("HIDE", safe, TouchControl.Crouch, corner, new Vector2(-110f, 110f), 140f, false)
            };

            if (maze != null) BuildMazeHud(maze, canvasObject, safe, player.GetComponent<PlayerHealth>(), weapon,
                player.GetComponentInChildren<Camera>().transform, buttons);

            var controls = canvasObject.AddComponent<TouchControls>();
            Set(controls, "input", input);
            Set(controls, "player", player);
            Set(controls, "weapon", weapon);
            Set(controls, "stickBase", stick.rectTransform);
            Set(controls, "stickKnob", knob.rectTransform);
            SetArray(controls, "buttons", buttons.ToArray());

            _overWorld = false;
            if (maze != null) BuildMenus(maze, weapon, player.GetComponent<PlayerHealth>(), canvasObject, controls);

            var hud = canvasObject.AddComponent<ArenaHud>();
            Set(hud, "weapon", weapon);
            Set(hud, "weaponView", player.GetComponentInChildren<WeaponView>());
            Set(hud, "scope", scope);
            Set(hud, "player", player);
            Set(hud, "performance", performance);
            Set(hud, "weaponName", weaponName);
            Set(hud, "magazine", magazine);
            Set(hud, "reserve", reserve);
            Set(hud, "score", score);
            Set(hud, "fps", fps);
            Set(hud, "reloadRing", ring);
            Set(hud, "hitMarker", markerGroup);
            SetArray(hud, "hitMarkerParts", parts);
            SetArray(hud, "crosshair", lines);
        }

        /// <summary>What the eye sees through a rifle scope: a round picture with fine lines, and darkness around it.</summary>
        private static GameObject Scope(Transform canvas)
        {
            RectTransform root = Rect("Scope", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Sprite tube = Shape("Scope", (x, y) => Mathf.Clamp01((Mathf.Sqrt(x * x + y * y) - 0.9f) * 22f));
            Picture("Tube", root, tube, Color.black, Half, Vector2.zero, Vector2.one * 1084f);
            for (int side = -1; side <= 1; side += 2)
            {
                Picture("Dark", root, null, Color.black, Half, new Vector2(side * 1140f, 0f), new Vector2(1200f, 1200f));
                Picture("Post", root, null, Color.black, Half, new Vector2(side * 310f, 0f), new Vector2(360f, 7f));
                Picture("Post", root, null, Color.black, Half, new Vector2(0f, side * 310f), new Vector2(7f, 360f));
            }
            Picture("Line", root, null, Color.black, Half, Vector2.zero, new Vector2(300f, 2f));
            Picture("Line", root, null, Color.black, Half, Vector2.zero, new Vector2(2f, 300f));
            Picture("Dot", root, _disc, new Color(1f, 0.15f, 0.1f), Half, Vector2.zero, Vector2.one * 8f);
            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        private static readonly Vector2 Half = new Vector2(0.5f, 0.5f);

        private static Color ColorOf(TouchControl control) => control switch
        {
            TouchControl.Fire => Pink,
            TouchControl.Aim => SkyBlue,
            TouchControl.Reload => Tangerine,
            TouchControl.Crouch => Lilac,
            TouchControl.Switch => Aqua,
            TouchControl.Heal => Rgb(88, 190, 80),
            _ => SkyBlue
        };

        private static TouchButton Button(string label, Transform parent, TouchControl control, Vector2 anchor,
            Vector2 position, float size, bool turnsCamera)
        {
            Color color = ColorOf(control);
            color.a = 0.72f;
            Image image = Picture(label, parent, _disc, color, anchor, position, Vector2.one * size);
            Picture("Edge", image.transform, _ring, White, Half, Vector2.zero, Vector2.one * size);
            Label("Label", image.transform, label, size > 200f ? 62 : size > 140f ? 42 : 32, TextAnchor.MiddleCenter, Half, Vector2.zero, Vector2.one * size);
            var button = image.gameObject.AddComponent<TouchButton>();
            Set(button, "control", control);
            Set(button, "image", image);
            Set(button, "turnsCamera", turnsCamera);
            return button;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image Picture(string name, Transform parent, Sprite sprite, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image image = Rect(name, parent, anchor, anchor, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(string name, Transform parent, string content, int size, TextAnchor align,
            Vector2 anchor, Vector2 position, Vector2 box)
        {
            RectTransform rect = Rect(name, parent, anchor, anchor, Vector2.zero, box);
            // Corner text grows inwards from its anchor; centred text stays centred.
            rect.pivot = new Vector2(anchor.x, anchor.y);
            rect.anchoredPosition = position;
            var text = rect.gameObject.AddComponent<Text>();
            text.font = _font;
            text.text = content;
            text.fontSize = size;
            text.alignment = align;
            text.color = _overWorld ? White : Palette.Words;
            if (_overWorld) Edged(text, size > 60 ? 4f : 2.5f);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>A dark line round every letter, so that it can be read over anything.</summary>
        private static void Edged(Graphic text, float width)
        {
            var edge = text.gameObject.AddComponent<Outline>();
            edge.effectColor = Palette.Words;
            edge.effectDistance = Vector2.one * width;
        }

        // Private field wiring. Throws on a typo instead of silently leaving a reference empty.

        private static void Set(UnityEngine.Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = Find(serialized, field);
            switch (value)
            {
                case bool flag: property.boolValue = flag; break;
                case float number: property.floatValue = number; break;
                case int whole: property.intValue = whole; break;
                case string text: property.stringValue = text; break;
                case Color color: property.colorValue = color; break;
                case Vector2 pair: property.vector2Value = pair; break;
                case Vector3 triple: property.vector3Value = triple; break;
                case Enum choice: property.intValue = Convert.ToInt32(choice); break;
                case UnityEngine.Object reference when reference != null:
                    property.objectReferenceValue = reference;
                    if (property.objectReferenceValue == null) throw new Exception($"{target.GetType().Name}.{field}: wrong type");
                    break;
                default: throw new Exception($"{target.GetType().Name}.{field}: missing or unsupported value");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(UnityEngine.Object target, string field, UnityEngine.Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = Find(serialized, field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty element = property.GetArrayElementAtIndex(i);
                element.objectReferenceValue = values[i];
                if (element.objectReferenceValue == null) throw new Exception($"{target.GetType().Name}.{field}[{i}]: wrong type");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty Find(SerializedObject serialized, string field) =>
            serialized.FindProperty(field)
            ?? throw new Exception($"{serialized.targetObject.GetType().Name} has no field '{field}'");
    }
}
