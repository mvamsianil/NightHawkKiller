using System;
using System.IO;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace NightHawkKiller.Editor
{
    /// <summary>The cartoon places. So far there is one: the sunny garden.</summary>
    public static partial class ArenaBuilder
    {
        // The sun drawn on the sky shines from the same side.
        private static readonly Vector2 SunAngles = new Vector2(46f, 32f);

        private static readonly Color Leaf = Rgb(112, 200, 84), LeafLight = Rgb(158, 226, 104), LeafDark = Rgb(74, 172, 84), Shade = new Color(0.76f, 0.8f, 1f), LeafShade = new Color(0.6f, 0.84f, 0.8f);

        private static Material _garden;

        private static void CreateGarden() => _garden = Toon("GardenPaint", m =>
        {
            m.SetColor("_ShadeColor", Shade);
            m.SetFloat("_OutlineWidth", 0.014f);
        });

        private static Object[] BuildScenery()
        {
            Material hedge = Pattern("Hedge", 0.42f, 0.02f);
            Object garden = Place(Theme.Garden, "Sunny garden", p =>
            {
                p("wall", hedge);
                p("trim", _garden);
                p("floor", Pattern("Path", 0.26f, 0f));
                p("cover", _garden);
                p("coverStyle", CoverStyle.Planter);
                p("lampStyle", LampStyle.None);
                p("leafyWalls", true);
                p("hedge", hedge);
                p("sprigs", Flowers());
                Lighting(p, new Color(1f, 0.97f, 0.88f), 1f, SunAngles, Color.white, Color.white, Color.white, new Color(0.75f, 0.92f, 1f), 0f);
                p("skybox", Sky("SunnySky", 0f));
                Lamps(p, Color.white, 0f, 1f);
            }, "StepGrass", "AmbientGarden");
            SetArray(garden, "planters", new Object[] { Planter("PlanterA", Rgb(255, 128, 110), Sunny), Planter("PlanterB", SkyBlue, White), Planter("PlanterC", Lilac, Pink) });
            SetArray(garden, "ornaments", Ornaments());
            SetArray(garden, "toppers", new Object[] { Bush("TopperRound", 1f), Bush("TopperFlat", 0.72f) });
            return new[] { garden };
        }

        private static Object Place(Theme theme, string title, Action<Action<string, object>> describe, string steps, string ambience)
        {
            var place = SaveObject<SceneryDefinition>($"{Root}/Data/Scenery{theme}.asset");
            Set(place, "theme", theme);
            Set(place, "title", title);
            describe((field, value) => Set(place, field, value));
            SetArray(place, "footsteps", Clips(steps, 6));
            Set(place, "ambience", Clip(ambience));
            return place;
        }

        private static void Lighting(Action<string, object> p, Color sun, float intensity, Vector2 angles, Color sky, Color side, Color ground, Color fog, float density)
        {
            p("sunColor", sun);
            p("sunIntensity", intensity);
            p("sunAngles", angles);
            p("skyLight", sky);
            p("sideLight", side);
            p("groundLight", ground);
            p("fogColor", fog);
            p("fogDensity", density);
        }

        private static void Lamps(Action<string, object> p, Color color, float intensity, float range)
        {
            p("lampColor", color);
            p("lampIntensity", intensity);
            p("lampRange", range);
        }

        // Surfaces

        /// <summary>The picture on the phone's home screen.</summary>
        public static Texture2D AppIcon() => KidsArt("AppIcon");

        private static Texture2D KidsArt(string name)
        {
            string path = $"{Root}/Art/Kids/{name}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter ?? throw new Exception("Missing picture " + name);
            bool repeats = name == "Hedge" || name == "Path", cutout = name == "Faces" || name == "Flowers" || name == "Heart";
            importer.textureType = TextureImporterType.Default;
            // The sky must join up at its sides.
            importer.wrapModeU = repeats || name == "Sky" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.wrapModeV = repeats ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 4096;
            importer.alphaIsTransparency = cutout || name.StartsWith("Splat");
            importer.mipMapsPreserveCoverage = cutout;
            importer.mipmapEnabled = name != "Sky";
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>A painted pattern that repeats, measured in tiles per metre.</summary>
        private static Material Pattern(string name, float tilesPerMetre, float line)
        {
            Texture2D picture = KidsArt(name);
            return Toon("Pattern" + name, m =>
            {
                m.SetTexture("_BaseMap", picture);
                m.SetTextureScale("_BaseMap", Vector2.one * tilesPerMetre);
                m.SetFloat("_VertexColor", 0f);
                m.SetColor("_ShadeColor", name == "Hedge" ? LeafShade : Shade);
                m.SetColor("_OutlineColor", new Color(0.18f, 0.42f, 0.3f));
                m.SetFloat("_OutlineWidth", line);
                m.SetShaderPassEnabled("SRPDefaultUnlit", line > 0f);
            });
        }

        private static Material Flowers()
        {
            Texture2D sheet = KidsArt("Flowers");
            return Toon("Flowers", m =>
            {
                m.SetTexture("_BaseMap", sheet);
                m.SetFloat("_VertexColor", 0f);
                m.SetColor("_ShadeColor", Shade);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cutoff", 0.45f);
                m.SetFloat("_Cull", (float)CullMode.Off);
                m.SetShaderPassEnabled("SRPDefaultUnlit", false);
                m.renderQueue = (int)RenderQueue.AlphaTest;
            });
        }

        private static Material Sky(string name, float turn)
        {
            Texture2D picture = KidsArt("Sky");
            return SaveMaterial(name, "Skybox/Panoramic", m =>
            {
                m.SetTexture("_MainTex", picture);
                m.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 0.5f));
                m.SetFloat("_Exposure", 1f);
                m.SetFloat("_Rotation", turn);
            });
        }

        // Things in the garden. Each is one mesh, and the maze copies them into its own.

        private static Mesh Prop(string name, ToyMesh shape) => SaveMesh(shape.Build(), "Prop" + name);

        /// <summary>A bush in a round-cornered pot, 1.2 m wide and high.</summary>
        private static Mesh Planter(string name, Color pot, Color rim)
        {
            var m = new ToyMesh().Block(pot, new Vector3(0f, 0.3f, 0f), new Vector3(1.08f, 0.62f, 1.08f), 0.14f).Block(rim, new Vector3(0f, 0.6f, 0f), new Vector3(1.2f, 0.17f, 1.2f), 0.08f);
            for (int side = 0; side < 4; side++) // A big dot on every side.
                m.Ball(rim, Quaternion.Euler(0f, side * 90f, 0f) * new Vector3(0f, 0.3f, 0.54f), new Vector3(0.15f, 0.15f, 0.025f), Quaternion.Euler(0f, side * 90f, 0f));
            for (int i = 0; i < 4; i++) m.Ball(i % 2 == 0 ? Leaf : LeafLight, Quaternion.Euler(0f, 45f + i * 90f, 0f) * new Vector3(0f, 0.8f, 0.36f), new Vector3(0.3f, 0.3f, 0.3f));
            m.Ball(Leaf, new Vector3(0f, 0.9f, 0f), new Vector3(0.4f, 0.32f, 0.4f));
            for (int i = 0; i < 6; i++) Blossom(m, Quaternion.Euler(0f, 20f + i * 60f, 0f) * new Vector3(0f, 0.98f + 0.08f * (i % 2), 0.43f), Quaternion.Euler(-38f, 20f + i * 60f, 0f), 0.085f, i % 3 == 0 ? White : i % 3 == 1 ? Pink : Sunny);
            return Prop(name, m);
        }

        /// <summary>A flower head that looks along the z axis of its turn.</summary>
        private static void Blossom(ToyMesh m, Vector3 at, Quaternion turn, float size, Color petals)
        {
            for (int k = 0; k < 5; k++)
                m.Ball(petals, at + turn * Quaternion.Euler(0f, 0f, k * 72f) * new Vector3(0f, size * 0.72f, 0f), new Vector3(size * 0.5f, size * 0.62f, size * 0.24f), turn * Quaternion.Euler(0f, 0f, k * 72f));
            m.Ball(petals == Sunny ? Tangerine : Sunny, at + turn * Vector3.forward * (size * 0.1f), new Vector3(size * 0.42f, size * 0.42f, size * 0.32f), turn);
        }

        /// <summary>Small things that stand at the foot of a hedge, out of the way.</summary>
        private static Object[] Ornaments()
        {
            Mesh Tall(string name, Color petals, float height, float size)
            {
                var m = new ToyMesh().Limb(LeafDark, Vector3.zero, new Vector3(0f, height, 0f), 0.026f);
                for (int side = -1; side <= 1; side += 2) m.Ball(Leaf, new Vector3(side * 0.1f, height * 0.4f, 0f), new Vector3(0.11f, 0.03f, 0.05f), Quaternion.Euler(0f, 0f, side * 28f));
                Blossom(m, new Vector3(0f, height, 0.03f), Quaternion.Euler(-12f, 0f, 0f), size, petals);
                return Prop(name, m);
            }
            Mesh Mushroom(string name, Color cap, float size)
            {
                var m = new ToyMesh().Limb(Cream, Vector3.zero, new Vector3(0f, 0.24f, 0f) * size, 0.09f * size, 0.07f * size)
                    .Turned(cap, new Vector3(0f, 0.22f, 0f) * size, Vector3.up, 0f, 0f, 0f, 0.2f * size, 0.05f * size, 0.22f * size, 0.13f * size, 0.18f * size, 0.19f * size, 0.1f * size, 0.21f * size, 0f);
                for (int i = 0; i < 5; i++)
                    m.Ball(White, Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 0.33f, 0.185f) * size, Vector3.one * (0.036f * size));
                return Prop(name, m.Ball(White, new Vector3(0f, 0.42f, 0f) * size, new Vector3(0.05f, 0.02f, 0.05f) * size));
            }
            var stones = new ToyMesh().Ball(Rgb(196, 206, 230), new Vector3(0f, 0.08f, 0f), new Vector3(0.2f, 0.13f, 0.15f)).Ball(Rgb(222, 228, 244), new Vector3(0.2f, 0.05f, 0.05f), new Vector3(0.12f, 0.08f, 0.1f)).Ball(LeafLight, new Vector3(-0.2f, 0.06f, 0.03f), new Vector3(0.13f, 0.12f, 0.1f));
            return new Object[]
            {
                Tall("FlowerPink", Pink, 0.62f, 0.15f), Tall("FlowerSunny", Sunny, 0.5f, 0.13f), Tall("FlowerWhite", White, 0.42f, 0.12f), Tall("FlowerLilac", Lilac, 0.7f, 0.15f),
                Mushroom("MushroomRed", Rgb(255, 92, 92), 1.15f), Mushroom("MushroomAqua", Aqua, 0.85f), Prop("Stones", stones)
            };
        }

        /// <summary>A clipped ball of leaves on top of a hedge.</summary>
        private static Mesh Bush(string name, float height) => Prop(name, new ToyMesh().Ball(LeafDark, new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.12f, 0.36f)).Ball(LeafLight, new Vector3(0f, 0.36f * height, 0f), new Vector3(0.38f, 0.38f * height, 0.38f)));

        private static Object[] Butterflies()
        {
            var made = new Object[8];
            Mesh wing = SaveMesh(new ToyMesh().Ball(White, new Vector3(0.075f, 0f, 0.035f), new Vector3(0.075f, 0.006f, 0.06f)).Ball(White, new Vector3(0.055f, 0f, -0.045f), new Vector3(0.052f, 0.006f, 0.045f)).Build(), "PropWing");
            Mesh body = SaveMesh(new ToyMesh().Limb(Navy, new Vector3(0f, 0f, -0.05f), new Vector3(0f, 0f, 0.05f), 0.012f).Build(), "PropButterfly");
            var colors = new[] { Pink, Sunny, SkyBlue, Tangerine };
            var paints = new Material[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                Color color = colors[i];
                paints[i] = Toon("Wing" + i, m => { m.SetColor("_BaseColor", color); m.SetFloat("_OutlineWidth", 0.005f); });
            }
            var root = new GameObject("Butterflies");
            for (int i = 0; i < made.Length; i++)
            {
                Transform one = ToyPart("Butterfly", root.transform, body, 0).transform;
                one.GetComponent<Renderer>().sharedMaterial = _garden;
                for (int side = -1; side <= 1; side += 2)
                {
                    GameObject part = ToyPart(side < 0 ? "Left" : "Right", one, wing, 0);
                    part.transform.localScale = new Vector3(side, 1f, 1f);
                    part.GetComponent<Renderer>().sharedMaterial = paints[i % paints.Length];
                }
                made[i] = one;
            }
            var swarm = root.AddComponent<Butterflies>();
            SetArray(swarm, "all", made);
            return new Object[] { swarm };
        }
    }
}
