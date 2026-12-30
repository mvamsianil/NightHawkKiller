using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>What grows in a garden, put together from the pictures on the sheet Flowers.png.</summary>
    public static class Greenery
    {
        /// <summary>The rows of the sheet, from top to bottom. Each has four pictures.</summary>
        public enum Kind { Leaves, Blooms, Meadow, Foliage }

        public const int PlainGrass = 0; // The first picture of its row is without flowers.

        public static Rect Part(Kind kind, int picture) => new Rect(picture * 0.25f + 0.001f, 0.751f - (int)kind * 0.25f, 0.248f, 0.248f);

        /// <summary>A tuft that stands on the ground: two pictures that cross.</summary>
        public static void Tuft(MeshBatch batch, Vector3 foot, float turn, float size, int picture)
        {
            for (int i = 0; i < 2; i++)
                batch.Picture(foot + Vector3.up * (size * 0.49f), Quaternion.Euler(0f, turn + i * 90f, 0f) * Vector3.right * (size * 1.15f), Vector3.up * size, Vector3.up, Part(Kind.Meadow, picture));
        }

        /// <summary>The balls of leaves that make a tree: where they are, and how large.</summary>
        public static readonly Vector4[] Crown =
        {
            new Vector4(0f, 4.3f, 0f, 1.3f), new Vector4(0.95f, 3.75f, 0.35f, 0.95f), new Vector4(-0.85f, 3.85f, -0.35f, 1f), new Vector4(0.1f, 5.15f, -0.1f, 0.85f)
        };

        /// <summary>The pictures in the last row of the sheet of wild plants: leaves of the jungle, a palm leaf, bamboo and a branch of a pine.</summary>
        public const int JungleLeaves = 0, PalmLeaf = 1, Bamboo = 2, PineBranch = 3;

        private static readonly Color PalmBark = new Color(0.55f, 0.47f, 0.36f), PineBark = new Color(0.42f, 0.32f, 0.25f), Cane = new Color(0.5f, 0.66f, 0.3f);

        /// <summary>A picture that grows from a point outwards and hangs down a little.</summary>
        private static void Frond(MeshBatch leaves, Vector3 root, Vector3 way, float length, float width, int picture)
        {
            Vector3 side = Vector3.Cross(Vector3.up, way).normalized;
            leaves.Picture(root + way * (length * 0.5f), side * width, way * length, (Vector3.up + way * 0.4f).normalized, Part(Kind.Foliage, picture));
        }

        public static void Palm(MeshBatch leaves, MeshBatch wood, Vector3 foot, float height, System.Func<float, float, float> between)
        {
            var lean = new Vector3(between(-0.7f, 0.7f), 0f, between(-0.7f, 0.7f));
            const int parts = 7;
            Vector3 At(float t) => foot + lean * (t * t) + Vector3.up * (height * t);
            for (int i = 0; i < parts; i++)
            {
                Vector3 from = At((float)i / parts), to = At((i + 1f) / parts);
                float wide = 0.3f - 0.12f * i / parts;
                wood.Block(PalmBark * (0.9f + 0.12f * (i % 2)), (from + to) * 0.5f, new Vector3(wide, Vector3.Distance(from, to) * 1.04f, wide), Quaternion.FromToRotation(Vector3.up, to - from) * Quaternion.Euler(0f, i * 31f, 0f));
            }
            Vector3 top = At(1f);
            for (int i = 0; i < 13; i++)
                Frond(leaves, top, Quaternion.Euler(i < 5 ? between(-48f, -28f) : between(-8f, 26f), i * 137.5f, 0f) * Vector3.forward, between(2.3f, 3f), 1.35f, PalmLeaf);
        }

        /// <summary>Tiers of branches around a straight stem, long below and short above.</summary>
        public static void Pine(MeshBatch leaves, MeshBatch wood, Vector3 foot, float height, System.Func<float, float, float> between)
        {
            wood.Block(PineBark, foot + Vector3.up * (height * 0.45f), new Vector3(height * 0.035f, height * 0.9f, height * 0.035f), Quaternion.Euler(0f, between(0f, 90f), 0f));
            const int tiers = 7;
            for (int tier = 0; tier < tiers; tier++)
            {
                float up = (tier + 1f) / (tiers + 1f), length = height * 0.34f * (1.08f - up);
                for (int i = 0; i < 6; i++)
                    Frond(leaves, foot + Vector3.up * (height * (0.14f + 0.8f * up)), Quaternion.Euler(between(8f, 24f), i * 60f + tier * 37f + between(-9f, 9f), 0f) * Vector3.forward, length, length * 0.95f, PineBranch);
            }
            for (int i = 0; i < 2; i++) // The tip.
                leaves.Picture(foot + Vector3.up * (height * 0.94f), Quaternion.Euler(0f, i * 90f, 0f) * Vector3.right * (height * 0.14f), Vector3.up * (height * 0.2f), Vector3.up, Part(Kind.Foliage, PineBranch));
        }

        /// <summary>Canes that stand close together, with leaves above.</summary>
        public static void Canes(MeshBatch leaves, MeshBatch wood, Vector3 foot, float spread, float height, int count, System.Func<float, float, float> between)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 from = foot + new Vector3(between(-spread, spread), 0f, between(-spread, spread)), way = new Vector3(between(-0.08f, 0.08f), 1f, between(-0.08f, 0.08f)).normalized;
                float tall = height * between(0.75f, 1.05f);
                wood.Block(Cane, from + way * (tall * 0.5f), new Vector3(0.032f, tall, 0.032f), Quaternion.FromToRotation(Vector3.up, way));
                for (int k = 0; k < 4; k++)
                {
                    float size = between(0.45f, 0.7f) * Mathf.Min(1f, height * 0.5f);
                    Quaternion turn = Quaternion.Euler(between(-25f, 25f), between(0f, 180f), between(0f, 360f));
                    leaves.Picture(from + way * (tall * between(0.55f, 1f)), turn * Vector3.right * size, turn * Vector3.up * size, Vector3.up, Part(Kind.Foliage, Bamboo));
                }
            }
        }

        /// <summary>A tree: its wood, balls of leaves, and pictures of leaves that break up their outline. A few are in blossom, unless the picture is given: 0 for green leaves, 2 and 3 for the others.</summary>
        public static void Tree(MeshBatch leaves, MeshBatch crown, MeshBatch wood, Mesh shape, Vector3 foot, float turn, float size, bool blossoms, System.Func<float, float, float> between, int picture = -1)
        {
            Matrix4x4 at = Matrix4x4.TRS(foot, Quaternion.Euler(0f, turn, 0f), Vector3.one * size);
            wood.Shape(shape, at);
            int blossom = blossoms && between(0f, 1f) < 0.22f ? 2 : 0, color = between(0f, 1f) < 0.5f ? 0 : 1;
            if (picture >= 0) (blossom, color) = (picture, 0);
            foreach (Vector4 ball in Crown)
            {
                crown.Ball(at.MultiplyPoint3x4(ball), ball.w * size * 0.93f);
                for (int i = 0; i < 16; i++)
                {
                    // Evenly around the ball, as the seeds of a sunflower.
                    float high = 1f - (i + 0.5f) * 2f / 16f, wide = Mathf.Sqrt(1f - high * high), angle = i * 2.4f;
                    var way = new Vector3(Mathf.Cos(angle) * wide, high, Mathf.Sin(angle) * wide);
                    Quaternion lean = Quaternion.LookRotation(-way) * Quaternion.Euler(between(-24f, 24f), between(-24f, 24f), between(0f, 360f));
                    float across = ball.w * size * between(0.95f, 1.25f);
                    leaves.Picture(at.MultiplyPoint3x4((Vector3)ball + way * (ball.w * 0.86f)), lean * Vector3.right * across, lean * Vector3.up * across, at.MultiplyVector(way).normalized, Part(Kind.Foliage, blossom > 0 ? blossom + color : blossoms ? i & 1 : 0));
                }
            }
        }
    }
}
