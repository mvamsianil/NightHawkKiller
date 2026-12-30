using UnityEngine;
using Object = UnityEngine.Object;

namespace NightHawkKiller.Editor
{
    /// <summary>
    /// Things that stand in the places. Each is one mesh, and the maze copies it into its own. Things to hide behind
    /// fill a box of 1.2 m, because that is how large they are for a ball.
    /// </summary>
    public static partial class ArenaBuilder
    {
        private static readonly Color Wood = Rgb(166, 122, 78), WoodDark = Rgb(122, 86, 56), Burlap = Rgb(204, 176, 128), Metal = Rgb(110, 114, 120);

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // The courtyard

        /// <summary>A red chest with brass on it.</summary>
        private static Mesh Chest()
        {
            var m = new ToyMesh(0.4f).Block(Rgb(150, 44, 36), V(0f, 0.58f, 0f), V(1.12f, 1f, 1.12f), 0.04f).Block(Rgb(116, 32, 28), V(0f, 1.12f, 0f), V(1.2f, 0.16f, 1.2f), 0.04f).Block(Rgb(96, 30, 26), V(0f, 0.06f, 0f), V(1.2f, 0.12f, 1.2f), 0.02f);
            for (int side = 0; side < 4; side++)
            {
                Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                m.Block(Rgb(222, 176, 82), turn * V(0f, 0.7f, 0.57f), V(0.3f, 0.3f, 0.04f), 0.02f, turn);
                foreach (float x in new[] { -0.5f, 0.5f }) m.Block(Rgb(222, 176, 82), turn * V(x, 0.58f, 0.565f), V(0.08f, 0.9f, 0.03f), 0.01f, turn);
            }
            return Prop("Chest", m);
        }

        /// <summary>A block of stone with a carved frame, with a tea set on it.</summary>
        private static Mesh StoneTable()
        {
            Color stone = Rgb(172, 176, 172), dark = Rgb(142, 148, 146);
            var m = new ToyMesh(0.4f).Block(stone, V(0f, 0.5f, 0f), V(1.04f, 0.86f, 1.04f), 0.05f).Block(dark, V(0f, 0.07f, 0f), V(1.2f, 0.14f, 1.2f), 0.03f).Block(stone, V(0f, 1f, 0f), V(1.2f, 0.14f, 1.2f), 0.04f);
            for (int side = 0; side < 4; side++)
            {
                Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                m.Block(dark, turn * V(0f, 0.52f, 0.525f), V(0.62f, 0.44f, 0.03f), 0.02f, turn);
            }
            m.Ball(Rgb(74, 118, 146), V(0.05f, 1.16f, 0f), V(0.13f, 0.1f, 0.13f)).Limb(Rgb(74, 118, 146), V(0.14f, 1.14f, 0f), V(0.25f, 1.21f, 0f), 0.02f);
            foreach (Vector3 cup in new[] { V(-0.26f, 1.1f, 0.12f), V(-0.2f, 1.1f, -0.2f) }) m.Ball(Rgb(232, 236, 232), cup, V(0.05f, 0.05f, 0.05f));
            return Prop("StoneTable", m);
        }

        private static Object[] CourtyardPots() => new Object[] { Pot("PotBlue", Rgb(62, 104, 148), Rgb(226, 232, 234)), Pot("PotBrown", Rgb(134, 88, 60), Rgb(160, 110, 76)) };

        /// <summary>A round pot, small enough to stand at a wall. The maze puts leaves into it.</summary>
        private static Mesh Pot(string name, Color body, Color rim) => Prop(name, new ToyMesh(0.6f)
            .Ball(body, V(0f, 0.17f, 0f), V(0.16f, 0.17f, 0.16f)).Band(rim, V(0f, 0.3f, 0f), 0.13f, 0.13f, 0.025f, 0.02f).Band(rim, V(0f, 0.18f, 0f), 0.158f, 0.158f, 0.012f, 0.01f).Ball(LeafDark, V(0f, 0.36f, 0f), V(0.12f, 0.1f, 0.12f)));

        private static Mesh PaperLantern()
        {
            Color red = Rgb(214, 48, 40), gold = Rgb(232, 184, 84);
            var m = new ToyMesh(0.6f).Ball(red, Vector3.zero, V(0.19f, 0.16f, 0.19f)).Band(gold, V(0f, 0.15f, 0f), 0.08f, 0.08f, 0.025f, 0.02f).Band(gold, V(0f, -0.15f, 0f), 0.08f, 0.08f, 0.025f, 0.02f);
            m.Block(Rgb(80, 60, 50), V(0f, 0.29f, 0f), V(0.012f, 0.26f, 0.012f), 0.002f).Block(gold, V(0f, -0.29f, 0f), V(0.035f, 0.22f, 0.035f), 0.01f);
            return Prop("PaperLantern", m);
        }

        // The market

        private static readonly Color Orange = Rgb(240, 148, 44), Tomato = Rgb(206, 52, 42), Lemon = Rgb(240, 206, 70), Green = Rgb(112, 160, 62), Aubergine = Rgb(92, 54, 98), Spice = Rgb(214, 132, 36);

        /// <summary>Rows of round fruit on a flat box.</summary>
        private static ToyMesh Fruit(ToyMesh m, Color color, Vector3 middle, float width, float depth, float size)
        {
            for (float x = size; x < width; x += size * 1.9f)
                for (float z = size; z < depth; z += size * 1.9f)
                    m.Bead(color, middle + V(x - width * 0.5f, size * 0.4f, z - depth * 0.5f), size);
            return m;
        }

        /// <summary>A wooden box made of boards.</summary>
        private static ToyMesh Crate(ToyMesh m, Vector3 middle, Vector3 size)
        {
            m.Block(WoodDark, middle, size * 0.96f, 0.01f);
            for (int side = 0; side < 4; side++)
            {
                Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                float deep = side % 2 == 0 ? size.z : size.x, wide = side % 2 == 0 ? size.x : size.z;
                for (int i = -1; i <= 1; i++) m.Block(Wood * (1f + 0.06f * i), middle + turn * V(0f, i * size.y * 0.32f, deep * 0.49f), V(wide, size.y * 0.27f, 0.03f), 0.008f, turn);
            }
            return m;
        }

        private static Mesh FruitCrates()
        {
            ToyMesh m = Crate(Crate(Crate(new ToyMesh(0.2f), V(0f, 0.28f, 0f), V(1.2f, 0.56f, 1.2f)), V(-0.3f, 0.83f, 0f), V(0.58f, 0.52f, 1.18f)), V(0.3f, 0.83f, 0f), V(0.58f, 0.52f, 1.18f));
            Fruit(m, Orange, V(-0.3f, 1.09f, 0f), 0.52f, 1.1f, 0.085f);
            return Prop("FruitCrates", Fruit(m, Green, V(0.3f, 1.09f, 0f), 0.52f, 1.1f, 0.085f));
        }

        private static Mesh Sacks()
        {
            var m = new ToyMesh(0.35f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = V(i % 2 == 0 ? -0.3f : 0.3f, 0.3f, i < 2 ? -0.3f : 0.3f);
                m.Block(Burlap * (0.92f + 0.04f * i), at, V(0.6f, 0.62f, 0.6f), 0.13f).Block(Burlap * (1f - 0.03f * i), at + V(0f, 0.55f, 0f), V(0.58f, 0.56f, 0.58f), 0.13f);
                m.Band(Burlap * 1.08f, at + V(0f, 0.82f, 0f), 0.22f, 0.22f, 0.04f, 0.035f).Ball(new[] { Spice, Tomato, Lemon, Rgb(150, 96, 52) }[i], at + V(0f, 0.8f, 0f), V(0.21f, 0.12f, 0.21f));
            }
            return Prop("Sacks", m);
        }

        /// <summary>A table with a cloth down to the ground and bolts of fabric on it.</summary>
        private static Mesh ClothTable()
        {
            Color cloth = Rgb(150, 40, 84), gold = Rgb(236, 184, 78);
            var m = new ToyMesh(0.3f).Block(cloth, V(0f, 0.44f, 0f), V(1.2f, 0.88f, 1.2f), 0.03f).Block(gold, V(0f, 0.1f, 0f), V(1.215f, 0.09f, 1.215f), 0.02f).Block(gold, V(0f, 0.8f, 0f), V(1.215f, 0.05f, 1.215f), 0.02f);
            Color[] bolts = { Rgb(40, 128, 142), Rgb(236, 150, 48), Rgb(206, 60, 74), Rgb(66, 138, 82), Rgb(126, 66, 140) };
            for (int i = 0; i < 5; i++) m.Block(bolts[i], V(-0.46f + i * 0.23f, 0.98f, 0f), V(0.21f, 0.2f, 1.08f), 0.05f);
            for (int i = 0; i < 3; i++) m.Block(bolts[(i + 2) % 5], V(-0.24f + i * 0.24f, 1.14f, 0f), V(0.21f, 0.14f, 1.02f), 0.05f);
            return Prop("ClothTable", m);
        }

        /// <summary>A painted cart with four wheels.</summary>
        private static Mesh Cart()
        {
            Color blue = Rgb(44, 118, 150), rim = Rgb(238, 190, 74);
            var m = new ToyMesh(0.35f).Block(blue, V(0f, 0.68f, 0f), V(1.18f, 0.6f, 1.18f), 0.03f).Block(rim, V(0f, 0.98f, 0f), V(1.2f, 0.06f, 1.2f), 0.02f).Block(rim, V(0f, 0.4f, 0f), V(1.2f, 0.06f, 1.2f), 0.02f).Block(WoodDark, V(0f, 0.24f, 0f), V(1f, 0.3f, 1f), 0.02f);
            for (int side = -1; side <= 1; side += 2)
                foreach (float z in new[] { -0.32f, 0.32f })
                    m.Band(Rgb(70, 52, 44), V(side * 0.56f, 0.26f, z), 0.24f, 0.24f, 0.035f, 0.05f, Quaternion.Euler(0f, 0f, 90f)).Ball(rim, V(side * 0.58f, 0.26f, z), V(0.03f, 0.07f, 0.07f)).Block(rim, V(side * 0.56f, 0.26f, z), V(0.03f, 0.44f, 0.04f), 0.01f).Block(rim, V(side * 0.56f, 0.26f, z), V(0.03f, 0.04f, 0.44f), 0.01f);
            Fruit(m, Lemon, V(-0.28f, 1.02f, 0f), 0.52f, 1.08f, 0.085f);
            return Prop("Cart", Fruit(m, Tomato, V(0.28f, 1.02f, 0f), 0.52f, 1.08f, 0.085f));
        }

        private static Object[] MarketBaskets() => new Object[] { Basket("BasketSpice", Spice, false), Basket("BasketChilli", Tomato, false), Basket("BasketLime", Green, true), Basket("BasketOnion", Aubergine, true) };

        /// <summary>A round basket with a heap in it, or with fruit.</summary>
        private static Mesh Basket(string name, Color what, bool pieces)
        {
            var m = new ToyMesh(0.5f).Turned(Rgb(184, 138, 82), Vector3.zero, Vector3.up, 0f, 0.12f, 0.1f, 0.15f, 0.22f, 0.18f).Band(Rgb(150, 106, 60), V(0f, 0.22f, 0f), 0.17f, 0.17f, 0.02f, 0.02f);
            if (!pieces) return Prop(name, m.Ball(what, V(0f, 0.21f, 0f), V(0.155f, 0.13f, 0.155f)));
            m.Ball(what * 0.8f, V(0f, 0.19f, 0f), V(0.15f, 0.06f, 0.15f));
            for (int i = 0; i < 7; i++) m.Bead(what, i == 6 ? V(0f, 0.31f, 0f) : Quaternion.Euler(0f, i * 60f, 0f) * V(0f, 0.25f, 0.09f), 0.052f);
            return Prop(name, m);
        }

        /// <summary>First the flowers that hang over doors, then what lies on the counters.</summary>
        private static Object[] MarketGoods()
        {
            var garland = new ToyMesh(0.25f);
            for (int i = 0; i <= 16; i++)
            {
                float t = i / 8f - 1f;
                garland.Bead(i % 2 == 0 ? Orange : Lemon, V(t * 0.72f, -0.24f + 0.2f * t * t, 0f), 0.05f);
            }
            for (int side = -1; side <= 1; side += 2) for (int i = 1; i < 7; i++) garland.Bead(i % 2 == 0 ? Orange : Lemon, V(side * 0.74f, -0.04f - i * 0.09f, 0f), 0.046f);
            ToyMesh Tray(Color a, Color b)
            {
                var m = new ToyMesh(0.25f).Block(WoodDark, V(0f, 0.04f, 0f), V(0.52f, 0.08f, 0.28f), 0.01f);
                Fruit(m, a, V(-0.125f, 0.09f, 0f), 0.24f, 0.26f, 0.058f);
                return Fruit(m, b, V(0.125f, 0.09f, 0f), 0.24f, 0.26f, 0.058f);
            }
            var bowls = new ToyMesh(0.35f);
            for (int i = 0; i < 2; i++) bowls.Band(Rgb(206, 164, 84), V(-0.13f + i * 0.27f, 0.06f, 0f), 0.11f, 0.11f, 0.06f, 0.015f).Ball(i == 0 ? Spice : Tomato, V(-0.13f + i * 0.27f, 0.09f, 0f), V(0.105f, 0.12f, 0.105f));
            return new Object[] { Prop("Garland", garland), Prop("TrayA", Tray(Orange, Green)), Prop("TrayB", Tray(Tomato, Lemon)), Prop("TrayC", Tray(Aubergine, Orange)), Prop("Bowls", bowls) };
        }

        private static Mesh WaterTank() => Prop("WaterTank", new ToyMesh(0.4f).Block(Rgb(196, 170, 140), V(0f, 0.3f, 0f), V(1.2f, 0.6f, 1.2f), 0.02f).Turned(Rgb(52, 56, 62), V(0f, 0.6f, 0f), Vector3.up, 0f, 0.55f, 0.35f, 0.57f, 0.7f, 0.55f, 1f, 0.56f, 1.2f, 0.4f, 1.3f, 0.18f, 1.38f, 0.17f));

        // The town

        private static Mesh Dumpster()
        {
            Color green = Rgb(52, 112, 82), dark = Rgb(38, 84, 62);
            var m = new ToyMesh(0.3f).Block(green, V(0f, 0.56f, 0f), V(1.16f, 0.96f, 1.16f), 0.03f).Block(Rgb(56, 60, 64), V(0f, 1.12f, 0f), V(1.2f, 0.14f, 1.2f), 0.03f).Block(Rgb(48, 50, 52), V(0f, 0.05f, 0f), V(1f, 0.12f, 1f), 0.02f);
            for (int side = 0; side < 4; side++)
            {
                Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                foreach (float x in new[] { -0.52f, 0f, 0.52f }) m.Block(dark, turn * V(x, 0.56f, 0.585f), V(0.1f, 0.94f, 0.03f), 0.01f, turn);
            }
            return Prop("Dumpster", m);
        }

        /// <summary>A blue box for letters between two boxes for newspapers.</summary>
        private static Mesh NewsBoxes()
        {
            Color blue = Rgb(40, 78, 142), red = Rgb(196, 58, 48), yellow = Rgb(238, 188, 60);
            var m = new ToyMesh(0.35f);
            void Box(Color color, Vector3 at, Vector3 size, bool window)
            {
                m.Block(color, at, size, 0.05f).Block(Rgb(60, 62, 66), V(at.x, 0.05f, at.z), V(size.x * 0.9f, 0.1f, size.z * 0.9f), 0.01f);
                for (int side = -1; side <= 1; side += 2) m.Block(window ? Rgb(190, 212, 222) : color * 0.75f, at + V(0f, size.y * 0.18f, side * size.z * 0.5f), V(size.x * 0.72f, size.y * 0.34f, 0.02f), 0.008f);
            }
            Box(blue, V(0f, 0.64f, 0f), V(0.5f, 1.12f, 1.18f), false);
            Box(red, V(-0.42f, 0.6f, 0f), V(0.34f, 1.04f, 1.12f), true);
            Box(yellow, V(0.42f, 0.6f, 0f), V(0.34f, 1.04f, 1.12f), true);
            return Prop("NewsBoxes", m);
        }

        private static Mesh Parcels()
        {
            Color card = Rgb(196, 152, 104), tape = Rgb(226, 200, 156);
            var m = new ToyMesh(0.25f).Block(Wood, V(0f, 0.06f, 0f), V(1.2f, 0.12f, 1.2f), 0.01f);
            foreach ((Vector3 at, Vector3 size) in new[] { (V(0f, 0.4f, 0f), V(1.14f, 0.56f, 1.14f)), (V(-0.27f, 0.93f, 0f), V(0.58f, 0.5f, 1.1f)), (V(0.3f, 0.93f, -0.28f), V(0.52f, 0.5f, 0.54f)), (V(0.3f, 0.9f, 0.29f), V(0.52f, 0.44f, 0.52f)) })
                m.Block(card * (0.94f + size.x * 0.08f), at, size, 0.015f).Block(tape, at, V(0.1f, size.y + 0.008f, size.z + 0.008f), 0.01f);
            return Prop("Parcels", m);
        }

        private static Object[] StreetThings()
        {
            Color red = Rgb(204, 52, 42);
            var hydrant = new ToyMesh(0.5f).Turned(red, Vector3.zero, Vector3.up, 0f, 0.12f, 0.05f, 0.12f, 0.06f, 0.085f, 0.4f, 0.085f, 0.42f, 0.11f, 0.46f, 0.11f, 0.52f, 0.08f, 0.57f, 0.03f).Ball(Rgb(230, 230, 226), V(0f, 0.6f, 0f), 0.03f)
                .Limb(red, V(-0.14f, 0.32f, 0f), V(0.14f, 0.32f, 0f), 0.04f).Limb(Rgb(230, 230, 226), V(0f, 0.3f, 0f), V(0f, 0.3f, -0.13f), 0.05f);
            var bin = new ToyMesh(0.45f).Turned(Metal, Vector3.zero, Vector3.up, 0f, 0.13f, 0.02f, 0.14f, 0.55f, 0.16f, 0.57f, 0.17f, 0.6f, 0.16f, 0.66f, 0.05f).Band(Metal * 0.8f, V(0f, 0.2f, 0f), 0.15f, 0.15f, 0.015f, 0.01f).Band(Metal * 0.8f, V(0f, 0.4f, 0f), 0.158f, 0.158f, 0.015f, 0.01f);
            return new Object[] { Prop("Hydrant", hydrant), Prop("Bin", bin), Prop("PotStreet", new ToyMesh(0.45f).Block(Rgb(190, 104, 74), V(0f, 0.14f, 0f), V(0.32f, 0.28f, 0.3f), 0.03f).Ball(LeafDark, V(0f, 0.36f, 0f), V(0.17f, 0.16f, 0.16f)).Ball(Rgb(232, 96, 110), V(0.08f, 0.47f, -0.08f), 0.045f).Ball(Rgb(246, 206, 90), V(-0.07f, 0.48f, -0.07f), 0.045f).Ball(Rgb(236, 236, 230), V(0f, 0.5f, 0.05f), 0.045f)) };
        }

        private static Mesh StreetLamp()
        {
            Color iron = Rgb(48, 66, 62);
            return Prop("StreetLamp", new ToyMesh(0.35f).Turned(iron, Vector3.zero, Vector3.up, 0f, 0.1f, 0.12f, 0.1f, 0.2f, 0.05f, 4f, 0.035f).Limb(iron, V(0f, 4f, 0f), V(0f, 4.2f, -0.5f), 0.03f).Ball(iron, V(0f, 4.2f, -0.58f), V(0.17f, 0.08f, 0.17f)).Ball(Rgb(250, 244, 220), V(0f, 4.13f, -0.58f), V(0.12f, 0.1f, 0.12f)));
        }

        /// <summary>A wooden water tower, as on many flat roofs in the city.</summary>
        private static Mesh WaterTower()
        {
            var m = new ToyMesh(0.35f).Turned(Rgb(150, 108, 74), V(0f, 1.3f, 0f), Vector3.up, 0f, 0.8f, 1.6f, 0.76f).Turned(Rgb(96, 82, 74), V(0f, 2.88f, 0f), Vector3.up, 0f, 0.92f, 0.7f, 0.03f);
            foreach (float y in new[] { 1.5f, 2.1f, 2.7f }) m.Band(Rgb(92, 70, 54), V(0f, y, 0f), 0.79f, 0.79f, 0.03f, 0.03f);
            for (int i = 0; i < 4; i++) m.Block(Rgb(92, 70, 54), V(i % 2 == 0 ? -0.52f : 0.52f, 0.65f, i < 2 ? -0.52f : 0.52f), V(0.1f, 1.3f, 0.1f), 0.01f);
            return Prop("WaterTower", m);
        }

        // The jungle

        private static Mesh Logs()
        {
            Color bark = Rgb(112, 84, 58), cut = Rgb(202, 166, 112);
            var m = new ToyMesh(0.35f);
            for (int layer = 0; layer < 4; layer++)
                for (int i = 0; i < 4; i++)
                {
                    float across = -0.45f + i * 0.3f, up = 0.15f + layer * 0.3f;
                    Vector3 way = layer % 2 == 0 ? Vector3.right : Vector3.forward, side = layer % 2 == 0 ? Vector3.forward : Vector3.right;
                    m.Limb(bark * (0.88f + 0.05f * ((i * 3 + layer) % 5)), side * across + way * -0.46f + Vector3.up * up, side * across + way * 0.46f + Vector3.up * up, 0.15f);
                    for (int end = -1; end <= 1; end += 2) m.Ball(cut, side * across + way * (end * 0.575f) + Vector3.up * up, layer % 2 == 0 ? V(0.03f, 0.11f, 0.11f) : V(0.11f, 0.11f, 0.03f));
                }
            return Prop("Logs", m.Ball(Rgb(104, 142, 62), V(0.15f, 1.2f, -0.1f), V(0.36f, 0.05f, 0.3f)));
        }

        private static Mesh Mushrooms()
        {
            Color stem = Rgb(236, 226, 204), cap = Rgb(196, 92, 52);
            var m = new ToyMesh(0.5f);
            foreach ((float x, float z, float size) in new[] { (0f, 0f, 1f), (0.13f, 0.03f, 0.7f), (-0.1f, 0.05f, 0.55f) })
                m.Limb(stem, V(x, 0f, z), V(x, 0.14f * size, z), 0.025f * size).Ball(cap, V(x, 0.16f * size, z), V(0.085f, 0.05f, 0.085f) * size);
            return Prop("Mushrooms", m);
        }
    }
}
