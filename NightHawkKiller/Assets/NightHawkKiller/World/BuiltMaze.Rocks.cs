using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>Cliffs, boulders and peaks.</summary>
    public sealed partial class BuiltMaze
    {
        private static readonly float[] CliffHeights = { 0f, 0.55f, 1.1f, 1.7f, 2.3f, 2.85f };

        private static float Bump(float x, float y, float z) => Mathf.PerlinNoise(x + y * 0.37f + 31.4f, z - y * 0.61f + 17.7f);

        /// <summary>A wall of rock with an uneven top. It never sticks out of its collider, so paint lands on the stone.</summary>
        private void AddCliff(Chunk chunk, Vector3 center, Vector3 along, Vector3 outward, float length)
        {
            int columns = Mathf.Max(3, Mathf.RoundToInt(length / 0.5f) + 1), side = CliffHeights.Length;
            // Up one side, over the top and down the other. The columns run to the right, seen from the first side.
            Vector3 right = Vector3.Cross(Vector3.up, -outward);
            var points = new Vector3[side * 2 + 1, columns];
            for (int c = 0; c < columns; c++)
            {
                float x = ((float)c / (columns - 1) - 0.5f) * length;
                Vector3 foot = center + right * x;
                // Both ends stay as low as the wall, so that runs meet.
                float top = 3.2f + 0.95f * Bump(foot.x * 0.45f, 0f, foot.z * 0.45f) + 0.3f * Bump(foot.x * 1.7f, 3f, foot.z * 1.7f);
                float close = c == 0 || c == columns - 1 ? 0.55f : 1f;
                for (int r = 0; r < side; r++)
                {
                    float height = CliffHeights[r];
                    float In(float hand) => (WallThickness * 0.5f - 0.11f * Bump(foot.x * 1.3f + hand * 9f, height * 1.4f, foot.z * 1.3f) * (r == 0 ? 0.3f : 1f)) * close;
                    points[r, c] = foot + outward * In(1f) + Vector3.up * height;
                    points[side * 2 - r, c] = foot - outward * In(-1f) + Vector3.up * height;
                }
                points[side, c] = foot + Vector3.up * top;
            }
            MeshBatch rock = chunk.Of(_look.Walls[0]);
            rock.Rough(points);
            for (int end = -1; end <= 1; end += 2) // The narrow ends.
            {
                int c = end < 0 ? 0 : columns - 1;
                var cap = new Vector3[side + 1, 2];
                for (int r = 0; r <= side; r++) (cap[r, 0], cap[r, 1]) = end < 0 ? (points[side * 2 - r, c], points[r, c]) : (points[r, c], points[side * 2 - r, c]);
                rock.Rough(cap);
            }
        }

        /// <summary>A round stone. It fills its collider at the height where people hide.</summary>
        private void AddBoulder(Chunk chunk, Vector3 at, float radius, float height)
        {
            const int around = 14, rings = 7;
            float turn = Between(0f, 9f);
            var points = new Vector3[rings + 1, around + 1];
            for (int r = 0; r <= rings; r++)
                for (int c = 0; c <= around; c++)
                {
                    float a = 2f * Mathf.PI * (c % around) / around, up = (float)r / rings;
                    var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    // Squarer than a ball, so there are no gaps to be hit through.
                    float square = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(way.x), 4f) + Mathf.Pow(Mathf.Abs(way.z), 4f), 0.25f);
                    float wide = radius * Mathf.Pow(1f - Mathf.Pow(up, 3.4f), 0.5f) * square * (0.86f + 0.24f * Bump(way.x * 1.3f + turn, up * 2f, way.z * 1.3f));
                    points[r, c] = at + way * wide + Vector3.up * (height * (up - 0.03f) * (0.92f + 0.14f * Bump(way.x + turn, 5f, way.z)));
                }
            chunk.Of(_look.Style == BuildStyle.Rock ? _look.Walls[0] : _look.Roof).Rough(points);
        }

        /// <summary>A steep peak that begins behind the cliffs.</summary>
        private void AddPeak(Vector3 at, float radius, float height)
        {
            const int around = 13, rings = 7;
            float turn = Between(0f, 9f);
            var points = new Vector3[rings + 1, around + 1];
            for (int r = 0; r <= rings; r++)
                for (int c = 0; c <= around; c++)
                {
                    float a = 2f * Mathf.PI * (c % around) / around, up = (float)r / rings;
                    var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float wide = radius * Mathf.Pow(1f - Mathf.Pow(up, 1.5f), 0.62f) * (0.5f + 0.85f * Bump(way.x * 1.8f + turn, up * 3f, way.z * 1.8f));
                    points[r, c] = at + way * wide + Vector3.up * (height * up * (0.72f + 0.5f * Bump(way.x * 0.7f + turn, 9f, way.z * 0.7f)));
                }
            ChunkAt(at).Of(_look.Walls[0]).Rough(points);
        }

        private void AddPeaks()
        {
            for (int cell = 0; cell < Maze.Count; cell++)
            {
                if (Maze.IsSolid(cell))
                {
                    AddPeak(Center(cell), 2.3f, Between(4.6f, 8.5f));
                    if (_rng.Chance(40)) Pine(Center(cell) + new Vector3(Between(-1.2f, 1.2f), 1.6f, Between(-1.2f, 1.2f)), Between(3.4f, 5f));
                    continue;
                }
                for (int dir = 0; dir < 4; dir++)
                {
                    if (Maze.Neighbor(cell, dir) >= 0) continue;
                    Vector3 beyond = Center(cell) + Direction(dir) * (Half + Between(3.2f, 4.6f)) + Direction(dir + 1 & 3) * Between(-1f, 1f);
                    if (_rng.Chance(45)) AddPeak(beyond, Between(3f, 4f), Between(4.5f, 9f));
                    else Pine(beyond, Between(5f, 8f));
                }
            }
        }

        private void Pine(Vector3 at, float height) => Greenery.Pine(ChunkAt(at).Of(_look.Foliage), ChunkAt(at).Of(_look.Trim), at, height, Between);

        /// <summary>Loose stones and small plants on the cliffs, and pines on a few of them.</summary>
        private void Weather(Chunk chunk, Vector3 face, Vector3 way, bool free)
        {
            Vector3 across = Vector3.Cross(Vector3.up, way);
            if (free && _rng.Chance(45)) Ornament(chunk, face + across * Between(-1.4f, 1.4f) - way * 0.2f, way);
            for (int i = 0; i < 2; i++) // Grass in the cracks.
                if (_rng.Chance(55)) Greenery.Tuft(chunk.Of(_look.Plants), face + across * Between(-1.7f, 1.7f) + way * 0.06f + Vector3.up * Between(1.4f, 3f), Between(0f, 90f), Between(0.2f, 0.36f), _rng.Next(4));
            if (_rng.Chance(10)) Pine(face + way * 0.2f + across * Between(-1.2f, 1.2f) + Vector3.up * 3f, Between(2f, 3.2f));
        }
    }
}
