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
    /// <summary>The places. They are made from photographs, so that the cartoon ninjas and toys stand out.</summary>
    public static partial class ArenaBuilder
    {
        // The sun on the photograph of the sky shines from the same side.
        private static readonly Vector2 SunAngles = new Vector2(47f, 32f);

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
            Material hedge = Hedge(), flowers = Flowers(), wild = Plants("Wild"), roofTiles = Pattern("GreyTiles", 0.55f, false, null, Bright(1.35f)), pavement = Pattern("Sidewalk", 0.4f);
            Mesh tree = Tree(), smallTree = SmallTree();
            var pots = new Object[] { Planter("PlanterA", Rgb(204, 116, 78), Rgb(218, 134, 94)), Planter("PlanterB", Rgb(222, 214, 196), Rgb(236, 230, 214)), Planter("PlanterC", Rgb(166, 118, 76), Rgb(186, 138, 92)) };

            Object Make(Theme theme, string title, BuildStyle style, string steps, Color map, Color air, float haze, Material floor, Material plants, Material foliage, Material crown, Object[] walls, Object[] planters, Object[] covers, Object[] ornaments, Object[] goods, Object[] toppers, Action<Action<string, object>> more = null) =>
                Place(theme, title, p =>
                {
                    p("style", style);
                    p("trim", _natural);
                    p("floor", floor);
                    p("plants", plants);
                    p("foliage", foliage);
                    p("crown", crown);
                    p("tree", tree);
                    p("smallTree", smallTree);
                    p("mapColor", map);
                    p("sunAngles", SunAngles);
                    p("hazeColor", air);
                    p("haze", haze);
                    p("skybox", Sky(theme.ToString()));
                    p("butterflies", style == BuildStyle.Hedge || style == BuildStyle.Jungle);
                    more?.Invoke(p);
                }, steps, "Ambient" + theme, ("walls", walls), ("planters", planters), ("covers", covers), ("ornaments", ornaments), ("goods", goods), ("toppers", toppers));

            var none = new Object[0];
            var stones = new Object[] { Stones("Stones", Rgb(164, 162, 156)) };
            return new[]
            {
                Make(Theme.Garden, "Sunny garden", BuildStyle.Hedge, "StepGrass", Rgb(66, 146, 74), Rgb(204, 224, 240), 0.004f, Pattern("Path", 0.4f), flowers, flowers, hedge, new Object[] { hedge }, pots, none, stones, none,
                    new Object[] { Bush("TopperRound", 1f), Bush("TopperFlat", 0.72f) }, p =>
                    {
                        p("lawn", Pattern("Grass", 0.5f, true, "Bed"));
                        p("edging", Pattern("Edging", 1f));
                        p("bedWidth", 0.42f);
                    }),
                Make(Theme.Courtyard, "Chinese courtyard", BuildStyle.Courtyard, "StepStone", Rgb(176, 84, 70), Rgb(214, 226, 238), 0.006f, Pattern("Pavers", 0.4f, false, null, Bright(1.35f)), flowers, wild, hedge,
                    new Object[] { Pattern("CourtyardWall", 0.4f, false, null, Bright(1.15f)), Pattern("CourtyardWall", 0.4f, false, null, Bright(1.15f)), Pattern("GreyBrick", 0.6f, false, "HouseBrick", Bright(1.5f)) },
                    new Object[] { Planter("PlanterStone", Rgb(150, 154, 152), Rgb(174, 178, 174)), Planter("PlanterGlazed", Rgb(58, 108, 132), Rgb(76, 130, 152)) },
                    new Object[] { Chest(), StoneTable() }, CourtyardPots(), new Object[] { PaperLantern() }, none, p =>
                    {
                        p("roof", roofTiles);
                        p("edging", Pattern("GreyBrick", 0.6f, false, null, Bright(1.35f)));
                    }),
                Make(Theme.Market, "Indian market", BuildStyle.Market, "StepStone", Rgb(206, 128, 62), Rgb(242, 228, 204), 0.007f, Pattern("Sandstone", 0.4f, false, null, Bright(1.2f)), flowers, flowers, hedge,
                    new Object[] { Plaster("Ochre", Rgb(238, 200, 136)), Plaster("Rose", Rgb(236, 172, 154)), Plaster("Sky", Rgb(160, 204, 214)), Plaster("Cream", Rgb(246, 228, 190)), Plaster("Mint", Rgb(176, 212, 178)), Plaster("Saffron", Rgb(240, 178, 104)) },
                    none, new Object[] { FruitCrates(), Sacks(), ClothTable(), Cart() }, MarketBaskets(), MarketGoods(), new Object[] { WaterTank() }),
                Make(Theme.Street, "American street", BuildStyle.Street, "StepConcrete", Rgb(128, 122, 124), Rgb(208, 222, 236), 0.005f, Pattern("Asphalt", 0.35f), flowers, flowers, hedge,
                    new Object[] { Pattern("Boards", 0.5f), Pattern("RedBrick", 0.5f), Pattern("Siding", 0.5f, false, "SidingWhite", Rgb(246, 246, 240)), Pattern("Siding", 0.5f, false, "SidingBlue", Rgb(168, 194, 212)), Pattern("Siding", 0.5f, false, "SidingYellow", Rgb(244, 222, 158)), Pattern("Siding", 0.5f, false, "SidingGreen", Rgb(178, 202, 172)) },
                    new Object[] { Planter("PlanterStreet", Rgb(188, 184, 176), Rgb(206, 202, 194)) }, new Object[] { Dumpster(), NewsBoxes(), Parcels() }, StreetThings(), new Object[] { StreetLamp() }, new Object[] { WaterTower() }, p =>
                    {
                        p("roof", Pattern("Shingles", 0.5f));
                        p("lawn", pavement);
                        p("edging", Pattern("Edging", 1f));
                        p("bedWidth", 0.78f);
                    }),
                Make(Theme.Jungle, "Jungle", BuildStyle.Jungle, "StepGrass", Rgb(38, 112, 66), Rgb(190, 216, 192), 0.008f, Pattern("JungleFloor", 0.4f), wild, wild, Pattern("Jungle", 0.55f, true), new Object[] { Pattern("Jungle", 0.55f, true) },
                    none, new Object[] { Logs() }, new Object[] { Stones("StonesMossy", Rgb(118, 132, 96)), Mushrooms() }, none, none, p =>
                    {
                        p("roof", Pattern("Moss", 0.7f));
                        p("lawn", Pattern("Moss", 0.5f, true, "MossBed"));
                        p("bedWidth", 0.5f);
                    }),
                Make(Theme.Mountains, "Mountains", BuildStyle.Rock, "StepStone", Rgb(124, 116, 108), Rgb(196, 214, 234), 0.007f, Pattern("Trail", 0.4f), flowers, wild, hedge, new Object[] { Pattern("Rock", 0.4f) },
                    none, none, new Object[] { Stones("StonesGrey", Rgb(150, 144, 136)), Stones("StonesBrown", Rgb(164, 150, 132)) }, none, none, p =>
                    {
                        p("lawn", Pattern("Grass", 0.5f, true, "Bed"));
                        p("bedWidth", 0.4f);
                    })
            };
        }

        private static Object Place(Theme theme, string title, Action<Action<string, object>> describe, string steps, string ambience, params (string field, Object[] items)[] lists)
        {
            var place = SaveObject<SceneryDefinition>($"{Root}/Data/Scenery{theme}.asset");
            Set(place, "theme", theme);
            Set(place, "title", title);
            describe((field, value) => Set(place, field, value));
            foreach ((string field, Object[] items) in lists) SetArray(place, field, items);
            SetArray(place, "footsteps", Clips(steps, 6));
            Set(place, "ambience", Clip(ambience));
            return place;
        }

        // Surfaces

        /// <summary>The picture on the phone's home screen.</summary>
        public static Texture2D AppIcon() => KidsArt("AppIcon");

        private static Texture2D KidsArt(string name)
        {
            string path = $"{Root}/Art/Kids/{name}.png";
            if (!File.Exists(path)) path = $"{Root}/Art/Kids/{name}.jpg";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter ?? throw new Exception("Missing picture " + name);
            bool cutout = name == "Faces" || name == "Flowers" || name == "Wild" || name == "Heart", splat = name.StartsWith("Splat"), sky = name.StartsWith("Sky") || name.StartsWith("Horizon");
            bool repeats = !cutout && !splat && !sky && name != "AppIcon";
            importer.textureType = name.EndsWith("Relief") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            // The sky must join up at its sides.
            importer.wrapModeU = repeats || sky ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.wrapModeV = repeats ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 4096;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = cutout || splat || sky;
            importer.mipMapsPreserveCoverage = cutout;
            importer.mipmapEnabled = !sky;
            // Forty surfaces in the best quality would double the size of the app, and nobody sees the difference in gravel or plaster.
            importer.textureCompression = repeats ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ;
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>A surface that repeats, measured in tiles per metre. With a second picture that says how rough it is, if there is one.</summary>
        private static Material Pattern(string name, float tilesPerMetre, bool foot = false, string called = null, Color? tint = null)
        {
            Texture2D picture = KidsArt(name), relief = File.Exists($"{Root}/Art/Kids/{name}Relief.jpg") ? KidsArt(name + "Relief") : null;
            return Toon("Pattern" + (called ?? name), m =>
            {
                m.SetTexture("_BaseMap", picture);
                m.SetTextureScale("_BaseMap", Vector2.one * tilesPerMetre);
                m.SetColor("_BaseColor", tint ?? Color.white);
                m.SetTexture("_BumpMap", relief);
                if (relief != null) m.EnableKeyword("_NORMALMAP");
                else m.DisableKeyword("_NORMALMAP");
                m.SetFloat("_VertexColor", 0f);
                m.SetFloat("_Foot", foot ? 1f : 0f);
                Natural(m);
            });
        }

        /// <summary>For photographs that were taken in dull light.</summary>
        private static Color Bright(float times) => new Color(times, times, times);

        private static Material Plaster(string name, Color color) => Pattern("Plaster", 0.4f, false, "Plaster" + name, color);

        /// <summary>Darker near the ground, where little light gets in between the leaves.</summary>
        private static Material Hedge() => Pattern("Hedge", 0.6f, true);

        private static Material Flowers(bool foot = true) => Plants("Flowers", foot);

        /// <summary>A sheet with pictures of plants, cut out.</summary>
        private static Material Plants(string picture, bool foot = true)
        {
            Texture2D sheet = KidsArt(picture);
            return Toon(foot ? picture : "Meadow", m =>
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

        /// <summary>The same sky everywhere, above another horizon.</summary>
        private static Material Sky(string horizon)
        {
            Texture2D sky = KidsArt("Sky"), far = KidsArt("Horizon" + horizon);
            return SaveMaterial("Sky" + horizon, "NightHawkKiller/Sky", m =>
            {
                m.SetTexture("_Sky", sky);
                m.SetTexture("_Horizon", far);
            });
        }

        // Things in the garden. Each is one mesh, and the maze copies them into its own.

        private static Mesh Prop(string name, ToyMesh shape) => SaveMesh(shape.Build(), "Prop" + name);

        /// <summary>A bush in a clay, stone or wooden pot, 1.2 m wide and high. The maze covers the bush with leaves.</summary>
        private static Mesh Planter(string name, Color pot, Color rim) => Prop(name, new ToyMesh()
            .Block(pot, new Vector3(0f, 0.3f, 0f), new Vector3(1.08f, 0.62f, 1.08f), 0.05f).Block(rim, new Vector3(0f, 0.6f, 0f), new Vector3(1.2f, 0.13f, 1.2f), 0.035f)
            .Block(Rgb(96, 70, 50), new Vector3(0f, 0.63f, 0f), new Vector3(1.02f, 0.1f, 1.02f), 0.02f).Ball(LeafDark, new Vector3(0f, 0.8f, 0f), new Vector3(0.36f, 0.32f, 0.36f)));

        /// <summary>Small things that lie at the foot of a wall, out of the way.</summary>
        private static Mesh Stones(string name, Color color) =>
            Prop(name, new ToyMesh(0.5f).Ball(color, new Vector3(0f, 0.05f, 0f), new Vector3(0.15f, 0.1f, 0.12f)).Ball(color * 1.12f, new Vector3(0.17f, 0.03f, 0.04f), new Vector3(0.09f, 0.06f, 0.07f)).Ball(color * 0.92f, new Vector3(-0.15f, 0.025f, 0.03f), new Vector3(0.07f, 0.05f, 0.06f)));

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
