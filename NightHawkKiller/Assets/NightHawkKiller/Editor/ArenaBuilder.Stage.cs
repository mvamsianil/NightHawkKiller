using System;
using System.Collections.Generic;
using NightHawkKiller.Gameplay;
using NightHawkKiller.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NightHawkKiller.Editor
{
    /// <summary>Builds the scene behind the home page: a sunny morning at the garden gate, with ninjas peeping out.</summary>
    public static partial class ArenaBuilder
    {
        private static readonly Vector3 GateAt = new Vector3(2.6f, 0f, 5.6f);

        private static MenuStage BuildStage()
        {
            var root = new GameObject("MenuStage");
            // The sun shines over the camera's shoulder, and the hills stand behind the gate.
            root.transform.SetPositionAndRotation(new Vector3(0f, -200f, 0f), Quaternion.Euler(0f, 22f, 0f));

            var camera = new GameObject("MenuCamera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.transform.localPosition = new Vector3(0.4f, 1.15f, -3f);
            camera.transform.localRotation = Quaternion.Euler(-3f, 0f, 0f);
            camera.fieldOfView = 38f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 120f;
            camera.clearFlags = CameraClearFlags.Skybox;

            BuildMorning(root.transform);
            Bubbles(root.transform);

            // Scout and Hunter look round the posts, Ambush stands up behind the hedge, and the Elite waits in front.
            Vector3[] places = { new Vector3(-1.75f, 0f, 0.75f), new Vector3(3.35f, 0.75f, 1f), new Vector3(1.05f, 0f, 1f), new Vector3(-0.35f, 0f, -3f) };
            Vector3[] hidden = { new Vector3(-2.6f, 0f, 0.9f), new Vector3(3.35f, -0.6f, 1f), new Vector3(2f, 0f, 1.1f), new Vector3(-0.35f, 0f, -3f) };
            float[] turns = { 176f, 190f, 196f, 188f };
            var figures = new Object[_bodies.Length];
            var hideouts = new Object[_bodies.Length];
            for (int i = 0; i < figures.Length; i++)
            {
                var figure = new GameObject("Figure") { layer = Ninja.Layer };
                figure.transform.SetParent(root.transform, false);
                figure.transform.localPosition = GateAt + places[i];
                figure.transform.localRotation = Quaternion.Euler(0f, turns[i], 0f);
                figures[i] = BuildFigure(figure, i).rig;
                Transform hideout = new GameObject("Hideout").transform;
                hideout.SetParent(root.transform, false);
                hideout.localPosition = GateAt + hidden[i];
                hideouts[i] = hideout;
            }

            var stage = root.AddComponent<MenuStage>();
            Set(stage, "view", camera);
            SetArray(stage, "figures", figures);
            SetArray(stage, "bodies", _bodies);
            SetArray(stage, "hideouts", hideouts);
            Set(stage, "hero", ((Component)figures[3]).transform);
            Set(stage, "heroAcross", 0.44f);
            return stage;
        }

        /// <summary>A red gate in a hedge, with a path of stone, a lawn and flowers.</summary>
        private static void BuildMorning(Transform root)
        {
            void Put(string name, Mesh shape, Material material, Vector3 at)
            {
                GameObject part = ToyPart(name, root, SaveMesh(shape, "Stage" + name), 0);
                part.GetComponent<Renderer>().sharedMaterial = material;
                part.transform.localPosition = at;
            }

            var lawn = new MeshBatch();
            lawn.Floor(new Vector3(0f, 0f, 40f), 120f);
            Put("Land", lawn.ToMesh("Land", true), Sunlit(Pattern("V5Grass", 0.45f, false, "V5Lawn")), Vector3.zero);
            var path = new MeshBatch();
            for (int i = 0; i < 13; i++) path.Floor(new Vector3(GateAt.x, 0.012f, -5f + i * 2f), 2f);
            Put("Path", path.ToMesh("Path", true), V5Slabs(), Vector3.zero);

            var gate = new ToyMesh();
            Color red = Rgb(214, 74, 56), cap = Rgb(74, 62, 66);
            for (int side = -1; side <= 1; side += 2)
            {
                gate.Limb(red, new Vector3(side * 1.35f, 0.1f, 0f), new Vector3(side * 1.3f, 2.75f, 0f), 0.15f, 0.13f).Band(cap, new Vector3(side * 1.35f, 0.16f, 0f), 0.15f, 0.15f, 0.15f, 0.04f);
                gate.Limb(red, new Vector3(0f, 2.86f, 0f), new Vector3(side * 1.95f, 2.98f, 0f), 0.13f).Limb(cap, new Vector3(0f, 3.02f, 0f), new Vector3(side * 2.05f, 3.17f, 0f), 0.09f);
            }
            gate.Limb(red, new Vector3(-1.6f, 2.35f, 0f), new Vector3(1.6f, 2.35f, 0f), 0.09f);
            Put("Gate", gate.Build(), _natural, GateAt);

            // A low hedge on either side of the gate, and the maze behind it.
            var hedge = new MeshBatch();
            var leaves = new MeshBatch();
            var random = new System.Random(5);
            float Any(float low, float high) => low + (high - low) * (float)random.NextDouble();
            void Row(Vector3 middle, Vector3 size, int tufts)
            {
                hedge.RoundBox(middle, size, 0.17f);
                for (int i = 0; i < tufts; i++)
                {
                    bool top = i % 3 == 0;
                    Vector3 at = middle + new Vector3(Any(-0.5f, 0.5f) * size.x, top ? size.y * 0.5f - 0.1f : Any(-0.4f, 0.4f) * size.y, -size.z * 0.5f - 0.03f);
                    Quaternion turn = Quaternion.Euler(Any(-16f, 16f), Any(-16f, 16f), Any(0f, 360f));
                    float wide = Any(0.42f, 0.6f);
                    leaves.Picture(at, turn * Vector3.right * wide, turn * Vector3.up * wide, Vector3.back, Greenery.Part(random.Next(100) < 18 ? Greenery.Kind.Blooms : Greenery.Kind.Leaves, random.Next(4)));
                }
                // Grass and wild flowers grow at its foot.
                for (int i = 0; i < size.x * 3.2f; i++)
                    Greenery.Tuft(leaves, new Vector3(middle.x + Any(-0.5f, 0.5f) * size.x, 0f, middle.z - size.z * 0.5f - Any(0.05f, 0.35f)), Any(0f, 90f), Any(0.3f, 0.55f), random.Next(100) < 45 ? 1 + random.Next(3) : Greenery.PlainGrass);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Row(new Vector3(side * 6.55f, 0.65f, 0f), new Vector3(9.9f, 1.3f, 0.9f), 58);
                Row(new Vector3(side * 8.2f, 1.6f, 7f), new Vector3(13f, 3.2f, 0.6f), 90);
            }
            Row(new Vector3(0f, 1.6f, 12f), new Vector3(9f, 3.2f, 0.6f), 40);
            // Trees behind the maze.
            var wood = new MeshBatch();
            Mesh tree = Tree();
            var pink = new MeshBatch();
            for (int i = 0; i < 12; i++) Greenery.Tree(leaves, i % 3 == 1 ? pink : hedge, wood, tree, new Vector3(-17f + i * 3.1f + Any(-0.8f, 0.8f), 0f, 15f + Any(0f, 5f)), Any(0f, 360f), Any(1.1f, 1.6f), true, Any, i % 3 == 1 ? 2 : 0);
            Put("Blossom", pink.ToMesh("Blossom", true), V5Crown("Blossom"), GateAt);
            Put("Trees", wood.ToMesh("Trees", true), _natural, GateAt);
            Put("Hedge", hedge.ToMesh("Hedge", true), V5Hedge(), GateAt);
            Put("Leaves", leaves.ToMesh("Leaves", true), V5Flowers(), GateAt);

            // Wild flowers and grass on both sides of the path.
            var meadow = new MeshBatch();
            for (int i = 0; i < 90; i++)
            {
                float along = Any(-1f, 6.5f), side = i % 2 == 0 ? 1f : -1f;
                Greenery.Tuft(meadow, new Vector3(GateAt.x + side * (1.12f + Mathf.Pow(Any(0f, 1f), 2f) * 2.6f), 0f, along), Any(0f, 90f), Any(0.22f, 0.44f), i % 5 < 2 ? 1 + i / 5 % 3 : Greenery.PlainGrass);
            }
            Put("Meadow", meadow.ToMesh("Meadow", true), V5Flowers(false), Vector3.zero);
        }

        /// <summary>Colour balls that float up like bubbles.</summary>
        private static void Bubbles(Transform root)
        {
            ParticleSystem bubbles = Specks("Bubbles", root, 40, 0f);
            bubbles.transform.localPosition = new Vector3(1.8f, 0.2f, 4f);
            bubbles.transform.localRotation = Quaternion.identity;
            ParticleSystem.MainModule main = bubbles.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.useUnscaledTime = true; // The game's own clock stands still behind the menu.
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            var keys = new GradientColorKey[PopColors.Rainbow.Length];
            for (int i = 0; i < keys.Length; i++) keys[i] = new GradientColorKey(PopColors.Rainbow[i], (i + 1f) / keys.Length);
            var rainbow = new Gradient { mode = GradientMode.Fixed };
            rainbow.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f) });
            main.startColor = new ParticleSystem.MinMaxGradient(rainbow) { mode = ParticleSystemGradientMode.RandomColor };
            ParticleSystem.EmissionModule emission = bubbles.emission;
            emission.enabled = true;
            emission.rateOverTime = 3f;
            ParticleSystem.ShapeModule shape = bubbles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(9f, 0.4f, 5f);
            ParticleSystem.VelocityOverLifetimeModule drift = bubbles.velocityOverLifetime;
            drift.enabled = true;
            drift.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            drift.y = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            drift.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        }

        // Pictures made by tools/build_menu_art.py

        private static readonly HashSet<string> Prepared = new HashSet<string>();

        private static string MenuPicture(string name)
        {
            string path = $"{Root}/Art/Menu/{name}.png";
            if (!Prepared.Add(name)) return path;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter ?? throw new Exception("Missing picture " + name);
            bool small = name.StartsWith("Icon") || name.StartsWith("Panel") || name.StartsWith("Fade") || name.StartsWith("Pips");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = name.StartsWith("Panel") ? Vector4.one * 32f : Vector4.zero;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = !name.StartsWith("Panel");
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = small ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
            return path;
        }

        private static Texture2D MenuTexture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(MenuPicture(name));

        private static Sprite MenuSprite(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(MenuPicture(name)) ?? throw new Exception("Not a sprite: " + name);
    }
}
