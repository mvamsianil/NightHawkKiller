using NightHawkKiller.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NightHawkKiller.Editor
{
    /// <summary>
    /// The garden of version 5: painted leaves and stone in warm light. Its pictures come from tools/build_v5_art.py, and
    /// everything it makes has a name that begins with V5, so the garden of version 4 stays as it was.
    /// </summary>
    public static partial class ArenaBuilder
    {
        private static readonly Color WarmSun = new Color(1.1f, 1.02f, 0.84f), GardenShade = new Color(0.6f, 0.68f, 0.76f);
        private static readonly Color Rock = Rgb(194, 182, 160), RockLight = Rgb(214, 202, 176), RockDark = Rgb(150, 138, 120), Hollow = Rgb(92, 82, 74);
        private static readonly Color Plank = Rgb(184, 128, 72), PlankLight = Rgb(206, 150, 88), PlankDark = Rgb(120, 78, 46), Iron = Rgb(94, 88, 96), Brass = Rgb(226, 168, 62), Gold = Rgb(255, 196, 60);
        private static readonly Color V5Leaf = Rgb(104, 152, 44);

        /// <summary>The colour shines by itself, however dark it is around it.</summary>
        private static Color Shining(Color color) => new Color(color.r, color.g, color.b, 0f);

        private static readonly Color Flame = Shining(Rgb(255, 206, 104)), Crystal = new Color(0.3f, 0.7f, 1f, 0.45f), CrystalPale = new Color(0.68f, 0.9f, 1f, 0.4f), Water = Shining(Rgb(150, 214, 246)), Portal = Shining(Rgb(150, 84, 240)), PortalPale = Shining(Rgb(206, 158, 255));

        private static Material Sunlit(Material m, float top = 0f)
        {
            m.SetColor("_SunColor", WarmSun);
            m.SetColor("_ShadeColor", GardenShade);
            m.SetFloat("_TopLight", top);
            UnityEditor.EditorUtility.SetDirty(m);
            return m;
        }

        private static Material V5Hedge() => Sunlit(Pattern("V5Hedge", 0.8f, true, null, Rgb(236, 240, 226)), 0.16f);

        private static Material V5Flowers(bool foot = true) => Sunlit(Plants("V5Flowers", foot), 0.12f);

        private static Material V5Slabs() => Sunlit(Pattern("V5Slabs", 0.4f));

        private static Object V5Garden()
        {
            Material hedge = V5Hedge(), flowers = V5Flowers();
            Material stone = Sunlit(Pattern("V5Blocks", 0.5f, true)), paint = Sunlit(Toon("V5Paint", m => { Natural(m); m.SetFloat("_Glow", 1f); }));
            return Place(NightHawkKiller.Core.Theme.Garden, "Sunny garden", p =>
                {
                    p("style", BuildStyle.Hedge);
                    p("trim", paint);
                    p("floor", V5Slabs());
                    p("plants", flowers);
                    p("foliage", flowers);
                    p("crown", hedge);
                    p("tree", Tree());
                    p("smallTree", SmallTree());
                    p("mapColor", Rgb(66, 146, 74));
                    p("sunAngles", SunAngles);
                    p("hazeColor", Rgb(222, 230, 226));
                    p("haze", 0.004f);
                    p("skybox", Sky("V5Garden"));
                    p("butterflies", true);
                    p("lawn", Sunlit(Pattern("V5Grass", 0.6f, true)));
                    p("edging", Sunlit(Pattern("V5Edging", 1f)));
                    p("bedWidth", 0.42f);
                    p("stone", stone);
                    p("panels", Sunlit(Pattern("V5Panels", 1f)));
                    p("glow", SaveMaterial("V5Glow", "NightHawkKiller/Glow", _ => { }));
                }, "StepStone", "AmbientGarden",
                ("walls", new Object[] { hedge }),
                ("planters", new Object[] { V5Planter("Stone", Rock, RockLight), V5Planter("Wood", Plank, PlankDark) }),
                ("covers", new Object[] { V5Crates(), V5Barrels(), V5Logs(), V5Pedestal() }),
                ("ornaments", new Object[] { V5Stones(), V5Crystals(), V5Statue(), V5Bucket() }),
                ("goods", new Object[0]),
                ("toppers", new Object[] { Prop("V5TopperRound", new ToyMesh(0.2f).Ball(V5Leaf, V(0f, 0.3f, 0f), 0.3f)) }),
                ("fixtures", new Object[] { V5WallLamp(), V5Niche(), V5Fountain() }),
                ("caps", new Object[] { V5Lamp(), V5StoneBall(), V5CapCrystal() }),
                ("landmarks", new Object[] { V5Key(), V5StoneNinja(), V5Gate() }));
        }

        // Things to hide behind. They fill a box 1.2 m wide and high.

        private static ToyMesh V5Crate(ToyMesh m, Vector3 middle, float size, float turn)
        {
            Quaternion q = Quaternion.Euler(0f, turn, 0f);
            float h = size * 0.5f, bar = size * 0.15f;
            m.Block(Plank, middle, Vector3.one * (size * 0.95f), 0.01f, q);
            for (int side = 0; side < 4; side++)
            {
                Quaternion face = q * Quaternion.Euler(0f, side * 90f, 0f);
                for (int i = -1; i <= 1; i++) m.Block(i == 0 ? PlankLight : Plank, middle + face * V(i * size * 0.235f, 0f, h * 0.955f), V(size * 0.22f, size * 0.72f, 0.012f), 0.004f, face);
                for (int end = -1; end <= 1; end += 2)
                {
                    m.Block(PlankDark, middle + face * V(0f, end * (h - bar * 0.5f), h - 0.012f), V(size, bar, 0.05f), 0.01f, face);
                    m.Block(PlankDark, middle + face * V(end * (h - bar * 0.5f), 0f, h - 0.018f), V(bar, size * 0.94f, 0.045f), 0.01f, face);
                    foreach (int top in new[] { -1, 1 }) m.Block(Iron, middle + face * V(end * (h - bar * 0.5f), top * (h - bar * 0.5f), h + 0.014f), V(0.05f, 0.05f, 0.02f), 0.005f, face);
                }
                m.Block(PlankDark, middle + face * V(0f, 0f, h * 0.965f), V(bar * 0.8f, size * 0.92f, 0.03f), 0.01f, face * Quaternion.Euler(0f, 0f, 40f));
            }
            for (int i = -1; i <= 1; i++) m.Block(i == 0 ? PlankLight : Plank, middle + q * V(i * size * 0.26f, h * 0.97f, 0f), V(size * 0.25f, 0.03f, size * 0.96f), 0.01f, q);
            return m;
        }

        private static Mesh V5Crates() => Prop("V5Crates", V5Crate(new ToyMesh(0.25f), V(0f, 0.6f, 0f), 1.18f, 0f));

        private static ToyMesh V5Barrel(ToyMesh m, Vector3 foot, float radius, float height, Color wood)
        {
            m.Smooth(wood, foot, Vector3.one, Quaternion.identity, 0f, radius * 0.84f, height * 0.25f, radius * 0.97f, height * 0.5f, radius, height * 0.75f, radius * 0.97f, height, radius * 0.84f);
            m.Turned(PlankDark, foot + Vector3.up * (height - 0.03f), Vector3.up, 0f, radius * 0.86f, 0.03f, radius * 0.86f, 0.03f, radius * 0.74f, 0.005f, radius * 0.74f, 0.005f, 0f);
            foreach (float at in new[] { 0.16f, 0.84f }) m.Turned(Iron, foot + Vector3.up * (height * at - 0.04f), Vector3.up, 0f, radius * 0.94f, 0f, radius * 0.985f, 0.08f, radius * 0.985f, 0.08f, radius * 0.9f);
            return m;
        }

        private static Mesh V5Barrels()
        {
            var m = new ToyMesh(0.12f);
            for (int i = 0; i < 4; i++) V5Barrel(m, V(i % 2 == 0 ? -0.3f : 0.3f, 0f, i < 2 ? -0.3f : 0.3f), 0.31f, i == 2 ? 1.12f : 1.2f, i % 3 == 0 ? Plank : PlankLight);
            return Prop("V5Barrels", m);
        }

        private static Mesh V5Logs()
        {
            Color bark = Rgb(138, 98, 62), cut = Rgb(226, 184, 120);
            var m = new ToyMesh(0.12f);
            for (int layer = 0; layer < 3; layer++)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 at = V(0f, 0.2f + layer * 0.4f, -0.4f + i * 0.4f);
                    m.Turned(bark * (0.9f + 0.07f * ((i * 2 + layer) % 4)), at + Vector3.left * 0.59f, Vector3.right, 0f, 0.15f, 0.02f, 0.205f, 1.16f, 0.205f, 1.18f, 0.15f);
                    for (int end = -1; end <= 1; end += 2)
                        m.Turned(cut, at + Vector3.right * (end * 0.585f), Vector3.right * end, 0f, 0.165f, 0.012f, 0.165f, 0.012f, 0f).Turned(cut * 0.82f, at + Vector3.right * (end * 0.594f), Vector3.right * end, 0f, 0.09f, 0.008f, 0.09f, 0.008f, 0.06f);
                }
            foreach (float x in new[] { -0.32f, 0.32f }) // Ropes.
                m.Block(Rgb(214, 180, 118), V(x, 0.6f, 0.605f), V(0.07f, 1.16f, 0.03f), 0.01f).Block(Rgb(214, 180, 118), V(x, 0.6f, -0.605f), V(0.07f, 1.16f, 0.03f), 0.01f).Block(Rgb(214, 180, 118), V(x, 1.2f, 0f), V(0.07f, 0.03f, 1.2f), 0.01f);
            return Prop("V5Logs", m);
        }

        /// <summary>A crystal with flat sides and a point.</summary>
        private static ToyMesh V5Gem(ToyMesh m, Vector3 foot, Vector3 way, float size, bool pale)
        {
            way.Normalize();
            Quaternion q = Quaternion.FromToRotation(Vector3.up, way);
            Color color = pale ? CrystalPale : Crystal;
            m.Block(color, foot + way * (size * 0.4f), V(size * 0.3f, size * 0.8f, size * 0.3f), 0.01f, q);
            return m.Turned(CrystalPale, foot + way * (size * 0.78f), way, 0f, size * 0.2f, size * 0.24f, 0f);
        }

        private static Mesh V5Pedestal()
        {
            var m = new ToyMesh(0.3f).Block(RockDark, V(0f, 0.09f, 0f), V(1.2f, 0.18f, 1.2f), 0.03f).Block(Rock, V(0f, 0.52f, 0f), V(1.08f, 0.72f, 1.08f), 0.02f).Block(RockLight, V(0f, 0.92f, 0f), V(1.2f, 0.16f, 1.2f), 0.03f);
            for (int side = 0; side < 4; side++) // A field in every side, with a round sign.
            {
                Quaternion q = Quaternion.Euler(0f, side * 90f, 0f);
                m.Block(RockDark, q * V(0f, 0.52f, 0.54f), V(0.76f, 0.5f, 0.02f), 0.005f, q).Turned(Brass, q * V(0f, 0.52f, 0.545f), q * Vector3.forward, 0f, 0.17f, 0.025f, 0.17f, 0.025f, 0.1f, 0.01f, 0.1f, 0.01f, 0f);
            }
            for (int i = 0; i < 7; i++) V5Gem(m, Quaternion.Euler(0f, i * 60f, 0f) * V(0f, 0.95f, i == 6 ? 0f : 0.3f), Quaternion.Euler(0f, i * 60f, 0f) * V(0f, 1f, i == 6 ? 0f : 0.35f), i == 6 ? 0.34f : 0.2f + 0.03f * (i % 3), i % 2 == 0);
            return Prop("V5Pedestal", m);
        }

        /// <summary>The maze puts leaves on the bush in it.</summary>
        private static Mesh V5Planter(string name, Color pot, Color rim) => Prop("V5Planter" + name, new ToyMesh(0.3f)
            .Block(pot, V(0f, 0.3f, 0f), V(1.08f, 0.6f, 1.08f), 0.02f).Block(rim, V(0f, 0.05f, 0f), V(1.16f, 0.1f, 1.16f), 0.02f).Block(rim, V(0f, 0.6f, 0f), V(1.2f, 0.14f, 1.2f), 0.02f)
            .Block(Rgb(110, 80, 54), V(0f, 0.65f, 0f), V(1.02f, 0.08f, 1.02f), 0.02f).Ball(V5Leaf, V(0f, 0.8f, 0f), V(0.36f, 0.32f, 0.36f)));

        // Small things in the bed at the foot of a wall

        private static Mesh V5Stones() => Prop("V5Stones", new ToyMesh(0.1f).Ball(Rock, V(0f, 0.05f, 0f), V(0.15f, 0.1f, 0.12f)).Ball(RockLight, V(0.17f, 0.03f, 0.04f), V(0.09f, 0.06f, 0.07f)).Ball(RockDark, V(-0.15f, 0.025f, 0.03f), V(0.07f, 0.05f, 0.06f)));

        private static Mesh V5Crystals()
        {
            ToyMesh m = V5Gem(V5Gem(V5Gem(new ToyMesh(0.3f), V(0f, 0f, 0f), V(0.05f, 1f, 0f), 0.42f, false), V(-0.1f, 0f, 0.03f), V(-0.5f, 1f, 0.1f), 0.28f, true), V(0.12f, 0f, 0.02f), V(0.55f, 1f, 0f), 0.24f, true);
            return Prop("V5Crystals", m.Ball(Rock, V(0.02f, 0f, 0f), V(0.22f, 0.07f, 0.15f)));
        }

        /// <summary>A small ninja of stone that waves.</summary>
        private static Mesh V5Statue()
        {
            var m = new ToyMesh(0.16f).Block(RockDark, V(0f, 0.09f, 0f), V(0.34f, 0.18f, 0.3f), 0.02f).Ball(Rock, V(0f, 0.3f, 0f), V(0.13f, 0.15f, 0.11f)).Ball(RockLight, V(0f, 0.52f, 0f), V(0.17f, 0.15f, 0.155f));
            m.Band(Rgb(120, 150, 78), V(0f, 0.6f, 0f), 0.145f, 0.13f, 0.022f, 0.012f).Ball(Hollow, V(0f, 0.52f, 0.125f), V(0.11f, 0.035f, 0.035f));
            foreach (float x in new[] { -0.05f, 0.05f }) m.Ball(RockLight, V(x, 0.522f, 0.155f), 0.016f);
            m.Limb(Rock, V(-0.11f, 0.36f, 0f), V(-0.2f, 0.52f, 0.02f), 0.035f).Limb(Rock, V(0.11f, 0.36f, 0f), V(0.15f, 0.24f, 0.06f), 0.035f);
            return Prop("V5Statue", m);
        }

        private static Mesh V5Bucket()
        {
            ToyMesh m = V5Barrel(new ToyMesh(0.08f), Vector3.zero, 0.15f, 0.27f, Plank).Ball(V5Leaf, V(0f, 0.3f, 0f), V(0.15f, 0.1f, 0.15f));
            for (int i = 0; i < 6; i++) m.Ball(new[] { Rgb(255, 150, 190), Rgb(255, 214, 84), Rgb(255, 250, 238) }[i % 3], Quaternion.Euler(0f, i * 60f, 0f) * V(0f, 0.36f, 0.1f), 0.045f);
            return Prop("V5Bucket", m);
        }

        // On pillars

        private static ToyMesh V5LampAt(ToyMesh m, Vector3 foot, float size)
        {
            Vector3 P(float x, float y, float z) => foot + V(x, y, z) * size;
            m.Block(PlankDark, P(0f, 0.04f, 0f), V(0.42f, 0.08f, 0.42f) * size, 0.01f).Block(Flame, P(0f, 0.3f, 0f), V(0.26f, 0.42f, 0.26f) * size, 0.01f);
            for (int i = 0; i < 4; i++) m.Block(PlankDark, P(i % 2 == 0 ? -0.16f : 0.16f, 0.3f, i < 2 ? -0.16f : 0.16f), V(0.05f, 0.48f, 0.05f) * size, 0.005f);
            m.Turned(PlankDark, P(0f, 0.53f, 0f), Vector3.up, 0f, 0f, 0f, 0.32f * size, 0.04f * size, 0.32f * size, 0.24f * size, 0.05f * size, 0.24f * size, 0f);
            return m.Ball(Brass, P(0f, 0.8f, 0f), 0.05f * size);
        }

        private static Mesh V5Lamp() => Prop("V5Lamp", V5LampAt(new ToyMesh(0.35f), Vector3.zero, 1f));

        private static Mesh V5StoneBall() => Prop("V5StoneBall", new ToyMesh(0.35f).Turned(RockDark, Vector3.zero, Vector3.up, 0f, 0.24f, 0.08f, 0.2f, 0.12f, 0.12f).Ball(RockLight, V(0f, 0.34f, 0f), 0.26f));

        private static Mesh V5CapCrystal()
        {
            var m = new ToyMesh(0.35f).Turned(RockDark, Vector3.zero, Vector3.up, 0f, 0.26f, 0.1f, 0.22f, 0.1f, 0f);
            for (int i = 0; i < 4; i++) V5Gem(m, V(0f, 0.08f, 0f), i == 3 ? Vector3.up : Quaternion.Euler(0f, i * 120f, 0f) * V(0f, 1f, 0.6f), i == 3 ? 0.6f : 0.36f, i < 3);
            return Prop("V5CapCrystal", m);
        }

        // On walls, which are at z = 0. The front looks along z.

        private static Mesh V5WallLamp()
        {
            var m = new ToyMesh(0.35f).Block(RockLight, V(0f, 2.2f, 0.03f), V(0.34f, 0.6f, 0.06f), 0.01f).Limb(Iron, V(0f, 2.42f, 0.04f), V(0f, 2.46f, 0.28f), 0.022f).Limb(Iron, V(0f, 2.24f, 0.05f), V(0f, 2.43f, 0.2f), 0.016f);
            return Prop("V5WallLamp", V5LampAt(m, V(0f, 1.78f, 0.28f), 0.72f));
        }

        /// <summary>Stones around a round arch that stands on two posts.</summary>
        private static ToyMesh V5Arch(ToyMesh m, float half, float spring, float wide, float deep, float foot = 0f, float z = 0f)
        {
            int posts = Mathf.Max(2, Mathf.RoundToInt((spring - foot) / 0.32f));
            float step = (spring - foot) / posts;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < posts; i++)
                    m.Block(i % 2 == 0 ? Rock : RockLight, V(side * (half + wide * 0.5f), foot + (i + 0.5f) * step, z), V(wide * (i % 2 == 0 ? 1.1f : 0.96f), step * 0.95f, deep), 0.02f);
            const int stones = 9;
            for (int i = 0; i < stones; i++)
            {
                float angle = (i + 0.5f) / stones * 180f;
                Quaternion q = Quaternion.Euler(0f, 0f, angle - 90f);
                bool key = i == stones / 2;
                m.Block(key ? RockLight : i % 2 == 0 ? Rock : RockLight * 0.95f, V(0f, spring, z) + q * V(0f, half + wide * (key ? 0.6f : 0.5f), key ? 0.01f : 0f), V((half + wide) * Mathf.PI / stones * 0.95f, wide * (key ? 1.25f : 1f), deep * (key ? 1.2f : 1f)), 0.02f, q);
            }
            return m;
        }

        /// <summary>Crystals on a shelf in an arch.</summary>
        private static Mesh V5Niche()
        {
            var m = new ToyMesh(0.3f).Block(Hollow, V(0f, 1.27f, 0.01f), V(0.9f, 0.94f, 0.02f), 0.005f).Turned(Hollow, V(0f, 1.7f, 0f), Vector3.forward, 0f, 0.46f, 0.02f, 0.46f, 0.02f, 0f);
            V5Arch(m, 0.42f, 1.7f, 0.2f, 0.14f, 0.78f, 0.06f).Block(RockLight, V(0f, 0.7f, 0.12f), V(1.4f, 0.16f, 0.28f), 0.02f).Block(RockDark, V(-0.42f, 0.55f, 0.08f), V(0.16f, 0.18f, 0.16f), 0.01f).Block(RockDark, V(0.42f, 0.55f, 0.08f), V(0.16f, 0.18f, 0.16f), 0.01f);
            for (int i = 0; i < 5; i++) V5Gem(m, V((i - 2) * 0.13f, 0.77f, 0.12f), V((i - 2) * 0.24f, 1f, 0.05f), i == 2 ? 0.8f : i % 2 == 0 ? 0.36f : 0.54f, i % 2 == 1);
            return Prop("V5Niche", m);
        }

        /// <summary>The friendly face of a stone ninja, from which water runs into a basin.</summary>
        private static Mesh V5Fountain()
        {
            var m = V5Arch(new ToyMesh(0.2f), 0.5f, 1.55f, 0.18f, 0.12f, 0f, 0.05f).Block(RockDark, V(0f, 0.8f, 0.01f), V(1.02f, 1.56f, 0.02f), 0.005f).Turned(RockDark, V(0f, 1.55f, 0f), Vector3.forward, 0f, 0.52f, 0.02f, 0.52f, 0.02f, 0f);
            NinjaFace(m, V(0f, 1.5f, 0.02f), V(0.36f, 0.34f, 0.2f));
            m.Block(Water, V(0f, 0.8f, 0.2f), V(0.16f, 0.78f, 0.03f), 0.01f).Block(CrystalPale, V(0.03f, 0.8f, 0.215f), V(0.03f, 0.76f, 0.02f), 0.005f);
            m.Turned(RockLight, Vector3.forward * 0.12f, Vector3.up, 0f, 0.24f, 0.12f, 0.2f, 0.3f, 0.36f, 0.44f, 0.4f, 0.44f, 0.33f, 0.4f, 0.33f).Turned(Water, V(0f, 0.4f, 0.12f), Vector3.up, 0f, 0.33f, 0.01f, 0.33f, 0.01f, 0f).Ball(CrystalPale, V(0f, 0.41f, 0.2f), V(0.14f, 0.03f, 0.11f));
            return Prop("V5Fountain", m);
        }

        /// <summary>A round head with a hood, a headband, and two large, kind eyes in the opening of the hood.</summary>
        private static void NinjaFace(ToyMesh m, Vector3 at, Vector3 size)
        {
            Vector3 P(float x, float y, float z) => at + Vector3.Scale(V(x, y, z), size);
            Color cloth = Rgb(126, 156, 82);
            m.Ball(Rock, at, size).Ball(Rgb(238, 224, 194), P(0f, -0.02f, 0.5f), Vector3.Scale(size, V(0.8f, 0.36f, 0.6f)));
            m.Band(cloth, P(0f, 0.5f, 0f), size.x * 0.87f, size.z * 0.87f, size.y * 0.1f, size.z * 0.07f);
            m.Turned(Brass, P(0f, 0.5f, 0.9f), Vector3.forward, 0f, size.x * 0.17f, size.z * 0.08f, size.x * 0.17f, size.z * 0.08f, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                m.Ball(Hollow, P(side * 0.27f, 0f, 1.03f), Vector3.Scale(size, V(0.1f, 0.16f, 0.06f)));
                m.Ball(Shining(White), P(side * 0.27f + 0.035f, 0.06f, 1.085f), Vector3.Scale(size, V(0.035f, 0.05f, 0.02f)));
                m.Ball(Rgb(236, 178, 150), P(side * 0.48f, -0.13f, 0.93f), Vector3.Scale(size, V(0.09f, 0.05f, 0.05f))); // Rosy cheeks.
            }
            // The knot of the headband is at one side, and its ends hang down.
            m.Ball(cloth, P(0.92f, 0.46f, -0.12f), Vector3.Scale(size, V(0.1f, 0.12f, 0.12f))).Limb(cloth, P(0.98f, 0.42f, -0.14f), P(1.2f, 0.02f, -0.2f), size.x * 0.05f, size.x * 0.08f).Limb(cloth, P(0.98f, 0.42f, -0.2f), P(1.08f, -0.1f, -0.34f), size.x * 0.05f, size.x * 0.08f);
        }

        // Landmarks. The hedges hide what is below 3.3 m.

        private static Mesh V5Key()
        {
            var m = new ToyMesh(0.25f);
            for (int i = 0; i < 2; i++) // Two squares, one turned, make steps with eight points.
            {
                Quaternion q = Quaternion.Euler(0f, i * 45f, 0f);
                m.Block(Rock, V(0f, 1.6f, 0f), V(2.5f, 3.2f - i * 0.02f, 2.5f), 0.03f, q).Block(RockLight, V(0f, 3.32f + i * 0.01f, 0f), V(2.75f, 0.26f, 2.75f), 0.03f, q);
            }
            m.Turned(Rock, V(0f, 3.4f, 0f), Vector3.up, 0f, 1.05f, 0.3f, 1.05f, 0.3f, 0.86f, 0.62f, 0.86f, 0.62f, 0.98f, 0.78f, 0.98f, 0.78f, 0.7f, 0.72f, 0.7f, 0.72f, 0f);
            m.Turned(Shining(Rgb(255, 232, 150)), V(0f, 4.13f, 0f), Vector3.up, 0f, 0.7f, 0.01f, 0.7f, 0.01f, 0f);
            Color gold = new Color(Gold.r, Gold.g, Gold.b, 0.45f), deep = new Color(0.9f, 0.6f, 0.16f, 0.6f);
            m.Band(gold, V(0f, 6.45f, 0f), 0.42f, 0.42f, 0.1f, 0.1f, Quaternion.Euler(90f, 0f, 0f)).Limb(gold, V(0f, 6f, 0f), V(0f, 4.75f, 0f), 0.11f).Band(deep, V(0f, 5.85f, 0f), 0.12f, 0.12f, 0.06f, 0.05f);
            m.Block(gold, V(0.27f, 4.86f, 0f), V(0.4f, 0.17f, 0.14f), 0.02f).Block(gold, V(0.23f, 5.18f, 0f), V(0.32f, 0.17f, 0.14f), 0.02f);
            return Prop("V5Key", m);
        }

        /// <summary>A great head of stone with a headband and kind eyes, on a rock from which water falls.</summary>
        private static Mesh V5StoneNinja()
        {
            var m = new ToyMesh(0.25f).Ball(RockDark, V(0f, 1.6f, -0.1f), V(1.75f, 2.2f, 1.6f)).Ball(Rock, V(-1f, 2.6f, 0.2f), V(0.8f, 0.9f, 0.8f)).Ball(Rock, V(1.05f, 2.4f, 0f), V(0.75f, 1f, 0.8f));
            NinjaFace(m, V(0f, 5f, 0f), V(1.75f, 1.65f, 1.5f));
            foreach (float x in new[] { -1.5f, 1.55f }) V5LampAt(m.Block(RockDark, V(x, 3.3f, 0.9f), V(0.6f, 0.5f, 0.6f), 0.02f), V(x, 3.55f, 0.9f), 1.1f);
            foreach (Vector3 moss in new[] { V(-0.5f, 6.52f, -0.2f), V(0.7f, 6.38f, 0.1f), V(-1.2f, 5.98f, -0.3f) }) m.Ball(V5Leaf, moss, V(0.55f, 0.14f, 0.45f));
            m.Block(Water, V(0f, 2.3f, 1.42f), V(1f, 2.9f, 0.06f), 0.02f).Block(CrystalPale, V(-0.2f, 2.3f, 1.46f), V(0.12f, 2.85f, 0.04f), 0.01f).Block(CrystalPale, V(0.27f, 2.3f, 1.46f), V(0.08f, 2.85f, 0.04f), 0.01f);
            for (int i = 0; i < 6; i++) m.Ball(V5Leaf * (0.9f + 0.05f * i), V(-1.2f + i * 0.48f, 3.35f + 0.12f * (i % 2), 0.9f - 0.12f * Mathf.Abs(i - 2.5f)), 0.3f); // Bushes at its chin.
            return Prop("V5StoneNinja", m);
        }

        /// <summary>A gate with a round arch and a gable, and violet light in it. It leads nowhere.</summary>
        private static Mesh V5Gate()
        {
            var m = V5Arch(new ToyMesh(0.25f), 0.95f, 4.9f, 0.4f, 0.8f, 3.2f).Block(Rock, V(0f, 1.6f, 0f), V(3.3f, 3.2f, 1.4f), 0.03f).Block(RockLight, V(0f, 3.28f, 0f), V(3.5f, 0.2f, 1.6f), 0.03f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++) m.Block(i % 2 == 0 ? RockLight : Rock, V(side * 1.58f, 3.62f + i * 0.5f, 0f), V(i % 2 == 0 ? 0.5f : 0.44f, 0.48f, 1f), 0.02f);
                Quaternion slant = Quaternion.Euler(0f, 0f, side * -24f);
                m.Block(RockDark, V(side * 0.98f, 6.86f, 0f), V(2.3f, 0.24f, 1.2f), 0.03f, slant).Block(Rock, V(side * 0.75f, 6.6f, 0f), V(1.6f, 0.34f, 0.8f), 0.02f, slant);
                V5LampAt(m, V(side * 1.58f, 3.4f, 0.75f), 0.8f);
            }
            m.Block(Rock, V(0f, 6.5f, 0f), V(2.7f, 0.34f, 0.78f), 0.02f).Block(Rock, V(0f, 6.8f, 0f), V(1.4f, 0.6f, 0.7f), 0.02f);
            m.Block(Portal, V(0f, 4.05f, 0f), V(1.9f, 1.7f, 0.1f), 0.01f).Turned(Portal, V(0f, 4.9f, -0.05f), Vector3.forward, 0f, 0f, 0f, 0.95f, 0.1f, 0.95f, 0.1f, 0f);
            foreach (int face in new[] { -1, 1 })
                for (int i = 0; i < 14; i++) // A swirl.
                {
                    float angle = i * 0.62f, far = 0.12f + i * 0.055f;
                    m.Ball(i % 3 == 0 ? CrystalPale : PortalPale, V(Mathf.Cos(angle) * far, 4.75f + Mathf.Sin(angle) * far, face * 0.06f), V(0.1f, 0.1f, 0.02f) * (1.3f - 0.05f * i));
                }
            return Prop("V5Gate", m);
        }
    }
}
