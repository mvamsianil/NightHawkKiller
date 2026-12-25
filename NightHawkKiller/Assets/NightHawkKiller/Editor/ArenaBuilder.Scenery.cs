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
    /// <summary>The places. So far there is one: a sunny garden that looks natural, so that the cartoon ninjas and toys stand out.</summary>
    public static partial class ArenaBuilder
    {
        // The sun drawn on the sky shines from the same side.
        private static readonly Vector2 SunAngles = new Vector2(46f, 32f);

        private static readonly Color Leaf = Rgb(104, 158, 62), LeafLight = Rgb(134, 184, 78), LeafDark = Rgb(78, 128, 50), Shade = new Color(0.76f, 0.8f, 1f), SoftShade = new Color(0.55f, 0.62f, 0.7f);

        /// <summary>With a line around it, for things to pick up and the gate. Without one, for everything that grows or stands there.</summary>
        private static Material _garden, _natural;

        private static void CreateGarden()
        {
            _garden = Toon("GardenPaint", m =>
            {
                m.SetColor("_ShadeColor", Shade);
                m.SetFloat("_OutlineWidth", 0.014f);
            });
            _natural = Toon("GardenNatural", Natural);
        }

        private static void Natural(Material m)
        {
            m.SetFloat("_Soft", 1f);
            m.SetColor("_ShadeColor", SoftShade);
            m.SetFloat("_OutlineWidth", 0f);
            m.SetShaderPassEnabled("SRPDefaultUnlit", false);
        }

        private static Object[] BuildScenery()
        {
            Material hedge = Hedge();
            Object garden = Place(Theme.Garden, "Sunny garden", p =>
            {
                p("wall", hedge);
                p("trim", _natural);
                p("floor", Pattern("Path", 0.4f));
                p("cover", _natural);
                p("coverStyle", CoverStyle.Planter);
                p("lampStyle", LampStyle.None);
                p("leafyWalls", true);
                p("hedge", hedge);
                p("sprigs", Flowers());
                p("lawn", Pattern("Grass", 0.5f, true, "Bed"));
                p("edging", Pattern("Edging", 1f));
                p("tree", Tree());
                p("smallTree", SmallTree());
                Lighting(p, new Color(1f, 0.97f, 0.88f), 1f, SunAngles, Color.white, Color.white, Color.white, new Color(0.75f, 0.92f, 1f), 0f);
                p("skybox", Sky("SunnySky", 0f));
                Lamps(p, Color.white, 0f, 1f);
            }, "StepGrass", "AmbientGarden");
            SetArray(garden, "planters", new Object[] { Planter("PlanterA", Rgb(204, 116, 78), Rgb(218, 134, 94)), Planter("PlanterB", Rgb(222, 214, 196), Rgb(236, 230, 214)), Planter("PlanterC", Rgb(166, 118, 76), Rgb(186, 138, 92)) });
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
            bool repeats = name == "Hedge" || name == "Path" || name == "Grass" || name == "Edging", cutout = name == "Faces" || name == "Flowers" || name == "Heart";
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

        /// <summary>A surface that repeats, measured in tiles per metre.</summary>
        private static Material Pattern(string name, float tilesPerMetre, bool foot = false, string called = null)
        {
            Texture2D picture = KidsArt(name);
            return Toon("Pattern" + (called ?? name), m =>
            {
                m.SetTexture("_BaseMap", picture);
                m.SetTextureScale("_BaseMap", Vector2.one * tilesPerMetre);
                m.SetFloat("_VertexColor", 0f);
                m.SetFloat("_Foot", foot ? 1f : 0f);
                Natural(m);
            });
        }

        /// <summary>Darker near the ground, where little light gets in between the leaves.</summary>
        private static Material Hedge() => Pattern("Hedge", 0.6f, true);

        private static Material Flowers(bool foot = true)
        {
            Texture2D sheet = KidsArt("Flowers");
            return Toon(foot ? "Flowers" : "Meadow", m =>
            {
                m.SetTexture("_BaseMap", sheet);
                m.SetFloat("_VertexColor", 0f);
                Natural(m);
                m.SetFloat("_Foot", foot ? 1f : 0f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cutoff", 0.45f);
                m.SetFloat("_Cull", (float)CullMode.Off);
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

        /// <summary>A bush in a clay, stone or wooden pot, 1.2 m wide and high. The maze covers the bush with leaves.</summary>
        private static Mesh Planter(string name, Color pot, Color rim) => Prop(name, new ToyMesh()
            .Block(pot, new Vector3(0f, 0.3f, 0f), new Vector3(1.08f, 0.62f, 1.08f), 0.05f).Block(rim, new Vector3(0f, 0.6f, 0f), new Vector3(1.2f, 0.13f, 1.2f), 0.035f)
            .Block(Rgb(96, 70, 50), new Vector3(0f, 0.63f, 0f), new Vector3(1.02f, 0.1f, 1.02f), 0.02f).Ball(LeafDark, new Vector3(0f, 0.8f, 0f), new Vector3(0.36f, 0.32f, 0.36f)));

        /// <summary>Small things that lie at the foot of a hedge, out of the way.</summary>
        private static Object[] Ornaments() => new Object[]
        {
            Prop("Stones", new ToyMesh().Ball(Rgb(164, 162, 156), new Vector3(0f, 0.05f, 0f), new Vector3(0.15f, 0.1f, 0.12f)).Ball(Rgb(186, 182, 172), new Vector3(0.17f, 0.03f, 0.04f), new Vector3(0.09f, 0.06f, 0.07f)).Ball(Rgb(150, 148, 144), new Vector3(-0.15f, 0.025f, 0.03f), new Vector3(0.07f, 0.05f, 0.06f)))
        };

        private static readonly Color Bark = Rgb(116, 88, 66);

        /// <summary>The wood of a tree. It stands behind the hedges, so it needs little detail.</summary>
        private static Mesh Tree()
        {
            var m = new ToyMesh(0.1f).Limb(Bark, Vector3.zero, new Vector3(0f, 3.6f, 0f), 0.2f, 0.12f);
            foreach (Vector4 ball in Greenery.Crown) m.Limb(Bark, new Vector3(0f, 2.6f, 0f), ball, 0.09f, 0.05f);
            return Prop("Tree", m);
        }

        /// <summary>The stem and the inside of a small tree that stands in a pot.</summary>
        private static Mesh SmallTree() => Prop("SmallTree", new ToyMesh(0.4f).Limb(Bark, new Vector3(0f, 0.7f, 0f), new Vector3(0.02f, 2.2f, 0f), 0.045f, 0.035f).Ball(LeafDark, new Vector3(0f, 2.4f, 0f), 0.36f));

        /// <summary>A clipped ball of leaves on top of a hedge.</summary>
        private static Mesh Bush(string name, float height) => Prop(name, new ToyMesh().Ball(LeafDark, new Vector3(0f, 0.02f, 0f), new Vector3(0.3f, 0.12f, 0.3f)).Ball(LeafDark, new Vector3(0f, 0.3f * height, 0f), new Vector3(0.3f, 0.3f * height, 0.3f)));

        private static Object[] Butterflies()
        {
            var made = new Object[8];
            Mesh wing = SaveMesh(new ToyMesh().Ball(White, new Vector3(0.075f, 0f, 0.035f), new Vector3(0.075f, 0.006f, 0.06f)).Ball(White, new Vector3(0.055f, 0f, -0.045f), new Vector3(0.052f, 0.006f, 0.045f)).Build(), "PropWing");
            Mesh body = SaveMesh(new ToyMesh().Limb(Navy, new Vector3(0f, 0f, -0.05f), new Vector3(0f, 0f, 0.05f), 0.012f).Build(), "PropButterfly");
            var colors = new[] { Rgb(250, 250, 240), Rgb(250, 214, 90), Rgb(110, 164, 230), Rgb(240, 146, 60) };
            var paints = new Material[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                Color color = colors[i];
                paints[i] = Toon("Wing" + i, m => { Natural(m); m.SetColor("_BaseColor", color); });
            }
            var root = new GameObject("Butterflies");
            for (int i = 0; i < made.Length; i++)
            {
                Transform one = ToyPart("Butterfly", root.transform, body, 0).transform;
                one.GetComponent<Renderer>().sharedMaterial = _natural;
                one.localScale = Vector3.one * 0.7f;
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
