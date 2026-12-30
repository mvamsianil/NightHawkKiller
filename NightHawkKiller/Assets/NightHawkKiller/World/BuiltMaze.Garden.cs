using System.Collections.Generic;
using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>
    /// The garden as a flower park: hedges with large flowers, arches, lamps, birds, a few stone pillars and landmarks. All of it is only for looking at: the colliders are
    /// the same as those of plain hedges, and what sticks out of a wall is either flat, high up or in the bed at its foot. Benches and pots to hide behind fill the same box as in every other place.
    /// </summary>
    public sealed partial class BuiltMaze
    {
        private const float WallFace = WallThickness * 0.5f + 0.03f, CrownHeight = 3.1f, CrownWide = 0.38f, CrownTall = 0.38f;

        public static readonly Color LampLight = new Color(1f, 0.62f, 0.2f);

        private readonly HashSet<int> _pillars = new HashSet<int>();
        private readonly List<(Vector3 at, Vector3 way)> _arches = new List<(Vector3, Vector3)>();
        private readonly List<Vector3> _landmarks = new List<Vector3>();

        /// <summary>Where the landmarks stand, if this place has any.</summary>
        public IReadOnlyList<Vector3> Landmarks => _landmarks;

        /// <summary>Where the arches stand, and the way through them.</summary>
        public IReadOnlyList<(Vector3 at, Vector3 way)> Arches => _arches;

        private bool Stony => _look.Stone != null;

        private int Node(int x, int y) => y * (Maze.Width + 1) + x;

        private bool HasPillar(int along, int line, bool alongX) => _pillars.Contains(alongX ? Node(along, line) : Node(line, along));

        private bool WallEast(int x, int y) => x >= 0 && x < Maze.Width && WallKind(x, y - 1, x, y, 0) != NoWall;

        private bool WallNorth(int x, int y) => y >= 0 && y < Maze.Height && WallKind(x - 1, y, x, y, 1) != NoWall;

        /// <summary>A few pillars, mostly where a hedge ends.</summary>
        private void PlanStonework()
        {
            for (int y = 0; y <= Maze.Height; y++)
                for (int x = 0; x <= Maze.Width; x++)
                {
                    int walls = (WallEast(x, y) ? 1 : 0) + (WallEast(x - 1, y) ? 1 : 0) + (WallNorth(x, y) ? 1 : 0) + (WallNorth(x, y - 1) ? 1 : 0);
                    if (walls > 0 && _rng.Chance(walls == 1 ? 24 : 3)) _pillars.Add(Node(x, y));
                }
        }

        // Walls

        /// <summary>A thick hedge with a round, leafy top. A pillar takes the place of its end.</summary>
        private void AddGardenWall(Chunk chunk, int from, int to, int line, bool alongX, Vector3 center, float length)
        {
            Vector3 along = alongX ? Vector3.right : Vector3.forward, outward = alongX ? Vector3.forward : Vector3.right;
            Vector3 Size(float l, float h, float t) => alongX ? new Vector3(l, h, t) : new Vector3(t, h, l);
            // Exactly the collider of a plain hedge.
            Collide(chunk, center + Vector3.up * (WallHeight * 0.5f), Size(length + 0.06f, WallHeight + 0.1f, WallFace * 2f));

            bool first = HasPillar(from, line, alongX), last = HasPillar(to, line, alongX);
            float start = -length * 0.5f + (first ? WallThickness : -0.03f), end = length * 0.5f - (last ? WallThickness : -0.03f);
            Vector3 middle = center + along * ((start + end) * 0.5f);
            float shown = end - start;
            chunk.Of(_look.Walls[0]).Sides(middle, along, outward, shown, WallFace * 2f, WallHeight, 0.14f);
            AddCrown(chunk, middle, along, outward, shown + 0.1f);
            for (int side = -1; side <= 1; side += 2) // Leaves grow over the upright corners, where two sides of the picture meet.
                for (int hand = -1; hand <= 1; hand += 2)
                    if (!(side < 0 ? first : last))
                        for (int i = 0; i < 4; i++)
                            AddSprig(chunk, middle + along * (side * (shown * 0.5f - 0.05f)) + outward * (hand * (WallFace - 0.06f)) + Vector3.up * (0.4f + (i + Between(0f, 0.7f)) * 0.6f), (along * side + outward * hand).normalized, Between(0.42f, 0.55f), _rng.Chance(8));
            if (!_rng.Chance(16)) return;
            Vector3 perch = middle + along * (Between(-0.4f, 0.4f) * shown) + Vector3.up * (CrownHeight + CrownTall * 0.98f);
            chunk.Of(_look.Trim).Shape(_look.Fixtures[1 + _rng.Next(_look.Fixtures.Length - 1)], Matrix4x4.TRS(perch, Quaternion.Euler(0f, Between(0f, 360f), 0f), Vector3.one));
        }

        /// <summary>The round top of a hedge. It is wider than the hedge below, but far above everyone's head.</summary>
        private void AddCrown(Chunk chunk, Vector3 center, Vector3 along, Vector3 outward, float length)
        {
            const int rows = 9;
            int columns = Mathf.Max(4, Mathf.RoundToInt(length / 0.7f) + 3);
            Vector3 right = Vector3.Cross(Vector3.up, -outward);
            var points = new Vector3[rows, columns];
            for (int c = 0; c < columns; c++)
            {
                // The outer columns are close to the ends and pull the shape together there.
                float x = c == 0 ? 0f : c == columns - 1 ? 1f : c == 1 ? 0.12f / length : c == columns - 2 ? 1f - 0.12f / length : (c - 1f) / (columns - 3f);
                float close = c == 0 || c == columns - 1 ? 0.45f : 1f;
                Vector3 foot = center + right * ((x - 0.5f) * length);
                for (int r = 0; r < rows; r++)
                {
                    float angle = Mathf.Lerp(-62f, 242f, r / (rows - 1f)) * Mathf.Deg2Rad, wave = close * (0.84f + 0.34f * Bump(foot.x * 0.9f, r * 0.55f, foot.z * 0.9f));
                    points[r, c] = foot + outward * (Mathf.Cos(angle) * CrownWide * wave) + Vector3.up * (CrownHeight + Mathf.Sin(angle) * CrownTall * wave);
                }
            }
            chunk.Of(_look.Walls[0]).Rough(points);
        }

        private void AddPillars()
        {
            foreach (int node in _pillars)
            {
                var at = new Vector3(node % (Maze.Width + 1) * CellSize, 0f, node / (Maze.Width + 1) * CellSize);
                Chunk chunk = ChunkAt(at);
                MeshBatch stone = chunk.Of(_look.Stone);
                stone.Box(at + Vector3.up * 0.16f, new Vector3(0.6f, 0.32f, 0.6f));
                stone.Box(at + Vector3.up * 1.6f, new Vector3(WallFace * 2f, 3.2f, WallFace * 2f));
                stone.Box(at + Vector3.up * 3.18f, new Vector3(0.62f, 0.14f, 0.62f));
                stone.Box(at + Vector3.up * 3.36f, new Vector3(0.78f, 0.22f, 0.78f));
                Vector3 top = at + Vector3.up * 3.47f;
                int cap = _rng.Chance(46) ? 0 : 1 + _rng.Next(_look.Caps.Length); // The lamp, one of the others, or a clipped bush.
                if (cap < _look.Caps.Length)
                {
                    chunk.Of(_look.Trim).Shape(_look.Caps[cap], Matrix4x4.TRS(top, Quaternion.Euler(0f, _rng.Next(4) * 90f, 0f), Vector3.one));
                    if (cap == 0) chunk.Of(_look.Glow).Light(top + Vector3.up * 0.3f, 0.95f, LampLight * 0.75f);
                    continue;
                }
                chunk.Of(_look.Trim).Shape(Pick(_look.Toppers), Matrix4x4.Translate(top));
                Leaves(chunk, top + Vector3.up * 0.3f, 0.3f, 0.5f, 25);
            }
        }

        // Things on the walls

        private void Adorn(Chunk chunk, Vector3 face, Vector3 way, bool free)
        {
            Vector3 across = Vector3.Cross(Vector3.up, way);
            if (free && _rng.Chance(9))
            {
                // A lamp as high as in a street. Its light is above the hedge, so it can be seen from far away.
                Vector3 foot = face + across * Between(-1.2f, 1.2f) - way * 0.23f + Vector3.up * BedHeight;
                chunk.Of(_look.Trim).Shape(_look.Fixtures[0], Matrix4x4.TRS(foot, Quaternion.LookRotation(way), Vector3.one));
                chunk.Of(_look.Glow).Light(foot + Vector3.up * 3.62f, 1.1f, LampLight * 0.7f);
            }
            else if (free && _rng.Chance(30)) Ornament(chunk, face + across * Between(-1.4f, 1.4f) - way * 0.2f, way);

            for (int i = 0; i < 4; i++) // The upper edge.
            {
                float angle = Between(-20f, 65f) * Mathf.Deg2Rad;
                Vector3 facing = -way * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle), wall = face + way * (WallThickness * 0.5f) + across * Between(-1.8f, 1.8f);
                AddSprig(chunk, wall - way * (Mathf.Cos(angle) * CrownWide) + Vector3.up * (CrownHeight + Mathf.Sin(angle) * CrownTall), facing, Between(0.42f, 0.6f), _rng.Chance(12));
            }
            for (int i = 0; i < 4; i++) AddSprig(chunk, face + across * Between(-1.8f, 1.8f) - way * 0.075f + Vector3.up * Between(0.5f, 2.6f), -way, Between(0.45f, 0.62f), _rng.Chance(26));
            if (!_rng.Chance(30)) return;
            int color = _rng.Next(4); // A few large flowers of one colour, close together.
            float middle = Between(-1.1f, 1.1f), high = Between(1.1f, 2.1f);
            for (int i = 0; i < 5; i++)
                Sprig(chunk, face + across * (middle + Between(-0.6f, 0.6f)) + Vector3.up * (high + Between(-0.6f, 0.6f)) - way * 0.09f, -way, Between(0.5f, 0.7f), Greenery.Part(Greenery.Kind.Blooms, color));
        }

        // Arches

        /// <summary>Arches of leaves and flowers over some paths, from hedge to hedge. They begin above everyone's head.</summary>
        private void AddArches(MissionPlan plan)
        {
            var busy = new HashSet<int> { plan.Entrance, plan.Exit };
            foreach (Obstacle o in plan.Obstacles) busy.Add(o.Cell);
            for (int cell = 0; cell < Maze.Count; cell++)
                for (int dir = 0; dir < 2; dir++)
                {
                    if (Maze.IsSolid(cell) || busy.Contains(cell) || Maze.Linked(cell, dir) || Maze.Linked(cell, dir + 2) || !Maze.Linked(cell, dir + 1) || !Maze.Linked(cell, dir + 3 & 3) || !_rng.Chance(38)) continue;
                    _arches.Add((Center(cell), Direction(dir + 1)));
                    AddArch(ChunkAt(Center(cell)), Center(cell), Direction(dir + 1));
                    for (int side = 0; side < 4; side++) if (Maze.Neighbor(cell, side) >= 0) busy.Add(Maze.Neighbor(cell, side));
                }
        }

        private void AddArch(Chunk chunk, Vector3 center, Vector3 way)
        {
            const float radius = 1.66f, spring = 2.15f, thick = 0.19f;
            const int rows = 8, posts = 3, bends = 11, columns = posts * 2 + bends;
            Vector3 across = Vector3.Cross(Vector3.up, -way);
            var points = new Vector3[rows, columns];
            int color = _rng.Next(4);
            for (int c = 0; c < columns; c++)
            {
                // From the ground up one side, around, and down the other.
                float turn = Mathf.Clamp01((c - posts) / (bends - 1f)) * Mathf.PI;
                float below = c < posts ? spring * (1f - (float)c / posts) : c >= posts + bends ? spring * (c - posts - bends + 1f) / posts : 0f;
                Vector3 outside = Vector3.up * Mathf.Sin(turn) - across * Mathf.Cos(turn), at = center + Vector3.up * (spring - below) + outside * radius;
                for (int r = 0; r < rows; r++)
                {
                    float angle = r / (rows - 1f) * 2f * Mathf.PI, wave = thick * (0.85f + 0.3f * Bump(at.x * 2f, r % (rows - 1), at.z * 2f + at.y));
                    points[r, c] = at + (way * Mathf.Cos(angle) + outside * Mathf.Sin(angle)) * wave;
                }
                if (at.y < 0.3f) continue;
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 2; i++)
                    {
                        bool flower = _rng.Chance(at.y > spring ? 42 : 20);
                        Vector3 place = at + way * (side * (thick + 0.01f)) + outside * Between(-0.1f, 0.16f) + Vector3.up * Between(-0.15f, 0.15f);
                        Sprig(chunk, place, way * side, Between(0.42f, 0.58f), Greenery.Part(flower ? Greenery.Kind.Blooms : Greenery.Kind.Leaves, flower && _rng.Chance(75) ? color : _rng.Next(4)));
                    }
                if (at.y > spring) AddSprig(chunk, at + outside * thick, outside, Between(0.42f, 0.58f), _rng.Chance(30));
            }
            chunk.Of(_look.Walls[0]).Rough(points);
        }

        // Things to hide behind

        /// <summary>A bench in front of a clipped hedge, pots with water or flowers, or a fountain. The collider is made elsewhere.</summary>
        private void AddParkCover(Chunk chunk, Vector3 at, float wide, Vector3? wall)
        {
            Mesh[] others = wall.HasValue ? _look.Seats : _look.Covers;
            Quaternion turn = Quaternion.LookRotation(wall.HasValue ? -wall.Value : Direction(_rng.Next(4)));
            Matrix4x4 place = Matrix4x4.TRS(at, turn, new Vector3(wide, 1f, wide));
            if (_rng.Chance(34))
            {
                chunk.Of(_look.Trim).Shape(Pick(_look.Planters), place);
                int flowers = 1 + _rng.Next(3);
                for (int i = 0; i < 7; i++)
                {
                    Vector3 spot = i == 6 ? Vector3.zero : Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * (0.33f * wide);
                    Greenery.Tuft(chunk.Of(_look.Plants), at + spot + Vector3.up * 0.64f, Between(0f, 90f), Between(0.5f, 0.62f), _rng.Chance(80) ? flowers : 1 + _rng.Next(3));
                }
                return;
            }
            int chosen = _rng.Next(others.Length);
            chunk.Of(_look.Trim).Shape(others[chosen], place);
            if (!wall.HasValue || chosen != 0) return;
            Vector3 front = -wall.Value, side = Vector3.Cross(Vector3.up, front), back = at - front * 0.4f;
            chunk.Of(_look.Walls[0]).RoundBox(back + Vector3.up * 0.61f, Abs(side) * 1.2f + Abs(front) * 0.4f + Vector3.up * 1.22f, 0.12f);
            for (int i = 0; i < 7; i++) AddSprig(chunk, back + side * Between(-0.5f, 0.5f) + front * 0.16f + Vector3.up * Between(1.02f, 1.2f), (front + Vector3.up).normalized, Between(0.3f, 0.42f), _rng.Chance(25));
        }

        // Landmarks

        /// <summary>One of each, where the maze has no paths or else just outside, as far from each other as possible.</summary>
        private void AddLandmarks()
        {
            var spots = new List<Vector3>();
            for (int cell = 0; cell < Maze.Count; cell++) if (Maze.IsSolid(cell)) spots.Add(Center(cell));
            for (int dir = 0; dir < 4; dir++)
            {
                Vector3 edge = Center(dir % 2 == 0 ? Maze.Cell(Maze.Width / 2, dir == 0 ? Maze.Height - 1 : 0) : Maze.Cell(dir == 1 ? Maze.Width - 1 : 0, Maze.Height / 2));
                spots.Add(edge + Direction(dir) * (Half + 2.6f));
            }
            var heart = new Vector3(Maze.Width * Half, 0f, Maze.Height * Half);
            for (int i = 0; i < _look.Landmarks.Length; i++)
            {
                Vector3 best = spots[0];
                float most = float.MinValue;
                foreach (Vector3 spot in spots)
                {
                    float score = i == 0 ? -(spot - heart).sqrMagnitude : float.MaxValue; // The fountain is close to the middle.
                    foreach (Vector3 other in _landmarks) score = Mathf.Min(score, (spot - other).sqrMagnitude);
                    if (score > most) (best, most) = (spot, score);
                }
                _landmarks.Add(best);
                Vector3 to = heart - best;
                Vector3 look = Mathf.Abs(to.x) > Mathf.Abs(to.z) ? new Vector3(Mathf.Sign(to.x), 0f, 0f) : new Vector3(0f, 0f, to.z < 0f ? -1f : 1f);
                Chunk chunk = ChunkAt(best);
                chunk.Of(_look.Trim).Shape(_look.Landmarks[i], Matrix4x4.TRS(best, Quaternion.LookRotation(look), Vector3.one));
                if (i == 1) chunk.Of(_look.Glow).Light(best + Vector3.up * 5f, 1.8f, LampLight * 0.8f); // The lamp in the pavilion.
            }
        }
    }
}
