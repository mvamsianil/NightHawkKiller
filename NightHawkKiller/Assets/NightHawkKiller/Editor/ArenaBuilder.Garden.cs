using NightHawkKiller.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NightHawkKiller.Editor
{
    /// <summary>
    /// The garden of version 5: a flower park with painted leaves and stone in warm light. Its pictures come from tools/build_v5_art.py, and
    /// everything it makes has a name that begins with V5, so the garden of version 4 stays as it was.
    /// </summary>
    public static partial class ArenaBuilder
    {
        private static readonly Color WarmSun = new Color(1.1f, 1.04f, 0.9f), GardenShade = new Color(0.6f, 0.68f, 0.76f);
        private static readonly Color Rock = Rgb(226, 214, 196), RockLight = Rgb(242, 232, 214), RockDark = Rgb(188, 172, 152), Hollow = Rgb(92, 82, 74);
        private static readonly Color Plank = Rgb(214, 134, 62), PlankLight = Rgb(234, 158, 80), Iron = Rgb(58, 56, 66), Brass = Rgb(226, 168, 62);
        private static readonly Color V5Leaf = Rgb(110, 176, 48);
        private static readonly Color RoofRed = Rgb(214, 72, 50), RoofDeep = Rgb(174, 52, 42), Clay = Rgb(206, 112, 70), ClayDark = Rgb(166, 82, 54), Glaze = Rgb(60, 134, 178), GlazeLight = Rgb(120, 190, 216);

        /// <summary>The colour shines by itself, however dark it is around it.</summary>
        private static Color Shining(Color color) => new Color(color.r, color.g, color.b, 0f);

        private static readonly Color Flame = Shining(Rgb(255, 214, 112)), Water = Shining(Rgb(140, 212, 246)), WaterPale = Shining(Rgb(214, 242, 255));

        private static Material Sunlit(Material m, float top = 0f)
        {
            m.SetColor("_SunColor", WarmSun);
            m.SetColor("_ShadeColor", GardenShade);
            m.SetFloat("_TopLight", top);
            UnityEditor.EditorUtility.SetDirty(m);
            return m;
        }

        private static Material V5Hedge() => Sunlit(Pattern("V5ParkHedge", 0.62f, true, null, new Color(1.14f, 1.12f, 0.96f)), 0.2f);

        private static Material V5Flowers(bool foot = true) => Sunlit(Plants("V5ParkFlowers", foot), 0.12f);

        private static Material V5Slabs() => Sunlit(Pattern("V5Paving", 0.4f));

        /// <summary>The inside of the crown of a tree that is not green.</summary>
        private static Material V5Crown(string picture) => Sunlit(Pattern("V5Park" + picture, 0.7f), 0.12f);

        private static Object V5Garden()
        {
            Material hedge = V5Hedge(), flowers = V5Flowers(), paint = Sunlit(Toon("V5Paint", m => { Natural(m); m.SetFloat("_Glow", 1f); }));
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
                    p("hazeColor", Rgb(214, 234, 244));
                    p("haze", 0.003f);
                    p("skybox", Sky("V5Garden", "SkyV5"));
                    p("butterflies", true);
                    p("lawn", Sunlit(Pattern("V5Grass", 0.6f, true)));
                    p("edging", Sunlit(Pattern("V5ParkEdging", 1f)));
                    p("bedWidth", 0.55f);
                    p("stone", Sunlit(Pattern("V5Blocks", 0.5f, true)));
                    p("glow", SaveMaterial("V5Glow", "NightHawkKiller/Glow", _ => { }));
                }, "StepStone", "AmbientGarden",
                ("walls", new Object[] { hedge }),
                ("blossom", new Object[] { V5Crown("Blossom"), V5Crown("Autumn") }),
                ("planters", new Object[] { V5Planter("Stone", Rock, RockLight), V5Planter("Clay", Clay, ClayDark) }),
                ("covers", new Object[] { V5Fountain(), V5WaterPot("Blue", Glaze, GlazeLight), V5Fountain() }),
                ("seats", new Object[] { V5Bench(), V5WaterPot("Clay", Clay, ClayDark), V5WaterPot("Blue", Glaze, GlazeLight) }),
                ("ornaments", new Object[] { V5Stones(), V5FlowerPot("Clay", Clay, ClayDark), V5FlowerPot("Blue", Glaze, GlazeLight), V5SmallWaterPot() }),
                ("goods", new Object[0]),
                ("toppers", new Object[] { Prop("V5TopperRound", new ToyMesh(0.2f).Ball(V5Leaf, V(0f, 0.3f, 0f), 0.3f)) }),
                ("fixtures", new Object[] { V5LampPost(), V5Bird("Blue", Rgb(70, 140, 214), Rgb(255, 214, 140)), V5Bird("Brown", Rgb(112, 86, 70), Rgb(244, 168, 72)) }),
                ("caps", new Object[] { V5Lamp(), V5StoneBall() }),
                ("landmarks", new Object[] { V5GreatFountain(), V5Pavilion(), V5BirdHouse() }));
        }

        // Things to hide behind. They fill a box 1.2 m wide and high. At a wall, their front looks along z.

        /// <summary>Boards of wood between two sides of black iron. The maze puts a clipped hedge behind it.</summary>
        private static Mesh V5Bench()
        {
            var m = new ToyMesh(0.35f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.55f;
                m.Limb(Iron, V(x, 0f, 0.5f), V(x, 0.44f, 0.46f), 0.035f).Limb(Iron, V(x, 0f, -0.14f), V(x, 0.44f, -0.06f), 0.035f).Limb(Iron, V(x, 0.42f, -0.08f), V(x, 1.08f, -0.17f), 0.035f);
                m.Limb(Iron, V(x, 0.42f, -0.06f), V(x, 0.42f, 0.5f), 0.03f).Limb(Iron, V(x, 0.44f, 0.46f), V(x, 0.68f, 0.46f), 0.03f).Limb(Iron, V(x, 0.7f, -0.1f), V(x, 0.7f, 0.5f), 0.04f).Ball(Iron, V(x, 0.69f, 0.51f), 0.055f);
            }
            for (int i = 0; i < 4; i++) m.Block(i % 2 == 0 ? Plank : PlankLight, V(0f, 0.465f, 0.02f + i * 0.15f), V(1.12f, 0.045f, 0.13f), 0.012f);
            for (int i = 0; i < 3; i++) m.Block(i % 2 == 0 ? PlankLight : Plank, V(0f, 0.65f + i * 0.17f, -0.075f - i * 0.023f), V(1.12f, 0.14f, 0.045f), 0.012f, Quaternion.Euler(-8f, 0f, 0f));
            return Prop("V5Bench", m);
        }

        /// <summary>A round pot, full to the brim, with a water lily.</summary>
        private static ToyMesh WaterPot(ToyMesh m, Vector3 foot, float size, Color pot, Color rim)
        {
            Vector3 P(float x, float y, float z) => foot + V(x, y, z) * size;
            m.Smooth(pot, foot, Vector3.one * size, Quaternion.identity, 0f, 0.36f, 0.12f, 0.46f, 0.42f, 0.59f, 0.72f, 0.56f, 0.96f, 0.45f);
            m.Band(rim, P(0f, 0.99f, 0f), 0.47f * size, 0.47f * size, 0.06f * size, 0.055f * size).Band(rim, P(0f, 0.6f, 0f), 0.575f * size, 0.575f * size, 0.03f * size, 0.025f * size);
            m.Turned(Water, P(0f, 0.985f, 0f), Vector3.up, 0f, 0.46f * size, 0.01f * size, 0.46f * size, 0.01f * size, 0f);
            foreach (Vector3 leaf in new[] { V(-0.2f, 1f, 0.12f), V(0.2f, 1f, 0.2f), V(0.12f, 1f, -0.24f) }) m.Turned(V5Leaf, foot + leaf * size, Vector3.up, 0f, 0.13f * size, 0.015f * size, 0.13f * size, 0.015f * size, 0f);
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 6; i++)
                {
                    Quaternion q = Quaternion.Euler(0f, i * 60f + ring * 30f, 0f) * Quaternion.Euler(ring == 0 ? -28f : -58f, 0f, 0f);
                    m.Ball(ring == 0 ? Rgb(255, 156, 196) : Rgb(255, 208, 226), P(0f, 1.03f, 0f) + q * V(0f, 0f, 0.085f) * size, V(0.04f, 0.018f, 0.085f) * size, q);
                }
            return m.Ball(Rgb(255, 214, 72), P(0f, 1.07f, 0f), 0.035f * size);
        }

        private static Mesh V5WaterPot(string name, Color pot, Color rim) => Prop("V5WaterPot" + name, WaterPot(new ToyMesh(0.35f), Vector3.zero, 1f, pot, rim));

        private static ToyMesh Bowl(ToyMesh m, float foot, float stem, float height, float radius)
        {
            float rim = height + radius * 0.3f;
            m.Turned(Rock, V(0f, foot, 0f), Vector3.up, 0f, stem * 1.5f, (height - foot) * 0.18f, stem, (height - foot) * 0.8f, stem * 0.9f, height - foot, stem * 1.6f);
            m.Turned(RockLight, V(0f, height, 0f), Vector3.up, 0f, stem * 1.2f, radius * 0.13f, radius * 0.82f, radius * 0.22f, radius, radius * 0.3f, radius, radius * 0.3f, radius * 0.9f, radius * 0.22f, radius * 0.88f);
            return m.Turned(Water, V(0f, rim - radius * 0.06f, 0f), Vector3.up, 0f, radius * 0.9f, 0.005f, radius * 0.9f, 0.005f, 0f);
        }

        /// <summary>Water that falls in thin sheets from one bowl into the next.</summary>
        private static void Falling(ToyMesh m, float top, float bottom, float radius, int count)
        {
            float tall = top - bottom, wide = radius * 2.6f / count;
            for (int i = 0; i < count; i++)
            {
                Quaternion q = Quaternion.Euler(0f, i * 360f / count, 0f);
                m.Block(i % 2 == 0 ? Water : WaterPale, q * V(0f, (top + bottom) * 0.5f, radius * 1.05f), V(wide, tall, radius * 0.05f), 0.005f, q);
                m.Ball(WaterPale, q * V(0f, bottom, radius * 1.07f), V(wide * 0.9f, wide * 0.3f, wide * 0.7f));
            }
        }

        private static Mesh V5Fountain()
        {
            var m = new ToyMesh(0.4f).Turned(RockDark, Vector3.zero, Vector3.up, 0f, 0.42f, 0.1f, 0.42f, 0.1f, 0.3f);
            Bowl(Bowl(m, 0.08f, 0.2f, 0.34f, 0.6f), 0.4f, 0.08f, 0.8f, 0.32f);
            Falling(m, 0.89f, 0.5f, 0.32f, 8);
            m.Turned(RockLight, V(0f, 0.86f, 0f), Vector3.up, 0f, 0.07f, 0.12f, 0.05f, 0.2f, 0.09f, 0.26f, 0.05f).Ball(RockLight, V(0f, 1.15f, 0f), 0.075f);
            return Prop("V5ParkFountain", m);
        }

        /// <summary>The maze plants flowers in it.</summary>
        private static Mesh V5Planter(string name, Color pot, Color rim)
        {
            var m = new ToyMesh(0.3f).Block(pot, V(0f, 0.3f, 0f), V(1.06f, 0.6f, 1.06f), 0.03f).Block(rim, V(0f, 0.05f, 0f), V(1.14f, 0.1f, 1.14f), 0.02f).Block(rim, V(0f, 0.61f, 0f), V(1.2f, 0.12f, 1.2f), 0.03f).Block(Rgb(110, 80, 54), V(0f, 0.645f, 0f), V(1.02f, 0.07f, 1.02f), 0.02f);
            for (int side = 0; side < 4; side++) // Two grooves in every side.
                foreach (float x in new[] { -0.19f, 0.19f })
                    m.Block(rim, Quaternion.Euler(0f, side * 90f, 0f) * V(x, 0.32f, 0.535f), V(0.03f, 0.38f, 0.012f), 0.004f, Quaternion.Euler(0f, side * 90f, 0f));
            return Prop("V5ParkPlanter" + name, m);
        }

        // Small things in the bed at the foot of a wall

        private static Mesh V5Stones() => Prop("V5Stones", new ToyMesh(0.1f).Ball(Rock, V(0f, 0.05f, 0f), V(0.15f, 0.1f, 0.12f)).Ball(RockLight, V(0.17f, 0.03f, 0.04f), V(0.09f, 0.06f, 0.07f)).Ball(RockDark, V(-0.15f, 0.025f, 0.03f), V(0.07f, 0.05f, 0.06f)));

        private static Mesh V5FlowerPot(string name, Color pot, Color rim)
        {
            var m = new ToyMesh(0.2f).Turned(pot, Vector3.zero, Vector3.up, 0f, 0.1f, 0.24f, 0.15f).Turned(rim, V(0f, 0.22f, 0f), Vector3.up, 0f, 0.15f, 0f, 0.175f, 0.06f, 0.175f, 0.06f, 0f).Ball(V5Leaf, V(0f, 0.33f, 0f), V(0.18f, 0.12f, 0.18f));
            Color[] colors = { Rgb(255, 120, 170), Rgb(255, 214, 66), Rgb(176, 132, 246), Rgb(255, 250, 240) };
            for (int i = 0; i < 9; i++) m.Ball(colors[i % 4], V(0f, 0.32f, 0f) + Quaternion.Euler(i < 6 ? -28f : -65f, i < 6 ? i * 60f : i * 120f, 0f) * V(0f, 0f, 0.18f), V(0.052f, 0.045f, 0.052f));
            return Prop("V5FlowerPot" + name, m);
        }

        private static Mesh V5SmallWaterPot() => Prop("V5SmallWaterPot", WaterPot(new ToyMesh(0.1f), Vector3.zero, 0.33f, Clay, ClayDark));

        // Lamps and birds

        private static ToyMesh V5LampAt(ToyMesh m, Vector3 foot, float size)
        {
            Vector3 P(float x, float y, float z) => foot + V(x, y, z) * size;
            m.Block(Iron, P(0f, 0.03f, 0f), V(0.3f, 0.06f, 0.3f) * size, 0.01f).Turned(Flame, P(0f, 0.06f, 0f), Vector3.up, 0f, 0.12f * size, 0.42f * size, 0.2f * size);
            for (int i = 0; i < 4; i++) m.Limb(Iron, P(i % 2 == 0 ? -0.12f : 0.12f, 0.05f, i < 2 ? -0.12f : 0.12f), P(i % 2 == 0 ? -0.18f : 0.18f, 0.48f, i < 2 ? -0.18f : 0.18f), 0.018f * size);
            m.Block(Iron, P(0f, 0.5f, 0f), V(0.46f, 0.05f, 0.46f) * size, 0.01f).Turned(Iron, P(0f, 0.52f, 0f), Vector3.up, 0f, 0.25f * size, 0.2f * size, 0.06f * size, 0.26f * size, 0.05f * size);
            return m.Ball(Iron, P(0f, 0.81f, 0f), 0.045f * size);
        }

        private static Mesh V5Lamp() => Prop("V5Lamp", V5LampAt(new ToyMesh(0.35f), Vector3.zero, 1f));

        private static Mesh V5LampPost()
        {
            var m = new ToyMesh(0.35f).Turned(Iron, Vector3.zero, Vector3.up, 0f, 0.14f, 0.08f, 0.14f, 0.12f, 0.09f, 0.6f, 0.07f, 0.66f, 0.045f, 3.2f, 0.035f, 3.3f, 0.09f);
            m.Band(Iron, V(0f, 0.68f, 0f), 0.06f, 0.06f, 0.03f, 0.02f).Band(Iron, V(0f, 2.9f, 0f), 0.045f, 0.045f, 0.03f, 0.02f);
            return Prop("V5LampPost", V5LampAt(m, V(0f, 3.3f, 0f), 0.95f));
        }

        private static Mesh V5StoneBall() => Prop("V5StoneBall", new ToyMesh(0.35f).Turned(RockDark, Vector3.zero, Vector3.up, 0f, 0.24f, 0.08f, 0.2f, 0.12f, 0.12f).Ball(RockLight, V(0f, 0.34f, 0f), 0.26f));

        /// <summary>A small bird that sits and looks around.</summary>
        private static Mesh V5Bird(string name, Color back, Color breast)
        {
            var m = new ToyMesh(0.12f).Ball(back, V(0f, 0.14f, 0f), V(0.09f, 0.095f, 0.14f), Quaternion.Euler(-24f, 0f, 0f)).Ball(breast, V(0f, 0.13f, 0.05f), V(0.075f, 0.08f, 0.1f)).Ball(back, V(0f, 0.27f, 0.09f), 0.072f);
            m.Limb(Rgb(250, 176, 50), V(0f, 0.265f, 0.15f), V(0f, 0.255f, 0.215f), 0.02f, 0.004f).Block(back, V(0f, 0.11f, -0.19f), V(0.07f, 0.02f, 0.18f), 0.005f, Quaternion.Euler(-14f, 0f, 0f));
            foreach (float x in new[] { -1f, 1f }) m.Ball(Hollow, V(x * 0.052f, 0.29f, 0.13f), 0.014f).Ball(back * 0.82f, V(x * 0.082f, 0.15f, -0.03f), V(0.02f, 0.06f, 0.11f), Quaternion.Euler(-24f, 0f, 0f));
            return Prop("V5Bird" + name, m);
        }

        // Landmarks. The hedges hide what is below 3.3 m.

        private static Mesh V5GreatFountain()
        {
            var m = new ToyMesh(0.25f).Turned(RockDark, Vector3.zero, Vector3.up, 0f, 1.5f, 0.3f, 1.5f, 0.3f, 1.2f);
            Bowl(Bowl(Bowl(m, 0.2f, 0.6f, 3.1f, 1.7f), 3.3f, 0.26f, 4.7f, 1.05f), 4.9f, 0.15f, 5.75f, 0.55f);
            Falling(m, 5.02f, 3.55f, 1.05f, 10);
            Falling(m, 5.92f, 4.95f, 0.55f, 8);
            m.Turned(RockLight, V(0f, 5.85f, 0f), Vector3.up, 0f, 0.13f, 0.25f, 0.08f, 0.42f, 0.16f, 0.55f, 0.08f).Ball(WaterPale, V(0f, 6.55f, 0f), V(0.13f, 0.24f, 0.13f));
            return Prop("V5GreatFountain", m);
        }

        /// <summary>A round pavilion with a red roof of tiles.</summary>
        private static Mesh V5Pavilion()
        {
            var m = new ToyMesh(0.25f).Turned(Rock, Vector3.zero, Vector3.up, 0f, 1.7f, 3.1f, 1.7f, 3.1f, 1.85f, 3.3f, 1.85f, 3.3f, 0f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 at = Quaternion.Euler(0f, i * 60f + 30f, 0f) * V(0f, 3.3f, 1.5f), next = Quaternion.Euler(0f, i * 60f + 90f, 0f) * V(0f, 3.3f, 1.5f);
                m.Turned(RockLight, at, Vector3.up, 0f, 0.2f, 0.14f, 0.2f, 0.18f, 0.14f, 2f, 0.12f, 2.05f, 0.2f, 2.2f, 0.2f);
                m.Limb(RockLight, at + Vector3.up * 0.62f, next + Vector3.up * 0.62f, 0.06f).Limb(RockLight, (at + next) * 0.5f, (at + next) * 0.5f + Vector3.up * 0.6f, 0.05f);
            }
            m.Turned(RockLight, V(0f, 5.45f, 0f), Vector3.up, 0f, 0f, 0f, 1.75f, 0.2f, 1.75f, 0.2f, 0f);
            float[] wide = { 2.15f, 1.72f, 1.3f, 0.88f, 0.48f, 0.14f };
            for (int i = 0; i + 1 < wide.Length; i++) // Rows of tiles, each over the edge of the one below.
            {
                float foot = 5.6f + i * 0.34f;
                m.Turned(i % 2 == 0 ? RoofRed : RoofRed * 0.94f, V(0f, foot, 0f), Vector3.up, 0f, wide[i] - 0.1f, 0f, wide[i], 0.07f, wide[i], 0.4f, wide[i + 1] - 0.04f);
            }
            for (int i = 0; i < 6; i++) m.Limb(RoofDeep, Quaternion.Euler(0f, i * 60f + 30f, 0f) * V(0f, 5.7f, 2.14f), V(0f, 7.42f, 0f), 0.075f, 0.05f);
            m.Turned(RoofDeep, V(0f, 7.3f, 0f), Vector3.up, 0f, 0.2f, 0.16f, 0.1f, 0.3f, 0.16f, 0.42f, 0.05f, 0.75f, 0f);
            m.Limb(Iron, V(0f, 5.4f, 0f), V(0f, 5.2f, 0f), 0.02f).Ball(Flame, V(0f, 5f, 0f), V(0.2f, 0.24f, 0.2f));
            return Prop("V5Pavilion", m);
        }

        /// <summary>A house for birds on a tall post, with a round door in every side.</summary>
        private static Mesh V5BirdHouse()
        {
            Color wall = Rgb(255, 238, 206);
            var m = new ToyMesh(0.25f).Limb(Plank, Vector3.zero, V(0f, 4.2f, 0f), 0.2f, 0.16f).Block(PlankLight, V(0f, 4.25f, 0f), V(2.1f, 0.12f, 2.1f), 0.03f).Block(wall, V(0f, 5f, 0f), V(1.4f, 1.4f, 1.4f), 0.03f);
            for (int side = 0; side < 4; side++)
            {
                Quaternion q = Quaternion.Euler(0f, side * 90f, 0f);
                m.Turned(Glaze, q * V(0f, 5.05f, 0.7f), q * Vector3.forward, 0f, 0.34f, 0.04f, 0.34f, 0.04f, 0f).Turned(Hollow, q * V(0f, 5.05f, 0.73f), q * Vector3.forward, 0f, 0.24f, 0.02f, 0.24f, 0.02f, 0f);
                m.Limb(Plank, q * V(0f, 4.65f, 0.7f), q * V(0f, 4.65f, 1f), 0.035f).Limb(Plank, q * V(0f, 3.5f, 0.15f), q * V(0f, 4.2f, 0.85f), 0.06f);
            }
            m.Turned(RoofRed, V(0f, 5.66f, 0f), Vector3.up, 0f, 1.05f, 0f, 1.3f, 0.08f, 1.3f, 1.25f, 0.06f).Ball(Brass, V(0f, 6.95f, 0f), 0.12f);
            return Prop("V5BirdHouse", m);
        }
    }
}
