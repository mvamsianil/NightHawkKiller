using System.Collections.Generic;
using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>Houses, shops and what hangs on their fronts. Nothing sticks out far enough to be walked into below head height.</summary>
    public sealed partial class BuiltMaze
    {
        private const float WallHalf = WallThickness * 0.5f;

        private static Color Paint(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        private static readonly Color RoofDark = Paint(84, 88, 92), Lime = Paint(228, 224, 214), Cream = Paint(240, 228, 204), PostWood = Paint(150, 112, 78),
            White = Paint(240, 240, 236), Stone = Paint(168, 166, 160), Lacquer = Paint(166, 44, 36), DarkRed = Paint(110, 34, 30), Gold = Paint(224, 178, 78),
            Paper = Paint(244, 232, 200), Night = Paint(58, 48, 44), Glass = Paint(116, 150, 172), GlassLight = Paint(178, 206, 218), Iron = Paint(62, 66, 72), Yellow = Paint(238, 196, 70);
        private static readonly Color[] Bands = { Paint(178, 92, 62), Paint(62, 120, 132), Paint(150, 74, 88), Paint(196, 142, 62), Paint(84, 112, 82) };
        private static readonly Color[] Cloths = { Paint(206, 60, 74), Paint(236, 150, 48), Paint(38, 130, 142), Paint(126, 66, 140), Paint(232, 190, 66), Paint(66, 138, 82), Paint(212, 88, 138) };
        private static readonly Color[] Doors = { Paint(150, 50, 44), Paint(44, 84, 110), Paint(66, 96, 74), Paint(120, 80, 52), Paint(226, 178, 70) };
        private static readonly Color[] Gables = { Paint(236, 234, 226), Paint(204, 214, 214), Paint(232, 220, 190), Paint(190, 204, 186) };

        private struct House { public int X, Y, Width, Height; }

        private readonly List<House> _houses = new List<House>();
        private int[] _houseAt;
        private int[,] _border;

        /// <summary>Joins the closed cells to houses, and lines the outside of the maze with more of them.</summary>
        private void FindHouses()
        {
            _houseAt = new int[Maze.Count];
            _border = new int[4, Mathf.Max(Maze.Width, Maze.Height)];
            for (int i = 0; i < _houseAt.Length; i++) _houseAt[i] = Divider;
            for (int dir = 0; dir < 4; dir++) for (int i = 0; i < _border.GetLength(1); i++) _border[dir, i] = Divider;
            if (_look.Leafy || _look.Style == BuildStyle.Rock) return;

            bool Free(int x, int y) => Maze.Inside(x, y) && Maze.IsSolid(Maze.Cell(x, y)) && _houseAt[Maze.Cell(x, y)] == Divider;
            for (int cell = 0; cell < Maze.Count; cell++)
            {
                var house = new House { X = Maze.X(cell), Y = Maze.Y(cell), Width = 1, Height = 1 };
                if (!Free(house.X, house.Y)) continue;
                while (house.Width < 3 && Free(house.X + house.Width, house.Y)) house.Width++;
                bool Row(int y)
                {
                    for (int x = 0; x < house.Width; x++) if (!Free(house.X + x, y)) return false;
                    return true;
                }
                while (house.Height < 3 && Row(house.Y + house.Height)) house.Height++;
                for (int y = 0; y < house.Height; y++) for (int x = 0; x < house.Width; x++) _houseAt[Maze.Cell(house.X + x, house.Y + y)] = _houses.Count;
                _houses.Add(house);
            }
            for (int dir = 0; dir < 4; dir++)
            {
                bool alongX = MazeLayout.DeltaX(dir) == 0;
                int length = alongX ? Maze.Width : Maze.Height;
                for (int i = 0; i < length;)
                {
                    int size = Mathf.Min(_rng.Range(2, 3), length - i);
                    if (_look.Style == BuildStyle.Market || _rng.Chance(68))
                    {
                        for (int k = 0; k < size; k++) _border[dir, i + k] = _houses.Count;
                        int beyond = MazeLayout.DeltaX(dir) + MazeLayout.DeltaY(dir) > 0 ? (alongX ? Maze.Height : Maze.Width) : -1;
                        _houses.Add(alongX ? new House { X = i, Y = beyond, Width = size, Height = 1 } : new House { X = beyond, Y = i, Width = 1, Height = size });
                    }
                    i += size;
                }
            }
        }

        private int HouseAt(int x, int y)
        {
            if (Maze.Inside(x, y)) return _houseAt[Maze.Cell(x, y)];
            int dx = x < 0 ? -1 : x >= Maze.Width ? 1 : 0, dy = y < 0 ? -1 : y >= Maze.Height ? 1 : 0;
            for (int dir = 0; dir < 4; dir++) if (MazeLayout.DeltaX(dir) == dx && MazeLayout.DeltaY(dir) == dy) return _border[dir, dx == 0 ? x : y];
            return Divider;
        }

        // Working on one front at a time: x to the right, y up, and outwards from the wall.

        private MeshBatch _trim;
        private Chunk _chunk;
        private Vector3 _front;
        private Quaternion _facing;

        private void Face(Chunk chunk, Vector3 foot, Vector3 into)
        {
            _chunk = chunk;
            _trim = chunk.Of(_look.Trim);
            _front = foot;
            _facing = Quaternion.LookRotation(into);
        }

        private Vector3 At(float x, float y, float o) => _front + _facing * new Vector3(x, y, -o);
        private void Bar(Color color, float x, float y, float o, float width, float height, float depth) => _trim.Block(color, At(x, y, o), new Vector3(width, height, depth), _facing);

        private void Pane(Color color, float x, float y, float o, float width, float height) =>
            _trim.Sheet(color, At(x - width / 2f, y - height / 2f, o), At(x + width / 2f, y - height / 2f, o), At(x + width / 2f, y + height / 2f, o), At(x - width / 2f, y + height / 2f, o));

        private void Thing(Mesh shape, float x, float y, float o, float turn, float size = 1f) =>
            _trim.Shape(shape, Matrix4x4.TRS(At(x, y, o), _facing * Quaternion.Euler(0f, turn, 0f), Vector3.one * size));

        private void Frame(Color color, float x, float y, float width, float height, float bar, float depth)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Bar(color, x + side * (width - bar) * 0.5f, y, depth * 0.5f, bar, height, depth);
                Bar(color, x, y + side * (height - bar) * 0.5f, depth * 0.5f, width - bar * 2f, bar, depth);
            }
        }

        private void Furnish(Chunk chunk, Vector3 face, Vector3 way, int house, bool free)
        {
            Face(chunk, face, way);
            if (_look.Style == BuildStyle.Courtyard) CourtyardFront(house, free);
            else if (_look.Style == BuildStyle.Market) MarketFront(house, free);
            else StreetFront(house, free);
        }

        // Courtyards

        private void CourtyardFront(int house, bool free)
        {
            int kind = _rng.Next(100);
            if (house < 0)
            {
                if (kind < 24) Lattice(0f, 1.85f, 1.3f, 1.1f, Stone);
                else if (kind < 50 && free) Greenery.Canes(_chunk.Of(_look.Foliage), _trim, At(Between(-0.8f, 0.8f), 0f, 0.2f), 0.13f, 3.1f, 5, Between);
                else if (kind < 66) Lantern(Between(-1f, 1f), 2.45f);
                else if (kind < 84 && free) PotAt(Between(-1.3f, 1.3f));
                return;
            }
            foreach (float x in new[] { -1.62f, 1.62f }) // Columns under the eaves.
            {
                Bar(Lacquer, x, 1.6f, 0.07f, 0.17f, 3.1f, 0.14f);
                Bar(Stone, x, 0.1f, 0.1f, 0.28f, 0.2f, 0.2f);
            }
            Bar(DarkRed, 0f, 3.02f, 0.08f, 3.2f, 0.2f, 0.16f);
            for (int i = -3; i <= 3; i++) Bar(i % 2 == 0 ? Gold : Paint(58, 116, 120), i * 0.44f, 3.02f, 0.17f, 0.2f, 0.1f, 0.03f);
            if (kind < 42) // A double door with a step in front of it.
            {
                Bar(Stone, 0f, 0.05f, 0.16f, 1.7f, 0.1f, 0.32f);
                Frame(DarkRed, 0f, 1.25f, 1.6f, 2.4f, 0.14f, 0.12f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Bar(Lacquer, side * 0.33f, 1.2f, 0.03f, 0.64f, 2.2f, 0.06f);
                    Bar(Gold, side * 0.12f, 1.2f, 0.08f, 0.07f, 0.16f, 0.05f);
                    for (int row = 0; row < 3; row++) for (int c = 0; c < 2; c++) Pane(Gold, side * (0.24f + c * 0.24f), 1.62f + row * 0.24f, 0.064f, 0.07f, 0.07f);
                    Lantern(side * 1.12f, 2.42f);
                }
            }
            else
            {
                Lattice(0f, 1.75f, 2.1f, 1.35f, DarkRed);
                if (free && kind < 70) PotAt(Between(-1.2f, 1.2f));
            }
        }

        private void Lattice(float x, float y, float width, float height, Color frame)
        {
            Frame(frame, x, y, width + 0.2f, height + 0.2f, 0.12f, 0.1f);
            Pane(frame == Stone ? Paint(150, 170, 150) : Paper, x, y, 0.012f, width, height);
            Color bar = frame == Stone ? Paint(70, 74, 76) : DarkRed;
            int columns = Mathf.RoundToInt(width / 0.3f);
            for (int i = 1; i < columns; i++) Bar(bar, x + (i / (float)columns - 0.5f) * width, y, 0.03f, 0.035f, height, 0.03f);
            foreach (float up in new[] { -0.28f, 0.28f }) Bar(bar, x, y + up * height, 0.035f, width, 0.035f, 0.03f);
        }

        private void Lantern(float x, float y)
        {
            Bar(Iron, x, y + 0.42f, 0.14f, 0.03f, 0.03f, 0.28f);
            Thing(_look.Goods[0], x, y, 0.24f, Between(0f, 90f));
        }

        private void PotAt(float x)
        {
            Thing(Pick(_look.Ornaments), x, 0f, 0.2f, Between(-30f, 30f));
            for (int i = 0; i < 5; i++) Sprig(_chunk, At(x + Between(-0.1f, 0.1f), 0.42f + Between(0f, 0.16f), 0.2f + Between(-0.05f, 0.08f)), _facing * new Vector3(Between(-0.5f, 0.5f), 0.4f, -1f).normalized, Between(0.28f, 0.4f), Greenery.Part(_rng.Chance(45) ? Greenery.Kind.Blooms : Greenery.Kind.Leaves, _rng.Next(4)));
        }

        // The market

        private void MarketFront(int house, bool free)
        {
            int kind = _rng.Next(100);
            if (house < 0 && kind >= 45)
            {
                if (kind < 78) Hangings();
                else if (kind < 90 && free) Baskets(Between(-0.8f, 0.8f));
                return;
            }
            Color cloth = Pick(Cloths), door = Pick(Doors);
            if (house >= 0 && kind < 22) // A house door between two carved posts.
            {
                Bar(Stone, 0f, 0.06f, 0.15f, 1.5f, 0.12f, 0.3f);
                Frame(Cream, 0f, 1.25f, 1.5f, 2.5f, 0.18f, 0.12f);
                Bar(door, 0f, 1.15f, 0.03f, 1.14f, 2.2f, 0.06f);
                foreach (float y in new[] { 0.7f, 1.6f }) for (int side = -1; side <= 1; side += 2) Bar(door * 0.82f, side * 0.28f, y, 0.07f, 0.4f, 0.7f, 0.03f);
                Thing(_look.Goods[0], 0f, 2.42f, 0.15f, 0f); // Flowers over the door.
                Shutters(-1.3f, 1.7f, door);
                Shutters(1.3f, 1.7f, door);
                return;
            }
            // A shop: a dark opening, a counter full of goods, and an awning.
            Pane(Night, 0f, 1.35f, 0.012f, 2.9f, 2.1f);
            Frame(house < 0 ? PostWood : Cream, 0f, 1.35f, 3.1f, 2.3f, 0.14f, 0.09f);
            if (house >= 0)
            {
                Bar(Paint(118, 86, 60), 0f, 1.95f, 0.05f, 2.7f, 0.05f, 0.08f); // A shelf with jars and bolts of cloth.
                for (int i = 0; i < 8; i++) Bar(Pick(Cloths), -1.15f + i * 0.33f, 2.06f, 0.05f, Between(0.16f, 0.27f), Between(0.14f, 0.26f), 0.07f);
                Bar(cloth, 0f, 2.86f, 0.05f, 3.1f, 0.42f, 0.08f); // The sign, with a pattern on it.
                for (int i = -4; i <= 4; i++) Bar(Paper, i * 0.33f, 2.86f, 0.095f, i % 2 == 0 ? 0.2f : 0.1f, i % 2 == 0 ? 0.08f : 0.2f, 0.02f);
            }
            if (free)
            {
                Bar(PostWood, 0f, 0.4f, 0.17f, 2.6f, 0.8f, 0.3f);
                Bar(cloth, 0f, 0.62f, 0.325f, 2.62f, 0.34f, 0.02f);
                for (int i = 0; i < 4; i++) Thing(_look.Goods[1 + _rng.Next(_look.Goods.Length - 1)], -0.96f + i * 0.64f, 0.8f, 0.17f, _rng.Next(4) * 90f);
            }
            Awning(cloth, 3.2f, 2.62f, 2.28f, 0.85f);
        }

        private void Awning(Color cloth, float width, float high, float low, float depth)
        {
            const int stripes = 9;
            for (int i = 0; i < stripes; i++)
            {
                float a = (i / (float)stripes - 0.5f) * width, b = ((i + 1f) / stripes - 0.5f) * width;
                Color color = i % 2 == 0 ? cloth : Paper;
                _trim.Sheet(color, At(a, low, depth), At(b, low, depth), At(b, high, 0.05f), At(a, high, 0.05f), true);
                _trim.Sheet(color, At(a, low - 0.17f, depth), At(b, low - 0.17f, depth), At(b, low, depth), At(a, low, depth), true);
            }
            for (int side = -1; side <= 1; side += 2) Bar(Iron, side * (width * 0.5f - 0.03f), low, depth * 0.5f, 0.03f, 0.03f, depth);
        }

        /// <summary>Lengths of cloth for sale, on a rail.</summary>
        private void Hangings()
        {
            Bar(PostWood, 0f, 2.66f, 0.12f, 3f, 0.05f, 0.05f);
            foreach (float x in new[] { -1.4f, 1.4f }) Bar(PostWood, x, 2.66f, 0.06f, 0.05f, 0.05f, 0.12f);
            for (float x = -1.35f; x < 1.2f;)
            {
                float width = Between(0.42f, 0.7f), bottom = Between(0.7f, 1.3f), sway = Between(0.02f, 0.07f);
                Color color = Pick(Cloths), edge = Color.Lerp(color, Gold, 0.65f);
                _trim.Sheet(color, At(x, bottom, 0.1f + sway), At(x + width, bottom, 0.1f - sway), At(x + width, 2.68f, 0.13f), At(x, 2.68f, 0.13f), true);
                _trim.Sheet(edge, At(x, bottom, 0.108f + sway), At(x + width, bottom, 0.108f - sway), At(x + width, bottom + 0.16f, 0.113f - sway), At(x, bottom + 0.16f, 0.113f + sway));
                x += width + 0.06f;
            }
        }

        private void Baskets(float x)
        {
            for (int i = 0; i < 2; i++) Thing(Pick(_look.Ornaments), x + i * 0.42f, 0f, 0.2f, Between(0f, 90f));
        }

        private void Shutters(float x, float y, Color color)
        {
            Frame(Cream, x, y, 0.66f, 1.1f, 0.08f, 0.08f);
            Pane(Night, x, y, 0.015f, 0.52f, 0.96f);
            for (int side = -1; side <= 1; side += 2) Bar(color, x + side * 0.13f, y, 0.04f, 0.23f, 0.94f, 0.04f);
        }

        // The town

        private void StreetFront(int house, bool free)
        {
            int kind = _rng.Next(100);
            if (house < 0)
            {
                if (free && kind < 26) Thing(Pick(_look.Ornaments), Between(-1.2f, 1.2f), 0.07f, 0.19f, 0f);
                else if (free && kind < 34) Thing(_look.Goods[0], 0f, 0.07f, 0.14f, 0f);
                return;
            }
            Material wall = WallOf(house);
            bool brick = wall == _look.Walls[1];
            Color door = Doors[(house * 7 + 3) % Doors.Length];
            if (brick && kind < 45) // A shop with a wide window.
            {
                Frame(door, 0.55f, 1.4f, 2.3f, 1.9f, 0.1f, 0.1f);
                Pane(Glass, 0.55f, 1.4f, 0.014f, 2.1f, 1.7f);
                _trim.Sheet(GlassLight, At(0.2f, 0.56f, 0.018f), At(0.55f, 0.56f, 0.018f), At(1.15f, 2.24f, 0.018f), At(0.8f, 2.24f, 0.018f));
                Bar(door, 0.55f, 0.3f, 0.05f, 2.3f, 0.36f, 0.1f);
                FrontDoor(-1.2f, door);
                Awning(door, 3.4f, 2.72f, 2.42f, 0.7f);
                return;
            }
            if (kind < 45 || kind < 62 && !brick)
            {
                FrontDoor(-0.75f, door);
                Bar(White, -0.75f, 2.5f, 0.22f, 1.5f, 0.1f, 0.44f); // A small roof over the door.
                SashWindow(0.95f, 1.65f, door, !brick);
                if (free && _rng.Chance(45)) Thing(Pick(_look.Ornaments), 1f, 0.07f, 0.19f, 0f);
                return;
            }
            SashWindow(-0.95f, 1.65f, door, !brick);
            SashWindow(0.95f, 1.65f, door, !brick);
            if (!free) return;
            if (_rng.Chance(30)) Thing(Pick(_look.Ornaments), 0f, 0.07f, 0.19f, 0f);
            else if (_rng.Chance(30)) Thing(_look.Goods[0], 0f, 0.07f, 0.14f, 0f);
            else // Shrubs under the windows.
                for (int i = 0; i < 9; i++) Sprig(_chunk, At(-1.5f + i * 0.375f, Between(0.22f, 0.42f), Between(0.06f, 0.16f)), _facing * new Vector3(0f, 0.3f, -1f), Between(0.44f, 0.6f), Greenery.Part(_rng.Chance(18) ? Greenery.Kind.Blooms : Greenery.Kind.Leaves, _rng.Next(4)));
        }

        private void FrontDoor(float x, Color color)
        {
            Bar(Stone, x, 0.09f, 0.16f, 1.2f, 0.18f, 0.32f);
            Frame(White, x, 1.27f, 1.12f, 2.2f, 0.11f, 0.09f);
            Bar(color, x, 1.2f, 0.03f, 0.9f, 2.04f, 0.05f);
            Pane(GlassLight, x, 1.9f, 0.058f, 0.56f, 0.36f);
            foreach (float y in new[] { 0.62f, 1.3f }) Bar(color * 0.84f, x, y, 0.06f, 0.56f, 0.42f, 0.02f);
            Bar(Gold, x + 0.34f, 1.12f, 0.08f, 0.06f, 0.06f, 0.06f);
        }

        private void SashWindow(float x, float y, Color shutters, bool withShutters)
        {
            Frame(White, x, y, 1.02f, 1.36f, 0.09f, 0.08f);
            Pane(Glass, x, y, 0.014f, 0.86f, 1.2f);
            _trim.Sheet(GlassLight, At(x - 0.36f, y - 0.5f, 0.018f), At(x - 0.12f, y - 0.5f, 0.018f), At(x + 0.3f, y + 0.55f, 0.018f), At(x + 0.06f, y + 0.55f, 0.018f));
            Bar(White, x, y, 0.035f, 0.86f, 0.05f, 0.05f);
            Bar(White, x, y, 0.03f, 0.035f, 1.2f, 0.03f);
            Bar(White, x, y - 0.72f, 0.08f, 1.16f, 0.07f, 0.16f);
            if (!withShutters) return;
            for (int side = -1; side <= 1; side += 2) Bar(shutters, x + side * 0.67f, y, 0.03f, 0.28f, 1.34f, 0.05f);
        }

        /// <summary>Yellow lines in the middle of the road, and stripes to cross it where streets meet.</summary>
        private void AddRoadMarks()
        {
            for (int cell = 0; cell < Maze.Count; cell++)
            {
                if (Maze.IsSolid(cell)) continue;
                MeshBatch trim = ChunkAt(Center(cell)).Of(_look.Trim);
                int ways = 0;
                for (int dir = 0; dir < 4; dir++) if (Maze.Linked(cell, dir)) ways++;
                for (int dir = 0; dir < 4; dir++)
                {
                    if (!Maze.Linked(cell, dir)) continue;
                    Vector3 way = Direction(dir), side = Direction(dir + 1 & 3), middle = Center(cell) + Vector3.up * 0.012f;
                    void Mark(Color color, Vector3 at, float length, float width) =>
                        trim.Sheet(color, at - way * length / 2f - side * width / 2f, at - way * length / 2f + side * width / 2f, at + way * length / 2f + side * width / 2f, at + way * length / 2f - side * width / 2f);
                    if (ways < 3) Mark(Yellow, middle + way * 1.15f, 1f, 0.11f);
                    else if (!Maze.Linked(cell, dir + 1 & 3) && !Maze.Linked(cell, dir + 3 & 3) || (cell * 7 + dir) % 3 == 0)
                        for (int i = -2; i <= 2; i++) Mark(White, middle + way * 1.45f + side * (i * 0.5f), 0.8f, 0.26f);
                }
            }
        }

        // Above the fronts

        private void AddHouses()
        {
            for (int number = 0; number < _houses.Count; number++)
            {
                House house = _houses[number];
                var center = new Vector3((house.X + house.Width * 0.5f) * CellSize, 0f, (house.Y + house.Height * 0.5f) * CellSize);
                var size = new Vector3(house.Width * CellSize + WallThickness, 0f, house.Height * CellSize + WallThickness);
                Chunk chunk = ChunkAt(center);
                switch (_look.Style)
                {
                    case BuildStyle.Courtyard:
                        Gable(chunk, center, size, 3.1f, 0.5f, 0.42f, true, Lime);
                        if (Mathf.Min(size.x, size.z) > 4f && _rng.Chance(34)) // A second floor, further back.
                        {
                            Vector3 small = size - new Vector3(1.5f, 0f, 1.5f);
                            Storey(chunk, number, house, center, small, 3.2f, 5.9f);
                            Gable(chunk, center, small, 5.9f, 0.62f, 0.5f, true, Lime);
                        }
                        break;
                    case BuildStyle.Market:
                        float top = _rng.Chance(40) ? 8.6f : 6f;
                        Storey(chunk, number, house, center, size, WallHeight, top);
                        FlatRoof(chunk, center, size, top, Cream);
                        break;
                    default:
                        float height = 6.1f;
                        Storey(chunk, number, house, center, size, WallHeight, height);
                        if (WallOf(number) == _look.Walls[1]) FlatRoof(chunk, center, size, height, Lime);
                        else Gable(chunk, center, size, height, 0.36f, 0.72f, false, Gables[number % Gables.Length]);
                        break;
                }
            }
            for (int dir = 0; dir < 4; dir++) // Trees where no house stands behind the outer wall.
                for (int i = 0; i < _border.GetLength(1); i++)
                {
                    bool alongX = MazeLayout.DeltaX(dir) == 0;
                    if (i >= (alongX ? Maze.Width : Maze.Height) || _border[dir, i] != Divider || !_rng.Chance(70)) continue;
                    int far = MazeLayout.DeltaX(dir) + MazeLayout.DeltaY(dir) > 0 ? (alongX ? Maze.Height : Maze.Width) - 1 : 0;
                    Vector3 at = Center(alongX ? Maze.Cell(i, far) : Maze.Cell(far, i)) + Direction(dir) * (Half + Between(1.9f, 2.6f));
                    Chunk chunk = ChunkAt(at);
                    if (_look.Style == BuildStyle.Courtyard && _rng.Chance(55)) Greenery.Canes(chunk.Of(_look.Foliage), chunk.Of(_look.Trim), at, 1.1f, 6f, 13, Between);
                    else Greenery.Tree(chunk.Of(_look.Foliage), chunk.Of(_look.Crown), chunk.Of(_look.Trim), _look.Tree, at, Between(0f, 360f), Between(0.95f, 1.35f), true, Between);
                }
        }

        /// <summary>The upper floors of a house, with windows wherever they can be seen from a path.</summary>
        private void Storey(Chunk chunk, int number, House house, Vector3 center, Vector3 size, float low, float high)
        {
            var body = new Vector3(size.x, high - low, size.z);
            Vector3 middle = center + Vector3.up * ((low + high) * 0.5f);
            chunk.Of(WallOf(number)).Box(middle, body);
            Collide(chunk, middle, body);
            Color paint = Doors[(number * 7 + 3) % Doors.Length], band = Bands[(number + 1) % Bands.Length];
            for (int dir = 0; dir < 4; dir++)
            {
                bool alongX = MazeLayout.DeltaX(dir) == 0;
                int length = alongX ? house.Width : house.Height;
                Vector3 way = Direction(dir), side = alongX ? Vector3.right : Vector3.forward;
                for (int i = 0; i < length; i++)
                {
                    int x = alongX ? house.X + i : dir == EdgeDir(1) ? house.X + house.Width : house.X - 1, y = !alongX ? house.Y + i : dir == EdgeDir(0) ? house.Y + house.Height : house.Y - 1;
                    if (!Maze.Inside(x, y) || Maze.IsSolid(Maze.Cell(x, y))) continue;
                    Vector3 foot = center + way * ((alongX ? size.z : size.x) * 0.5f) + side * ((i + 0.5f - length * 0.5f) * (alongX ? size.x : size.z) / length);
                    for (float floor = low; floor + 2f < high; floor += 2.7f)
                    {
                        Face(chunk, foot + Vector3.up * floor, -way);
                        if (_look.Style == BuildStyle.Courtyard) Lattice(0f, 1.6f, 1.7f, 1.1f, DarkRed);
                        else if (_look.Style == BuildStyle.Market)
                        {
                            bool balcony = _rng.Chance(34);
                            Shutters(-0.85f, 1.45f, paint);
                            Shutters(0.85f, 1.45f, paint);
                            Bar(band, 0f, 2.35f, 0.07f, 2.7f, 0.1f, 0.14f);
                            if (!balcony) continue;
                            Bar(Cream, 0f, 0.28f, 0.35f, 2.9f, 0.12f, 0.7f);
                            Bar(paint, 0f, 1.02f, 0.67f, 2.9f, 0.06f, 0.06f);
                            for (int k = 0; k <= 10; k++) Bar(paint, -1.42f + k * 0.284f, 0.68f, 0.67f, 0.04f, 0.66f, 0.04f);
                            if (_rng.Chance(60)) // Washing over the rail.
                            {
                                Color cloth = Pick(Cloths);
                                float at = Between(-0.8f, 0.4f);
                                _trim.Sheet(cloth, At(at, 0.05f, 0.73f), At(at + 0.7f, 0.05f, 0.73f), At(at + 0.7f, 1.07f, 0.71f), At(at, 1.07f, 0.71f), true);
                            }
                        }
                        else
                        {
                            SashWindow(-0.95f, 1.5f, paint, WallOf(number) != _look.Walls[1]);
                            SashWindow(0.95f, 1.5f, paint, WallOf(number) != _look.Walls[1]);
                        }
                    }
                }
            }
        }

        /// <summary>The direction that leads north (0) or east (1).</summary>
        private static int EdgeDir(int axis)
        {
            for (int dir = 0; dir < 4; dir++) if ((axis == 0 ? MazeLayout.DeltaY(dir) : MazeLayout.DeltaX(dir)) > 0) return dir;
            return 0;
        }

        private void FlatRoof(Chunk chunk, Vector3 center, Vector3 size, float height, Color color)
        {
            MeshBatch trim = chunk.Of(_look.Trim);
            trim.Block(color, center + Vector3.up * (height + 0.05f), new Vector3(size.x + 0.34f, 0.2f, size.z + 0.34f));
            for (int side = -1; side <= 1; side += 2)
            {
                trim.Block(color, center + new Vector3(side * size.x * 0.5f, height + 0.45f, 0f), new Vector3(0.18f, 0.7f, size.z + 0.18f));
                trim.Block(color, center + new Vector3(0f, height + 0.45f, side * size.z * 0.5f), new Vector3(size.x + 0.18f, 0.7f, 0.18f));
            }
            var corner = new Vector3(size.x * 0.28f, height, size.z * 0.22f);
            if (_look.Style == BuildStyle.Market)
            {
                if (_rng.Chance(45)) trim.Shape(_look.Toppers[0], Matrix4x4.Translate(center + corner)); // A water tank.
                if (!_rng.Chance(45)) return;
                Vector3 from = center + new Vector3(-size.x * 0.4f, height + 1.9f, -size.z * 0.2f), to = from + Vector3.right * (size.x * 0.55f);
                trim.Block(PostWood, from + Vector3.down * 0.95f, new Vector3(0.07f, 1.9f, 0.07f));
                trim.Block(PostWood, to + Vector3.down * 0.95f, new Vector3(0.07f, 1.9f, 0.07f));
                trim.Block(Iron, (from + to) * 0.5f, new Vector3(to.x - from.x, 0.02f, 0.02f));
                for (float x = 0.25f; x + 0.7f < to.x - from.x; x += 0.85f)
                {
                    Vector3 a = from + Vector3.right * x;
                    trim.Sheet(Pick(Cloths), a + new Vector3(0f, -Between(0.7f, 1.1f), 0.1f), a + new Vector3(0.7f, -Between(0.7f, 1.1f), 0.1f), a + Vector3.right * 0.7f, a, true);
                }
            }
            else
            {
                trim.Block(Paint(150, 84, 66), center + corner + Vector3.up * 0.8f, new Vector3(0.7f, 1.7f, 0.7f));
                if (_rng.Chance(40)) trim.Shape(_look.Toppers[0], Matrix4x4.Translate(center - new Vector3(corner.x, -height, corner.z)));
            }
        }

        /// <summary>A roof with two sides along the longer way of the house. A curved one swings up towards its edges, as in China.</summary>
        private void Gable(Chunk chunk, Vector3 center, Vector3 size, float low, float eave, float steepness, bool curved, Color end)
        {
            bool alongX = size.x >= size.z;
            Vector3 along = alongX ? Vector3.right : Vector3.forward, across = alongX ? Vector3.forward : Vector3.right;
            float half = (alongX ? size.x : size.z) * 0.5f, deep = (alongX ? size.z : size.x) * 0.5f, reach = deep + eave, rise = reach * steepness, over = curved ? 0.22f : 0.3f;
            float bend = curved ? 0.38f : 0.5f; // How high the roof is halfway.
            MeshBatch roof = chunk.Of(_look.Roof), trim = chunk.Of(_look.Trim);
            float HeightAt(float v) => low + rise * (v > reach * 0.5f ? (reach - v) / (reach * 0.5f) * bend : bend + (1f - v / (reach * 0.5f)) * (1f - bend));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 outward = across * side, right = Vector3.Cross(Vector3.up, -outward) * (half + over);
                Vector3 On(float v) => center + outward * v + Vector3.up * HeightAt(v);
                Vector3 edge = On(reach), middle = On(reach * 0.5f), ridge = On(0f), down = Vector3.down * 0.09f;
                if (curved)
                {
                    roof.Slope(edge - right, edge + right, middle + right, middle - right);
                    roof.Slope(middle - right, middle + right, ridge + right, ridge - right);
                }
                else roof.Slope(edge - right, edge + right, ridge + right, ridge - right);
                Vector3 wall = center + outward * (deep - 0.05f) + Vector3.up * (low - 0.02f);
                Color fascia = curved ? RoofDark : White;
                trim.Sheet(fascia, edge - right + down, edge + right + down, edge + right, edge - right);
                trim.Sheet(fascia, edge + right + down, edge - right + down, wall - right, wall + right, true);
                // The end wall under the roof, and the edge of the roof above it.
                Vector3 tip = along * (side * half), rim = along * (side * (half + over));
                foreach (int hand in new[] { -1, 1 })
                {
                    Vector3 Low(float v, float drop) => center + across * (hand * v) + Vector3.up * (HeightAt(v) - drop);
                    Vector3 foot = center + Vector3.up * (low - 0.05f);
                    float m = Mathf.Min(reach * 0.5f, deep);
                    trim.Sheet(end, foot + across * (hand * deep) + tip, foot + across * (hand * m) + tip, Low(m, 0.02f) + tip, Low(deep, 0.02f) + tip, true);
                    trim.Sheet(end, foot + across * (hand * m) + tip, foot + tip, Low(0f, 0.02f) + tip, Low(m, 0.02f) + tip, true);
                    trim.Sheet(fascia, Low(reach, 0.13f) + rim, Low(m, 0.13f) + rim, Low(m, 0f) + rim, Low(reach, 0f) + rim, true);
                    trim.Sheet(fascia, Low(m, 0.13f) + rim, Low(0f, 0.13f) + rim, Low(0f, 0f) + rim, Low(m, 0f) + rim, true);
                }
                if (curved) trim.Block(RoofDark, center + along * (side * (half + over + 0.1f)) + Vector3.up * (low + rise + 0.2f), new Vector3(0.6f, 0.16f, 0.2f), Quaternion.LookRotation(across) * Quaternion.Euler(0f, 0f, (alongX ? 1f : -1f) * side * 28f));
            }
            trim.Block(curved ? RoofDark : Stone, center + Vector3.up * (low + rise + (curved ? 0.08f : 0.02f)), alongX ? new Vector3((half + over) * 2f, curved ? 0.26f : 0.1f, 0.2f) : new Vector3(0.2f, curved ? 0.26f : 0.1f, (half + over) * 2f));
            if (!curved && _rng.Chance(60)) trim.Block(Paint(150, 84, 66), center + along * (half * 0.55f) + across * (deep * 0.35f) + Vector3.up * (low + rise * 0.9f), new Vector3(0.62f, 1.7f, 0.62f));
        }

        /// <summary>Little flags on strings across the lanes.</summary>
        private void AddBunting()
        {
            for (int cell = 0; cell < Maze.Count; cell++)
                for (int dir = 0; dir < 2; dir++)
                {
                    if (Maze.IsSolid(cell) || Maze.Linked(cell, dir) || Maze.Linked(cell, dir + 2) || !_rng.Chance(42)) continue;
                    MeshBatch trim = ChunkAt(Center(cell)).Of(_look.Trim);
                    Vector3 across = Direction(dir), along = Direction(dir + 1);
                    float slant = Between(-1.4f, 1.4f), start = Between(-1.2f, 1.2f), half = Half - WallHalf;
                    Vector3 On(float t) => Center(cell) + across * (t * half) + along * (start + slant * t * 0.6f) + Vector3.up * (2.72f + 0.42f * t * t);
                    const int flags = 11;
                    for (int i = 0; i < flags; i++)
                    {
                        Vector3 a = On(i * 2f / flags - 1f), b = On((i + 1f) * 2f / flags - 1f);
                        Color color = Cloths[(i + cell) % Cloths.Length];
                        Vector3 tip = (a + b) * 0.5f + Vector3.down * 0.26f;
                        trim.Sheet(color, a + (b - a) * 0.08f, tip, tip, b - (b - a) * 0.08f, true);
                        trim.Sheet(White, a + Vector3.down * 0.02f, b + Vector3.down * 0.02f, b, a, true);
                    }
                }
        }
    }
}
