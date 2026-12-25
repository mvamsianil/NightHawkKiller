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
            // The sun shines over the camera's shoulder, and the rainbow stands behind the gate.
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

        /// <summary>A round red gate in a hedge, with a path, flowers and soft hills.</summary>
        private static void BuildMorning(Transform root)
        {
            Transform Put(string name, ToyMesh shape, Vector3 at)
            {
                GameObject part = ToyPart(name, root, SaveMesh(shape.Build(), "Stage" + name), 0);
                part.GetComponent<Renderer>().sharedMaterial = _garden;
                part.transform.localPosition = at;
                return part.transform;
            }

            var land = new ToyMesh().Ball(LeafLight, new Vector3(0f, -6f, 14f), new Vector3(60f, 6f, 40f));
            Color path = Rgb(255, 232, 178), stone = Rgb(244, 212, 150);
            for (int i = 0; i < 11; i++) // Stepping stones to the gate and through it.
                land.Turned(i % 2 == 0 ? path : stone, new Vector3(GateAt.x + 0.3f * Mathf.Sin(i * 1.3f), -0.04f, -1.5f + i * 1.2f), Vector3.up, 0f, 0f, 0f, 0.56f, 0.06f, 0.56f, 0.08f, 0.5f, 0.08f, 0f);
            for (int i = 0; i < 7; i++)
                land.Ball(i % 2 == 0 ? Leaf : LeafDark, new Vector3(-26f + i * 10f, -1.5f, 34f + 3f * (i % 2)), new Vector3(9f, 5.5f + 1.4f * (i % 3), 5f));
            Put("Land", land, Vector3.zero);

            var gate = new ToyMesh();
            Color red = Rgb(255, 96, 88), cap = Rgb(255, 204, 60);
            for (int side = -1; side <= 1; side += 2)
            {
                gate.Limb(red, new Vector3(side * 1.35f, 0.1f, 0f), new Vector3(side * 1.3f, 2.75f, 0f), 0.17f, 0.15f).Band(cap, new Vector3(side * 1.35f, 0.16f, 0f), 0.17f, 0.17f, 0.15f, 0.06f);
                gate.Limb(red, new Vector3(0f, 2.86f, 0f), new Vector3(side * 1.95f, 3.06f, 0f), 0.16f).Limb(cap, new Vector3(0f, 3.04f, 0f), new Vector3(side * 2.05f, 3.26f, 0f), 0.1f);
            }
            gate.Limb(red, new Vector3(-1.6f, 2.35f, 0f), new Vector3(1.6f, 2.35f, 0f), 0.1f).Ball(White, new Vector3(0f, 2.6f, 0.02f), new Vector3(0.26f, 0.26f, 0.13f));
            Blossom(gate, new Vector3(0f, 2.6f, -0.12f), Quaternion.Euler(0f, 180f, 0f), 0.15f, Pink);
            Put("Gate", gate, GateAt);

            var hedge = new ToyMesh();
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 7; i++)
                {
                    float x = side * (2.15f + i * 1.15f);
                    hedge.Ball(i % 2 == 0 ? Leaf : LeafLight, new Vector3(x, 0.55f, 0.1f * (i % 2)), new Vector3(0.78f, 0.78f + 0.08f * (i % 3), 0.55f));
                    for (int k = 0; k < 3; k++) // Exactly on the leaves.
                        Blossom(hedge, new Vector3(x + (k - 1) * 0.36f, 0.55f + 0.26f * ((i + k) % 3 - 0.6f), 0.1f * (i % 2) - 0.02f - 0.55f * Mathf.Sqrt(1f - Square((k - 1) * 0.36f / 0.78f) - Square(0.26f * ((i + k) % 3 - 0.6f) / 0.78f))), Quaternion.Euler(0f, 180f - (k - 1) * 28f, 0f), 0.075f, (i + k) % 3 == 0 ? White : (i + k) % 3 == 1 ? Pink : Sunny);
                }
            Put("Hedge", hedge, GateAt);

            // Flowers and mushrooms along the path.
            Object[] small = Ornaments();
            Vector3[] spots = { new Vector3(0.95f, 0f, 3.6f), new Vector3(4.5f, 0f, 2.9f), new Vector3(0.6f, 0f, 1.9f), new Vector3(4.75f, 0f, 4.3f), new Vector3(1.3f, 0f, 4.4f), new Vector3(3.95f, 0f, 1.35f), new Vector3(5.3f, 0f, 3.5f), new Vector3(-0.6f, 0f, 3.4f), new Vector3(-1.7f, 0f, 2.6f) };
            for (int i = 0; i < spots.Length; i++)
            {
                GameObject thing = ToyPart("Flower", root, (Mesh)small[i % small.Length], 0);
                thing.GetComponent<Renderer>().sharedMaterial = _garden;
                thing.transform.localPosition = spots[i];
                thing.transform.localRotation = Quaternion.Euler(0f, 180f + 20f * (i % 3 - 1), 0f);
                thing.transform.localScale = Vector3.one * 1.1f;
            }
        }

        private static float Square(float x) => x * x;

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
