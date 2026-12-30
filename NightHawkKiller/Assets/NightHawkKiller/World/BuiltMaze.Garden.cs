using System.Collections.Generic;
using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>
    /// The garden with stone pillars, walls, lamps and landmarks. All of it is only for looking at: the colliders are
    /// the same as those of plain hedges, and what sticks out of a wall is either flat, high up or in the bed at its foot.
    /// </summary>
    public sealed partial class BuiltMaze
    {
        private const float WallFace = WallThickness * 0.5f + 0.03f, CrownHeight = 3.1f, CrownWide = 0.38f, CrownTall = 0.38f;
        private const float PanelSize = 1.6f;

        public static readonly Color LampLight = new Color(1f, 0.62f, 0.2f), CrystalLight = new Color(0.2f, 0.55f, 1f), PortalLight = new Color(0.62f, 0.26f, 1f), KeyLight = new Color(1f, 0.76f, 0.26f);

        private readonly HashSet<int> _pillars = new HashSet<int>(), _panels = new HashSet<int>(), _stoneSides = new HashSet<int>();
        private readonly List<Vector3> _landmarks = new List<Vector3>();

        /// <summary>Where the landmarks stand, if this place has any.</summary>
        public IReadOnlyList<Vector3> Landmarks => _landmarks;

        private bool Stony => _look.Stone != null;

        private int Node(int x, int y) => y * (Maze.Width + 1) + x;

        private bool HasPillar(int along, int line, bool alongX) => _pillars.Contains(alongX ? Node(along, line) : Node(line, along));

        private bool WallEast(int x, int y) => x >= 0 && x < Maze.Width && WallKind(x, y - 1, x, y, 0) != NoWall;

        private bool WallNorth(int x, int y) => y >= 0 && y < Maze.Height && WallKind(x - 1, y, x, y, 1) != NoWall;

        /// <summary>Pillars stand where a hedge ends, and at some of the places where hedges meet.</summary>
        private void PlanStonework(MissionPlan plan)
        {
            for (int y = 0; y <= Maze.Height; y++)
                for (int x = 0; x <= Maze.Width; x++)
                {
                    int walls = (WallEast(x, y) ? 1 : 0) + (WallEast(x - 1, y) ? 1 : 0) + (WallNorth(x, y) ? 1 : 0) + (WallNorth(x, y - 1) ? 1 : 0);
                    bool straight = walls == 2 && (WallEast(x, y) == WallEast(x - 1, y));
                    if (walls > 0 && _rng.Chance(walls == 1 ? 85 : straight ? 10 : 34)) _pillars.Add(Node(x, y));
                }
            // Never where something lies or begins, or a picture would look like a part of it.
            var busy = new HashSet<int>(plan.Medkits) { plan.Entrance, plan.Exit, plan.Blaster };
            busy.UnionWith(plan.AmmoPickups);
            for (int cell = 0; cell < Maze.Count; cell++)
                if (!Maze.IsSolid(cell) && !busy.Contains(cell) && _rng.Chance(12)) _panels.Add(cell);
        }

        /// <summary>A picture in the floor, level with the slabs around it, so that nothing flickers and paint lands on it.</summary>
        private void AddPanel(int cell)
        {
            Vector3 center = Center(cell);
            Chunk chunk = ChunkAt(center);
            MeshBatch floor = chunk.Of(_look.Floor);
            const float rest = (CellSize - PanelSize) * 0.5f, off = (CellSize + PanelSize) * 0.25f;
            for (int side = -1; side <= 1; side += 2)
            {
                floor.Ground(center + Vector3.forward * (side * off), CellSize, rest);
                floor.Ground(center + Vector3.right * (side * off), rest, PanelSize);
            }
            int picture = _rng.Next(4);
            Vector3 way = Direction(_rng.Next(4));
            chunk.Of(_look.Panels).Picture(center, Vector3.Cross(Vector3.up, way) * PanelSize, way * PanelSize, Vector3.up, new Rect((picture & 1) * 0.5f + 0.004f, (picture >> 1) * 0.5f + 0.004f, 0.492f, 0.492f));
        }

        // Walls

        /// <summary>A thick hedge with a round, leafy top, or a wall of hewn stone. A pillar takes the place of its end.</summary>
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
            if ((first || last) && to - from <= 3 && _rng.Chance(34))
            {
                for (int i = from; i < to; i++)
                    for (int side = 0; side < 2; side++)
                    {
                        int x = alongX ? i : line - side, y = alongX ? line - side : i;
                        if (Maze.Inside(x, y)) _stoneSides.Add(Maze.Cell(x, y) * 4 + (alongX ? side == 0 ? 2 : 0 : side == 0 ? 3 : 1));
                    }
                MeshBatch stone = chunk.Of(_look.Stone);
                stone.Box(middle + Vector3.up * 1.54f, Size(shown, 3.08f, WallFace * 2f));
                stone.Box(middle + Vector3.up * 3.17f, Size(shown + 0.04f, 0.2f, 0.64f));
                return;
            }

            chunk.Of(_look.Walls[0]).Sides(middle, along, outward, shown, WallFace * 2f, WallHeight, 0.14f);
            AddCrown(chunk, middle, along, outward, shown + 0.1f);
            for (int side = -1; side <= 1; side += 2) // Leaves grow over the upright corners, where two sides of the picture meet.
                for (int hand = -1; hand <= 1; hand += 2)
                    if (!(side < 0 ? first : last))
                        for (int i = 0; i < 4; i++)
                            AddSprig(chunk, middle + along * (side * (shown * 0.5f - 0.05f)) + outward * (hand * (WallFace - 0.06f)) + Vector3.up * (0.4f + (i + Between(0f, 0.7f)) * 0.6f), (along * side + outward * hand).normalized, Between(0.42f, 0.55f), _rng.Chance(8));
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

        private void Adorn(Chunk chunk, Vector3 face, Vector3 way, int side, bool free)
        {
            Vector3 across = Vector3.Cross(Vector3.up, way), surface = face - way * 0.03f;
            bool stone = _stoneSides.Contains(side);
            int fixture = free && _rng.Chance(stone ? 62 : 17) ? _rng.Next(_look.Fixtures.Length) : -1;
            if (fixture >= 0)
            {
                // The front of a fixture looks along z.
                Vector3 at = surface + across * Between(-0.5f, 0.5f);
                chunk.Of(_look.Trim).Shape(_look.Fixtures[fixture], Matrix4x4.TRS(at, Quaternion.LookRotation(-way), Vector3.one));
                if (fixture == 0) chunk.Of(_look.Glow).Light(at - way * 0.26f + Vector3.up * 1.98f, 0.9f, LampLight * 0.75f);
                if (fixture == 1) chunk.Of(_look.Glow).Light(at - way * 0.1f + Vector3.up * 1.25f, 0.85f, CrystalLight * 0.6f);
            }
            else if (free && _rng.Chance(20)) Ornament(chunk, face + across * Between(-1.4f, 1.4f) - way * 0.19f, way);

            for (int i = 0; i < (stone ? 3 : 4); i++) // The upper edge.
            {
                float angle = Between(-20f, 65f) * Mathf.Deg2Rad;
                Vector3 facing = -way * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle), wall = face + way * (WallThickness * 0.5f) + across * Between(-1.8f, 1.8f);
                if (stone) AddSprig(chunk, face + across * Between(-1.7f, 1.7f) - way * 0.12f + Vector3.up * Between(2.75f, 3.2f), -way, Between(0.4f, 0.6f), _rng.Chance(20));
                else AddSprig(chunk, wall - way * (Mathf.Cos(angle) * CrownWide) + Vector3.up * (CrownHeight + Mathf.Sin(angle) * CrownTall), facing, Between(0.42f, 0.6f), _rng.Chance(9));
            }
            if (fixture >= 0) return;
            for (int i = 0; i < (stone ? 1 : 4); i++) AddSprig(chunk, face + across * Between(-1.8f, 1.8f) - way * 0.075f + Vector3.up * Between(0.35f, 2.6f), -way, Between(0.42f, 0.6f), _rng.Chance(8));
            if (!_rng.Chance(22)) return;
            int color = _rng.Next(4); // A rose climbs up.
            float middle = Between(-1.1f, 1.1f);
            for (int i = 0; i < 10; i++)
            {
                float up = i / 9f;
                Sprig(chunk, face + across * (middle + Between(-0.7f, 0.7f) * (1f - 0.7f * up)) + Vector3.up * (0.45f + up * 2.3f) - way * 0.09f, -way, Between(0.45f, 0.62f), Greenery.Part(Greenery.Kind.Blooms, color));
            }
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
                    float score = i == 0 ? -(spot - heart).sqrMagnitude : float.MaxValue; // The key is close to the middle.
                    foreach (Vector3 other in _landmarks) score = Mathf.Min(score, (spot - other).sqrMagnitude);
                    if (score > most) (best, most) = (spot, score);
                }
                _landmarks.Add(best);
                Vector3 to = heart - best;
                Vector3 look = Mathf.Abs(to.x) > Mathf.Abs(to.z) ? new Vector3(Mathf.Sign(to.x), 0f, 0f) : new Vector3(0f, 0f, to.z < 0f ? -1f : 1f);
                Chunk chunk = ChunkAt(best);
                chunk.Of(_look.Trim).Shape(_look.Landmarks[i], Matrix4x4.TRS(best, Quaternion.LookRotation(look), Vector3.one));
                MeshBatch light = chunk.Of(_look.Glow);
                if (i == 0)
                {
                    light.Light(best + Vector3.up * 4.1f, 1.15f, KeyLight, 15f);
                    light.Light(best + Vector3.up * 5.6f, 2.3f, KeyLight * 0.6f);
                }
                else if (i == 1) foreach (float lamp in new[] { -1.5f, 1.55f }) light.Light(best + look * 0.9f + Vector3.Cross(Vector3.up, look) * lamp + Vector3.up * 3.9f, 1f, LampLight * 0.75f);
                else light.Light(best + look * 0.3f + Vector3.up * 5f, 2.1f, PortalLight * 0.6f);
            }
        }
    }
}
