using System;
using System.Collections.Generic;
using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>Hedges, beds and trees.</summary>
    public sealed partial class BuiltMaze
    {
        private const float KerbWidth = 0.07f, BedHeight = 0.03f;

        private bool Wild => _look.Style == BuildStyle.Jungle;

        private void AddHedge(Chunk chunk, Vector3 center, float length, Func<float, float, float, Vector3> size)
        {
            Vector3 leafy = size(length, WallHeight, WallThickness) + new Vector3(0.06f, 0.1f, 0.06f), middle = center + Vector3.up * (WallHeight * 0.5f);
            chunk.Of(_look.Walls[0]).RoundBox(middle, leafy, 0.17f);
            Collide(chunk, middle, leafy); // Exactly as thick as it looks, or paint would land inside the leaves.
            // Leaves grow over the upright corners, where two sides of the picture meet.
            for (int corner = 0; corner < 4; corner++)
                for (int i = 0; i < 6; i++)
                {
                    float end = corner < 2 ? 1f : -1f, side = corner % 2 == 0 ? 1f : -1f;
                    Vector3 way = size(end, 0f, side).normalized;
                    Vector3 edge = size(end * (length * 0.5f - 0.07f), 0f, side * (WallThickness * 0.5f - 0.05f));
                    AddSprig(chunk, center + edge + Vector3.up * (0.25f + (i + Between(0f, 0.7f)) * (WallHeight - 0.4f) / 6f), way, Between(0.4f, 0.55f) * (Wild ? 1.4f : 1f), _rng.Chance(8));
                }
            Vector3 start = center - size(length * 0.5f - 0.2f, 0f, 0f);
            if (!Wild && _rng.Chance(30)) // Clipped balls sit on some corners, where a hedge begins.
            {
                Vector3 top = start + Vector3.up * (WallHeight + 0.04f);
                chunk.Of(_look.Trim).Shape(Pick(_look.Toppers), Matrix4x4.Translate(top));
                Leaves(chunk, top + Vector3.up * 0.3f, 0.3f, 0.5f, 0);
            }
        }

        // Things on the walls

        private void DecorateWalls(MissionPlan plan)
        {
            var taken = new HashSet<int>();
            foreach (Obstacle o in plan.Obstacles) if (o.Kind == ObstacleKind.AgainstWall) taken.Add(o.Cell * 4 + o.Dir);

            for (int cell = 0; cell < Maze.Count; cell++)
            {
                if (Maze.IsSolid(cell)) continue;
                for (int dir = 0; dir < 4; dir++)
                {
                    if (Maze.Linked(cell, dir)) continue;
                    Vector3 way = Direction(dir);
                    Vector3 face = Center(cell) + way * ((CellSize - WallThickness) * 0.5f);
                    Chunk chunk = ChunkAt(Center(cell));
                    bool free = !taken.Contains(cell * 4 + dir);
                    switch (_look.Style)
                    {
                        case BuildStyle.Hedge when Stony: Adorn(chunk, face, way, free); break;
                        case BuildStyle.Hedge:
                        case BuildStyle.Jungle: Overgrow(chunk, face, way, free); break;
                        case BuildStyle.Rock: Weather(chunk, face, way, free); break;
                        default: Furnish(chunk, face, way, HouseAt(Maze.X(cell) + MazeLayout.DeltaX(dir), Maze.Y(cell) + MazeLayout.DeltaY(dir)), free); break;
                    }
                }
            }
        }

        private void Overgrow(Chunk chunk, Vector3 face, Vector3 way, bool free)
        {
            Vector3 across = Vector3.Cross(Vector3.up, way);
            // A few stones in the bed, but never in the way.
            if (free && _rng.Chance(14)) Ornament(chunk, face + across * Between(-1.4f, 1.4f) - way * 0.19f, way);
            for (int i = 0; i < (Wild ? 11 : 9); i++)
            {
                bool top = i >= 5;
                Vector3 at = face + across * Between(-1.9f, 1.9f) + Vector3.up * (top ? WallHeight + Between(-0.35f, Wild ? 0.25f : -0.2f) : Between(0.35f, 2.8f));
                AddSprig(chunk, at + way * -0.075f, -way, Wild ? Between(0.62f, 1.05f) : Between(0.42f, 0.62f), _rng.Chance(Wild ? 13 : 7));
            }
            if (Wild)
            {
                // Trees and palms stand half in the thicket, and their crowns hang over the trail.
                if (free && _rng.Chance(24)) Plant(face + across * Between(-1.3f, 1.3f) - way * 0.02f, Between(0.95f, 1.3f));
                if (free && _rng.Chance(50)) // A large plant that reaches out of the thicket.
                    Greenery.Tuft(chunk.Of(_look.Plants), face + across * Between(-1.5f, 1.5f) - way * 0.12f, Between(0f, 90f), Between(0.95f, 1.45f), _rng.Next(4));
                return;
            }
            if (!_rng.Chance(24)) return;
            // A rose climbs up the hedge.
            int color = _rng.Next(4);
            float middle = Between(-1.2f, 1.2f);
            for (int i = 0; i < 12; i++) // Wide at the bottom, narrow at the top.
            {
                float up = i / 11f;
                Sprig(chunk, face + across * (middle + Between(-0.75f, 0.75f) * (1f - 0.7f * up)) + Vector3.up * (0.45f + up * 2.3f) - way * 0.09f, -way, Between(0.45f, 0.62f), Greenery.Part(Greenery.Kind.Blooms, color));
            }
        }

        private void Ornament(Chunk chunk, Vector3 foot, Vector3 way) =>
            chunk.Of(_look.Trim).Shape(Pick(_look.Ornaments), Matrix4x4.TRS(foot + Vector3.up * BedHeight, Quaternion.LookRotation(-way) * Quaternion.Euler(0f, Between(-35f, 35f), 0f), Vector3.one * Between(0.85f, 1.2f)));

        /// <summary>What lies along the foot of every wall: grass and flowers, moss and ferns, or a pavement. Nothing to bump into.</summary>
        private void AddBeds()
        {
            float bed = _look.BedWidth;
            bool paved = _look.Style == BuildStyle.Street, natural = Wild || _look.Style == BuildStyle.Rock;
            float height = paved ? 0.07f : BedHeight, kerb = paved ? 0.12f : KerbWidth;
            bool Wall(int cell, int dir) => !Maze.Linked(cell, dir);

            void Edge(Chunk chunk, Vector3 from, Vector3 to, Vector3 outward)
            {
                if (_look.Edging != null) chunk.Of(_look.Edging).Kerb(from, to, outward, kerb, paved ? 0.075f : 0.055f);
            }

            void Grow(Chunk chunk, Vector3 foot, int flowers)
            {
                if (paved) return;
                float size = Wild ? Between(0.42f, 0.85f) : Between(0.24f, 0.46f);
                int picture = Wild ? _rng.Next(4) : _rng.Chance(50) ? flowers : Greenery.PlainGrass;
                if (Stony && picture != Greenery.PlainGrass) size *= 1.35f; // Garden flowers are larger than wild ones.
                Greenery.Tuft(chunk.Of(_look.Plants), foot + Vector3.up * (height - 0.01f), Between(0f, 90f), size, picture);
            }

            for (int cell = 0; cell < Maze.Count; cell++)
            {
                if (Maze.IsSolid(cell)) continue;
                Vector3 center = Center(cell);
                Chunk chunk = ChunkAt(center);
                MeshBatch lawn = chunk.Of(_look.Lawn);
                for (int dir = 0; dir < 4; dir++)
                {
                    int next = dir + 1 & 3, before = dir + 3 & 3;
                    Vector3 way = Direction(dir), side = Direction(next);
                    // A little higher in one direction, so that two beds never flicker where they cross.
                    Vector3 lift = Vector3.up * (height + (dir % 2) * 0.002f);
                    if (Wall(cell, dir))
                    {
                        lawn.Ground(center + way * (Half - bed * 0.5f) + lift, Mathf.Abs(way.x) > 0.5f ? bed : CellSize, Mathf.Abs(way.x) > 0.5f ? CellSize : bed);
                        // Where two beds meet in a corner, only one of the rows has the corner stone.
                        float to = Wall(cell, next) ? Half - bed : Half, from = Wall(cell, before) ? Half - bed - kerb : Half;
                        Vector3 edge = center + way * (Half - bed);
                        Edge(chunk, edge - side * from, edge + side * to, -way);
                        int flowers = _rng.Chance(Stony ? 72 : 55) ? 1 + _rng.Next(3) : Greenery.PlainGrass;
                        for (int i = 0; i < (natural ? 7 : 9); i++)
                            Grow(chunk, center + way * (Half - Between(0.27f, Mathf.Max(0.47f, bed - 0.12f))) + side * ((i + Between(0f, 1f)) / (natural ? 7f : 9f) * 3.5f - 1.75f), flowers);
                    }
                    else if (!Wall(cell, next) && (Wall(Maze.Neighbor(cell, dir), next) || Wall(Maze.Neighbor(cell, next), dir)))
                    {
                        // The end of a wall reaches into this corner, and the bed goes around it.
                        Vector3 corner = center + (way + side) * Half;
                        lawn.Ground(corner - (way + side) * (bed * 0.5f) + lift, bed, bed);
                        Edge(chunk, corner - way * bed - side * (bed + kerb), corner - way * bed, -way);
                        Edge(chunk, corner - side * bed - way * bed, corner - side * bed, -side);
                        for (int i = 0; i < 2; i++)
                            Grow(chunk, corner - way * (i == 0 ? 0.42f : Between(0.1f, 0.4f)) - side * (i == 0 ? Between(0.1f, 0.4f) : 0.42f), Greenery.PlainGrass);
                    }
                }
            }
        }

        /// <summary>Creepers that hang from one side of a trail to the other.</summary>
        private void AddCreepers()
        {
            for (int cell = 0; cell < Maze.Count; cell++)
                for (int dir = 0; dir < 2; dir++)
                {
                    if (Maze.IsSolid(cell) || Maze.Linked(cell, dir) || Maze.Linked(cell, dir + 2) || !_rng.Chance(45)) continue;
                    Chunk chunk = ChunkAt(Center(cell));
                    Vector3 across = Direction(dir), along = Direction(dir + 1);
                    float start = Between(-1.6f, 1.6f), slant = Between(-1f, 1f), low = Between(2.35f, 2.75f);
                    Vector3 On(float t) => Center(cell) + across * (t * (Half - 0.1f)) + along * (start + slant * t) + Vector3.up * (low + 0.8f * t * t);
                    const int parts = 10;
                    for (int i = 0; i < parts; i++)
                    {
                        Vector3 a = On(i * 2f / parts - 1f), b = On((i + 1f) * 2f / parts - 1f);
                        chunk.Of(_look.Trim).Block(new Color(0.36f, 0.31f, 0.2f), (a + b) * 0.5f, new Vector3(0.045f, 0.045f, Vector3.Distance(a, b) * 1.05f), Quaternion.LookRotation(b - a));
                        if (i % 2 == 0) Sprig(chunk, a + Vector3.down * 0.16f, along, Between(0.4f, 0.62f), Greenery.Part(_rng.Chance(16) ? Greenery.Kind.Blooms : Greenery.Kind.Leaves, _rng.Next(4)));
                    }
                }
        }

        // Trees

        private void Plant(Vector3 at, float size)
        {
            if (Stony && _landmarks.Exists(l => (l - at).sqrMagnitude < 16f)) return;
            Chunk chunk = ChunkAt(at);
            if (Stony) // Pink ones in blossom, orange ones, and green ones.
            {
                int roll = _rng.Next(100), kind = roll < 34 ? 0 : roll < 52 ? 1 : -1;
                Greenery.Tree(chunk.Of(_look.Foliage), chunk.Of(kind < 0 ? _look.Crown : _look.Blossom[kind]), chunk.Of(_look.Trim), _look.Tree, at, Between(0f, 360f), size * 1.12f, true, Between, kind < 0 ? 0 : 2 + kind);
                return;
            }
            if (Wild && _rng.Chance(35)) Greenery.Palm(chunk.Of(_look.Foliage), chunk.Of(_look.Trim), at, Between(5f, 7f), Between);
            else Greenery.Tree(chunk.Of(_look.Foliage), chunk.Of(_look.Crown), chunk.Of(_look.Trim), _look.Tree, at, Between(0f, 360f), size * (Wild ? 1.35f : 1f), !Wild, Between);
        }

        /// <summary>Trees behind the hedges: around the maze, and where it has no paths.</summary>
        private void AddTrees()
        {
            for (int cell = 0; cell < Maze.Count; cell++)
            {
                if (Maze.IsSolid(cell))
                {
                    if (_rng.Chance(Wild ? 75 : 40)) Plant(Center(cell) + new Vector3(Between(-0.4f, 0.4f), 0f, Between(-0.4f, 0.4f)), Between(0.85f, 1.3f));
                    continue;
                }
                for (int dir = 0; dir < 4; dir++)
                    if (Maze.Neighbor(cell, dir) < 0 && _rng.Chance(Wild ? 75 : 50))
                        Plant(Center(cell) + Direction(dir) * (Half + Between(2.4f, 4.5f)) + Direction(dir + 1 & 3) * Between(-1.6f, 1.6f), Between(0.85f, 1.3f));
            }
        }

        /// <summary>A tuft of leaves at a slight angle to the surface, so a hedge never looks like a box.</summary>
        private void AddSprig(Chunk chunk, Vector3 at, Vector3 facing, float size, bool flowers) =>
            Sprig(chunk, at, facing, size, Greenery.Part(flowers ? Greenery.Kind.Blooms : Greenery.Kind.Leaves, _rng.Next(4)));

        private void Sprig(Chunk chunk, Vector3 at, Vector3 facing, float size, Rect part)
        {
            Quaternion turn = Quaternion.LookRotation(-facing) * Quaternion.Euler(Between(-16f, 16f), Between(-16f, 16f), _rng.Next(360));
            chunk.Of(_look.Plants).Picture(at, turn * Vector3.right * size, turn * Vector3.up * size, facing, part);
        }

        /// <summary>Covers a round bush with leaves, all around and on top.</summary>
        private void Leaves(Chunk chunk, Vector3 middle, float radius, float size, int flowering)
        {
            for (int i = 0; i < 20; i++)
            {
                Vector3 way = Quaternion.Euler(i < 7 ? 14f : i < 14 ? -18f : i < 19 ? -52f : -90f, i < 14 ? i * 51.4f + (i < 7 ? 0f : 26f) : i * 72f, 0f) * Vector3.forward;
                AddSprig(chunk, middle + way * radius, way, size * Between(0.85f, 1.1f), _rng.Chance(flowering));
            }
        }
    }
}
