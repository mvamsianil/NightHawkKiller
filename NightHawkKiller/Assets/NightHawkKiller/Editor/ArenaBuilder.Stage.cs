using System;
using System.Collections.Generic;
using NightHawkKiller.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace NightHawkKiller.Editor
{
    /// <summary>Builds the scene behind the home page: four ninjas before a gate, lit from behind by a red moon.</summary>
    public static partial class ArenaBuilder
    {
        private static readonly Color Moonlight = new Color(1f, 0.36f, 0.2f);

        private static MenuStage BuildStage(Light sun)
        {
            var root = new GameObject("MenuStage");
            root.transform.position = new Vector3(0f, -200f, 0f);

            var camera = new GameObject("MenuCamera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.transform.localPosition = new Vector3(0.4f, 0.95f, -3f);
            camera.transform.localRotation = Quaternion.Euler(-4f, 0f, 0f);
            camera.fieldOfView = 38f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 80f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.03f, 0.055f);

            Transform sky = BuildSky(root.transform, out Transform hawk);
            BuildGate(root.transform);
            Object[] mist =
            {
                Backdrop("Mist", root.transform, Haze("MistFar", "Mist", new Color(0.62f, 0.2f, 0.17f, 0.3f), false, 12), new Vector3(6f, 1.7f, 19f), new Vector2(34f, 5.5f)),
                Backdrop("Mist", root.transform, Haze("MistMiddle", "Mist", new Color(0.42f, 0.2f, 0.24f, 0.26f), false, 14), new Vector3(1f, 0.75f, 7.5f), new Vector2(20f, 2.6f)),
                Backdrop("Mist", root.transform, Haze("MistNear", "Mist", new Color(0.3f, 0.2f, 0.3f, 0.2f), false, 16), new Vector3(2.5f, 0.35f, 2.4f), new Vector2(12f, 1.3f))
            };
            Embers(root.transform);

            // The Elite stands in front; the others flank him.
            Vector3[] places = { new Vector3(0.55f, 0f, 2.9f), new Vector3(2.05f, 0f, 4.4f), new Vector3(3.1f, 0f, 2.2f), new Vector3(1.6f, 0f, 0.9f) };
            float[] turns = { 168f, 186f, 212f, 196f };
            var figures = new Object[_bodies.Length];
            for (int i = 0; i < figures.Length; i++)
            {
                var figure = new GameObject("Figure") { layer = Ninja.Layer };
                figure.transform.SetParent(root.transform, false);
                figure.transform.localPosition = places[i];
                figure.transform.localRotation = Quaternion.Euler(0f, turns[i], 0f);
                figures[i] = BuildFigure(figure, i).rig;
            }

            Object[] lanterns = { PaperLantern(root.transform, new Vector3(-0.35f, 0f, 4.2f)), PaperLantern(root.transform, new Vector3(4.35f, 0f, 3.6f)) };
            // Hot edges from behind on both sides, and just enough pale light from the front to make out the faces.
            StageLight(root.transform, new Vector3(3.75f, 2.4f, 3.3f), Moonlight, 9f, 4.5f);
            StageLight(root.transform, new Vector3(-0.05f, 2.4f, 3.9f), Moonlight, 9f, 4.5f);
            StageLight(root.transform, new Vector3(1.95f, 2.5f, 2f), Moonlight, 5f, 3f);
            StageLight(root.transform, new Vector3(0.1f, 2.1f, -1.9f), new Color(0.86f, 0.84f, 1f), 7f, 7f);

            var stage = root.AddComponent<MenuStage>();
            Set(stage, "view", camera);
            SetArray(stage, "figures", figures);
            SetArray(stage, "outfits", _outfits);
            SetArray(stage, "bodies", _bodies);
            Set(stage, "sun", sun);
            Set(stage, "moonlight", Moonlight);
            Set(stage, "moonIntensity", 3.4f);
            Set(stage, "moonAngles", new Vector2(21f, 194f));
            Set(stage, "skyLight", new Color(0.12f, 0.11f, 0.18f));
            Set(stage, "sideLight", new Color(0.09f, 0.07f, 0.11f));
            Set(stage, "groundLight", new Color(0.05f, 0.025f, 0.03f));
            Set(stage, "fogColor", new Color(0.13f, 0.045f, 0.06f));
            Set(stage, "fogDensity", 0.024f);
            SetArray(stage, "lanterns", lanterns);
            Set(stage, "hero", ((Component)figures[3]).transform);
            Set(stage, "heroAcross", 0.42f);
            Set(stage, "sky", sky);
            Set(stage, "hawk", hawk);
            SetArray(stage, "mist", mist);
            return stage;
        }

        /// <summary>The moon with its glow, a hawk, and two rows of hills with pagodas. All of it moves with the camera.</summary>
        private static Transform BuildSky(Transform root, out Transform hawk)
        {
            Transform sky = new GameObject("Sky").transform;
            sky.SetParent(root, false);
            sky.localPosition = new Vector3(0f, 0f, 45f);
            Backdrop("Glow", sky, Haze("MoonGlow", "Halo", new Color(1f, 0.24f, 0.11f, 1f), true, 0), new Vector3(0f, 9.6f, 3f), Vector2.one * 46f);
            Backdrop("Moon", sky, Haze("Moon", "Moon", new Color(1.5f, 0.52f, 0.3f), false, 2), new Vector3(0f, 9.6f, 0f), Vector2.one * 19f);
            hawk = Backdrop("Hawk", sky, Haze("Hawk", "Hawk", new Color(0.05f, 0.01f, 0.015f), false, 6), Vector3.zero, Vector2.one);
            Hills("HillsFar", sky, new Color(0.13f, 0.045f, 0.065f), 4, new Vector3(-2f, 4.2f, -2f), new Vector2(64f, 12f));
            Hills("HillsNear", sky, new Color(0.02f, 0.008f, 0.016f), 8, new Vector3(-9.7f, 6.6f, -12f), new Vector2(60f, 15f));
            // The hawk flies along a path of its own, measured from here.
            Transform perch = new GameObject("HawkPath").transform;
            perch.SetParent(sky, false);
            perch.localPosition = new Vector3(0f, 8f, -3f);
            hawk.SetParent(perch, false);
            hawk.localPosition = Vector3.zero;
            return sky;
        }

        /// <summary>A strip of hills, and its mirror image to the left so that the seam never shows.</summary>
        private static void Hills(string name, Transform sky, Color color, int order, Vector3 position, Vector2 size)
        {
            Material material = Haze(name, name, color, false, order);
            Backdrop(name, sky, material, position, size);
            Backdrop(name, sky, material, position + Vector3.left * size.x, new Vector2(-size.x, size.y));
        }

        /// <summary>A torii gate of two posts and two beams, on a cobbled yard.</summary>
        private static void BuildGate(Transform root)
        {
            Material cobbles = SaveMaterial("StageFloor", "Universal Render Pipeline/Lit", m =>
            {
                m.SetTexture("_BaseMap", Art("StoneFloor_Color", TextureImporterType.Default));
                m.SetTexture("_BumpMap", Art("StoneFloor_Normal", TextureImporterType.NormalMap));
                m.EnableKeyword("_NORMALMAP");
                m.SetColor("_BaseColor", new Color(0.34f, 0.32f, 0.36f));
                m.SetFloat("_Smoothness", 0.62f); // Wet, so the moon shines in it.
                Matt(m);
            });
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(-20f, 0f, -4f), new Vector3(-20f, 0f, 36f), new Vector3(24f, 0f, 36f), new Vector3(24f, 0f, -4f) },
                uv = new[] { new Vector2(-8f, -1.6f), new Vector2(-8f, 14.4f), new Vector2(9.6f, 14.4f), new Vector2(9.6f, -1.6f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            var floor = new GameObject("Yard", typeof(MeshFilter), typeof(MeshRenderer));
            floor.transform.SetParent(root, false);
            floor.GetComponent<MeshFilter>().sharedMesh = SaveMesh(mesh, "StageFloor");
            floor.GetComponent<MeshRenderer>().sharedMaterial = cobbles;

            Material lacquer = Lit("Lacquer", new Color(0.42f, 0.05f, 0.03f), 0.3f), black = Lit("GateBlack", new Color(0.03f, 0.028f, 0.032f), 0.3f);
            Matt(lacquer);
            Matt(black);
            Transform gate = new GameObject("Gate").transform;
            gate.SetParent(root, false);
            gate.localPosition = new Vector3(3.6f, 0f, 9f);
            const float half = 2.75f;
            for (int side = -1; side <= 1; side += 2)
            {
                Plain("Post", gate, new Vector3(side * half, 2.35f, 0f), new Vector3(0.36f, 4.7f, 0.36f), lacquer, side * 2f);
                Plain("Foot", gate, new Vector3(side * (half + 0.08f), 0.22f, 0f), new Vector3(0.56f, 0.44f, 0.56f), black);
                // The top beam rises towards its ends.
                Plain("Wing", gate, new Vector3(side * 2.95f, 5.09f, 0f), new Vector3(1.9f, 0.32f, 0.5f), lacquer, side * 7f);
                Plain("WingCap", gate, new Vector3(side * 2.98f, 5.31f, 0f), new Vector3(2.1f, 0.13f, 0.62f), black, side * 7f);
            }
            Plain("Beam", gate, new Vector3(0f, 4.98f, 0f), new Vector3(4.1f, 0.32f, 0.5f), lacquer);
            Plain("BeamCap", gate, new Vector3(0f, 5.2f, 0f), new Vector3(4.1f, 0.13f, 0.62f), black);
            Plain("Tie", gate, new Vector3(0f, 3.95f, 0f), new Vector3(6.7f, 0.28f, 0.26f), lacquer);
            Plain("Tablet", gate, new Vector3(0f, 4.46f, 0f), new Vector3(0.42f, 0.76f, 0.2f), black);
        }

        /// <summary>Without the grey reflection of an empty sky that every surface gets by default.</summary>
        private static void Matt(Material m)
        {
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        }

        private static void Plain(string name, Transform parent, Vector3 position, Vector3 size, Material material, float roll = 0f)
        {
            GameObject part = Box(name, parent, position, size, material, false);
            part.transform.localRotation = Quaternion.Euler(0f, 0f, roll);
            Object.DestroyImmediate(part.GetComponent<Collider>());
        }

        /// <summary>A lit paper lantern on a wooden post.</summary>
        private static Light PaperLantern(Transform root, Vector3 position)
        {
            Transform lantern = new GameObject("PaperLantern").transform;
            lantern.SetParent(root, false);
            lantern.localPosition = position;
            Material paper = Unlit("LanternPaper", new Color(1f, 0.56f, 0.24f) * 1.25f, null);
            Plain("Post", lantern, new Vector3(0f, 0.6f, 0f), new Vector3(0.09f, 1.2f, 0.09f), _wood);
            Plain("Paper", lantern, new Vector3(0f, 1.42f, 0f), new Vector3(0.26f, 0.38f, 0.26f), paper);
            Plain("Roof", lantern, new Vector3(0f, 1.65f, 0f), new Vector3(0.44f, 0.06f, 0.44f), _metal);
            Plain("Base", lantern, new Vector3(0f, 1.2f, 0f), new Vector3(0.34f, 0.05f, 0.34f), _metal);
            for (int corner = 0; corner < 4; corner++)
                Plain("Frame", lantern, new Vector3(corner % 2 == 0 ? 0.14f : -0.14f, 1.42f, corner < 2 ? 0.14f : -0.14f), new Vector3(0.025f, 0.42f, 0.025f), _metal);
            Backdrop("Glow", lantern, Haze("LanternGlow", "Halo", new Color(1f, 0.5f, 0.2f, 0.5f), true, 13), new Vector3(0f, 1.42f, -0.2f), Vector2.one * 1.9f);
            return StageLight(lantern, new Vector3(0f, 1.42f, -0.3f), new Color(1f, 0.55f, 0.25f), 4.5f, 5f);
        }

        private static Light StageLight(Transform parent, Vector3 position, Color color, float intensity, float range)
        {
            var light = new GameObject("StageLight").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.range = range;
            light.color = color;
            light.intensity = intensity;
            return light;
        }

        private static void Embers(Transform root)
        {
            Material material = SaveMaterial("Ember", "Universal Render Pipeline/Particles/Unlit", m =>
            {
                m.SetTexture("_BaseMap", MenuTexture("Halo"));
                m.SetColor("_BaseColor", new Color(1f, 0.5f, 0.2f));
                SeeThrough(m, true, 18);
            });
            var embers = new GameObject("Embers").AddComponent<ParticleSystem>();
            embers.transform.SetParent(root, false);
            embers.transform.localPosition = new Vector3(1.5f, -0.1f, 2f);
            ParticleSystem.MainModule main = embers.main;
            main.useUnscaledTime = true; // The game's own clock stands still behind the menu.
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.065f);
            main.maxParticles = 90;
            ParticleSystem.EmissionModule emission = embers.emission;
            emission.rateOverTime = 9f;
            ParticleSystem.ShapeModule shape = embers.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(9f, 0.2f, 6f);
            ParticleSystem.VelocityOverLifetimeModule drift = embers.velocityOverLifetime;
            drift.enabled = true;
            drift.x = new ParticleSystem.MinMaxCurve(-0.35f, -0.05f);
            drift.y = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            drift.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            ParticleSystem.NoiseModule noise = embers.noise;
            noise.enabled = true;
            noise.strength = 0.18f;
            noise.frequency = 0.5f;
            ParticleSystem.SizeOverLifetimeModule size = embers.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.12f, 1f), new Keyframe(0.7f, 0.8f), new Keyframe(1f, 0f)));
            embers.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        }

        // Flat pictures standing in the scene

        private static Transform Backdrop(string name, Transform parent, Material material, Vector3 position, Vector2 size)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = position;
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = quad.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return quad.transform;
        }

        private static Material Haze(string name, string picture, Color color, bool glow, int order) =>
            SaveMaterial("Stage" + name, "Universal Render Pipeline/Unlit", m =>
            {
                m.SetTexture("_BaseMap", MenuTexture(picture));
                m.SetColor("_BaseColor", color);
                SeeThrough(m, glow, order);
            });

        /// <summary>Glowing things add to what is behind them; the rest cover it.</summary>
        private static void SeeThrough(Material m, bool glow, int order)
        {
            var over = (float)(glow ? BlendMode.One : BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", glow ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", over);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", over);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent + order;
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
