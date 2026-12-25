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

        /// <summary>A tree: its wood, balls of leaves, and pictures of leaves that break up their outline. A few are in blossom.</summary>
        public static void Tree(MeshBatch leaves, MeshBatch crown, MeshBatch wood, Mesh shape, Vector3 foot, float turn, float size, System.Func<float, float, float> between)
        {
            Matrix4x4 at = Matrix4x4.TRS(foot, Quaternion.Euler(0f, turn, 0f), Vector3.one * size);
            wood.Shape(shape, at);
            int blossom = between(0f, 1f) < 0.22f ? 2 : 0, color = between(0f, 1f) < 0.5f ? 0 : 1;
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
                    leaves.Picture(at.MultiplyPoint3x4((Vector3)ball + way * (ball.w * 0.86f)), lean * Vector3.right * across, lean * Vector3.up * across, at.MultiplyVector(way).normalized, Part(Kind.Foliage, blossom > 0 ? blossom + color : i & 1));
                }
            }
        }
    }
}
