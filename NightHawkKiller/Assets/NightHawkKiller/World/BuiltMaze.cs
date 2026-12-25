using System.Collections.Generic;
using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>The 3D form of a mission: merged meshes, colliders and lanterns. Frees its meshes when destroyed.</summary>
    public sealed class BuiltMaze : MonoBehaviour
    {
        public const float CellSize = 4f;
        public const float WallThickness = 0.4f;
        public const float WallHeight = 3.2f;
        private const int ChunkCells = 4;
        private const float CrateSize = 1.2f;
        private const float BlockSize = 1.4f;
        private const float BedEdge = 0.58f, KerbWidth = 0.07f, BedHeight = 0.03f; // From the middle of the hedge.

        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<Vector3> _lanterns = new List<Vector3>();

        public MazeLayout Maze { get; private set; }
        /// <summary>Where the light of each lamp comes from.</summary>
        public IReadOnlyList<Vector3> Lanterns => _lanterns;

        private sealed class Chunk
        {
            public GameObject Root;
            public readonly Dictionary<Material, MeshBatch> Batches = new Dictionary<Material, MeshBatch>();

            public MeshBatch Of(Material material)
            {
                if (!Batches.TryGetValue(material, out MeshBatch batch)) Batches[material] = batch = new MeshBatch();
                return batch;
            }
        }

        private Chunk[] _chunks;
        private int _chunksAcross;
        private SceneryDefinition _look;
        private Rng _rng;

        public static BuiltMaze Build(MissionPlan plan, SceneryDefinition scenery)
        {
            var built = new GameObject("Maze " + plan.Id).AddComponent<BuiltMaze>();
            built.Construct(plan, scenery);
            return built;
        }

        public Vector3 Center(int cell) => new Vector3((Maze.X(cell) + 0.5f) * CellSize, 0f, (Maze.Y(cell) + 0.5f) * CellSize);

        public int CellAt(Vector3 position)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(position.x / CellSize), 0, Maze.Width - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(position.z / CellSize), 0, Maze.Height - 1);
            return Maze.Cell(x, y);
        }

        public static Vector3 Direction(int dir) => new Vector3(MazeLayout.DeltaX(dir), 0f, MazeLayout.DeltaY(dir));

        private void OnDestroy()
        {
            foreach (Mesh mesh in _meshes) Destroy(mesh);
        }

        private void Construct(MissionPlan plan, SceneryDefinition scenery)
        {
            Maze = plan.Maze;
            _look = scenery;
            _rng = Rng.Stream(plan.Seed, 2000); // Looks only: nothing here changes how the level plays.
            _chunksAcross = (Maze.Width + ChunkCells - 1) / ChunkCells;
            _chunks = new Chunk[_chunksAcross * ((Maze.Height + ChunkCells - 1) / ChunkCells)];
            for (int i = 0; i < _chunks.Length; i++)
            {
                _chunks[i] = new Chunk { Root = new GameObject("Chunk") };
                _chunks[i].Root.transform.SetParent(transform, false);
            }

            AddFloor();
            AddWalls();
            foreach (Obstacle obstacle in plan.Obstacles) AddObstacle(obstacle);
            AddLamps(plan);
            DecorateWalls(plan);
            if (_look.LeafyWalls)
            {
                AddBeds();
                AddTrees();
            }
            if (_look.Ceiling != null) AddCeiling();

            foreach (Chunk chunk in _chunks)
            {
                foreach (KeyValuePair<Material, MeshBatch> part in chunk.Batches) Finish(chunk, part.Value, part.Key);
            }
            _chunks = null;
        }

        private Chunk ChunkAt(Vector3 position)
        {
            int cell = CellAt(position);
            return _chunks[Maze.Y(cell) / ChunkCells * _chunksAcross + Maze.X(cell) / ChunkCells];
        }

        private void AddFloor()
        {
            for (int cell = 0; cell < Maze.Count; cell++)
                if (!Maze.IsSolid(cell)) ChunkAt(Center(cell)).Of(_look.Floor).Floor(Center(cell), CellSize);

            float width = Maze.Width * CellSize, depth = Maze.Height * CellSize;
            var ground = gameObject.AddComponent<BoxCollider>();
            ground.center = new Vector3(width * 0.5f, -0.5f, depth * 0.5f);
            ground.size = new Vector3(width + 2f, 1f, depth + 2f);
        }

        private void AddWalls()
        {
            // Rows of walls running east, then north. Runs stop at chunk edges so hidden chunks can be skipped.
            for (int line = 0; line <= Maze.Height; line++)
            {
                int start = -1;
                for (int x = 0; x <= Maze.Width; x++)
                {
                    bool wall = x < Maze.Width && HasWall(x, line - 1, x, line, 0);
                    if (start >= 0 && (!wall || x % ChunkCells == 0)) { AddRun(start, x, line, true); start = -1; }
                    if (wall && start < 0) start = x;
                }
            }
            for (int line = 0; line <= Maze.Width; line++)
            {
                int start = -1;
                for (int y = 0; y <= Maze.Height; y++)
                {
                    bool wall = y < Maze.Height && HasWall(line - 1, y, line, y, 1);
                    if (start >= 0 && (!wall || y % ChunkCells == 0)) { AddRun(start, y, line, false); start = -1; }
                    if (wall && start < 0) start = y;
                }
            }
        }

        private bool HasWall(int ax, int ay, int bx, int by, int dir)
        {
            bool a = Maze.Inside(ax, ay) && !Maze.IsSolid(Maze.Cell(ax, ay));
            bool b = Maze.Inside(bx, by) && !Maze.IsSolid(Maze.Cell(bx, by));
            if (a && b) return !Maze.Linked(Maze.Cell(ax, ay), dir);
            return a || b;
        }

        private void AddRun(int from, int to, int line, bool alongX)
        {
            float middle = (from + to) * 0.5f * CellSize, length = (to - from) * CellSize + WallThickness, at = line * CellSize;
            Vector3 center = alongX ? new Vector3(middle, 0f, at) : new Vector3(at, 0f, middle);
            Vector3 Size(float l, float h, float t) => alongX ? new Vector3(l, h, t) : new Vector3(t, h, l);

            Chunk chunk = ChunkAt(center);
            Vector3 middleOf = center + Vector3.up * (WallHeight * 0.5f), size = Size(length, WallHeight, WallThickness);
            if (_look.LeafyWalls)
            {
                Vector3 leafy = size + new Vector3(0.06f, 0.1f, 0.06f);
                chunk.Of(_look.Wall).RoundBox(middleOf, leafy, 0.17f);
                Collide(chunk, middleOf, leafy); // Exactly as thick as it looks, or paint would land inside the leaves.
                // Leaves grow over the upright corners, where two sides of the texture meet.
                for (int corner = 0; corner < 4; corner++)
                    for (int i = 0; i < 6; i++)
                    {
                        float end = corner < 2 ? 1f : -1f, side = corner % 2 == 0 ? 1f : -1f;
                        Vector3 way = Size(end, 0f, side).normalized;
                        Vector3 edge = Size(end * (length * 0.5f - 0.07f), 0f, side * (WallThickness * 0.5f - 0.05f));
                        AddSprig(chunk, center + edge + Vector3.up * (0.25f + (i + Between(0f, 0.7f)) * (WallHeight - 0.4f) / 6f), way, Between(0.4f, 0.55f), _rng.Chance(8));
                    }
                // Clipped balls sit on some corners, where a hedge begins.
                if (_rng.Chance(30))
                {
                    Vector3 end = center - Size(length * 0.5f - 0.2f, 0f, 0f) + Vector3.up * (WallHeight + 0.04f);
                    chunk.Of(_look.Trim).Shape(Pick(_look.Toppers), Matrix4x4.Translate(end));
                    Leaves(chunk, end + Vector3.up * 0.3f, 0.3f, 0.5f, 0);
                }
                return;
            }
            Solid(chunk, _look.Wall, middleOf, size);
            MeshBatch trim = chunk.Of(_look.Trim);
            // Under a ceiling the top edge is a moulding; in the open it is a cap.
            if (Enclosed) trim.Box(center + Vector3.up * (WallHeight - 0.07f), Size(length + 0.1f, 0.14f, WallThickness + 0.1f));
            else trim.Box(center + Vector3.up * (WallHeight + 0.06f), Size(length + 0.16f, 0.12f, WallThickness + 0.16f));
            // A low plinth breaks up the flat wall face. Too thin to matter for movement, so it has no collider.
            trim.Box(center + Vector3.up * 0.09f, Size(length + 0.06f, 0.18f, WallThickness + 0.06f));
        }

        private bool Enclosed => _look.Ceiling != null && _look.CeilingHeight <= WallHeight + 0.01f;

        private void AddObstacle(Obstacle obstacle)
        {
            Vector3 center = Center(obstacle.Cell);
            if (obstacle.Kind == ObstacleKind.OpenCorner)
            {
                AddCover(center + new Vector3(CellSize * 0.5f, 0f, CellSize * 0.5f), BlockSize);
                return;
            }
            float offset = (CellSize - WallThickness - CrateSize) * 0.5f;
            AddCover(center + Direction(obstacle.Dir) * offset, CrateSize);
        }

        /// <summary>Something 1.2 m high to hide behind. Only its looks depend on the place.</summary>
        private void AddCover(Vector3 at, float width)
        {
            const float height = CrateSize;
            Chunk chunk = ChunkAt(at);
            var collider = chunk.Root.AddComponent<BoxCollider>();
            collider.center = at + Vector3.up * (height * 0.5f);
            collider.size = new Vector3(width, height, width);
            MeshBatch body = chunk.Of(_look.Cover), trim = chunk.Of(_look.Trim);
            void Part(MeshBatch batch, float bottom, float top, float size) =>
                batch.Box(at + Vector3.up * ((bottom + top) * 0.5f), new Vector3(size, top - bottom, size));

            switch (_look.CoverStyle)
            {
                case CoverStyle.Planter:
                    chunk.Of(_look.Cover).Shape(Pick(_look.Planters), Matrix4x4.TRS(at, Quaternion.Euler(0f, _rng.Next(4) * 90f, 0f), new Vector3(width / CrateSize, 1f, width / CrateSize)));
                    Leaves(chunk, at + Vector3.up * 0.86f, 0.36f * width / CrateSize, 0.56f, 35);
                    if (_rng.Chance(30)) // Some have a small tree in them, with a crown above everyone's head.
                    {
                        chunk.Of(_look.Trim).Shape(_look.SmallTree, Matrix4x4.Translate(at));
                        Leaves(chunk, at + Vector3.up * 2.4f, 0.4f, 0.62f, 0);
                    }
                    break;
                case CoverStyle.Cabinet:
                    Part(trim, 0f, 0.08f, width - 0.1f);
                    Part(body, 0.08f, height - 0.06f, width - 0.04f);
                    Part(trim, height - 0.06f, height, width);
                    for (int side = 0; side < 4; side++)
                    {
                        // Two doors a side, with a knob each.
                        Vector3 way = Direction(side), across = Vector3.Cross(Vector3.up, way);
                        for (int door = -1; door <= 1; door += 2)
                        {
                            Vector3 middle = at + way * (width * 0.5f - 0.015f) + across * (door * width * 0.235f) + Vector3.up * 0.6f;
                            body.Box(middle, Abs(across) * (width * 0.4f) + Vector3.up * 0.86f + Abs(way) * 0.03f);
                            trim.Box(middle - across * (door * width * 0.15f) + way * 0.03f, Vector3.one * 0.045f);
                        }
                    }
                    break;
                default:
                    Part(body, 0.03f, height - 0.03f, width - 0.08f);
                    for (int side = 0; side < 4; side++)
                    {
                        Vector3 way = Direction(side), across = Vector3.Cross(Vector3.up, way);
                        Vector3 edge = at + way * (width * 0.5f - 0.05f);
                        trim.Box(edge + across * (width * 0.5f - 0.05f) + Vector3.up * (height * 0.5f), new Vector3(0.1f, height, 0.1f));
                        for (int end = 0; end < 2; end++)
                            trim.Box(edge + Vector3.up * (end == 0 ? 0.05f : height - 0.05f), Abs(across) * (width - 0.2f) + new Vector3(0f, 0.1f, 0f) + Abs(way) * 0.1f);
                    }
                    break;
            }
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        private float Between(float low, float high) => low + (high - low) * _rng.Next(1000) / 999f;

        // Light

        private void AddLamps(MissionPlan plan)
        {
            if (_look.LampStyle == LampStyle.LedPanel)
            {
                // Evenly spaced, as in any shopping centre.
                for (int cell = 0; cell < Maze.Count; cell++)
                    if (!Maze.IsSolid(cell) && ((Maze.X(cell) + Maze.Y(cell)) & 1) == 0) AddLedPanel(cell);
                return;
            }
            foreach (WallSpot spot in plan.Lanterns)
            {
                switch (_look.LampStyle)
                {
                    case LampStyle.Torch: AddLantern(spot); break;
                    case LampStyle.Skylight: AddSkylight(spot.Cell); break;
                    case LampStyle.FloodLight: AddFloodLight(spot.Cell); break;
                }
            }
        }

        private void AddLantern(WallSpot spot)
        {
            Vector3 outward = Direction(spot.Dir);
            Vector3 position = Center(spot.Cell) + outward * ((CellSize - WallThickness) * 0.5f - 0.2f) + Vector3.up * 2.3f;
            Chunk chunk = ChunkAt(position);
            chunk.Of(_look.Lamp).Box(position, new Vector3(0.22f, 0.32f, 0.22f));
            chunk.Of(_look.Trim).Box(position + Vector3.up * 0.2f, new Vector3(0.32f, 0.06f, 0.32f));
            chunk.Of(_look.Trim).Box(position + Vector3.down * 0.18f, new Vector3(0.28f, 0.04f, 0.28f));
            _lanterns.Add(position - outward * 0.3f);
        }

        private void AddSkylight(int cell)
        {
            Vector3 center = Center(cell) + Vector3.up * _look.CeilingHeight;
            Chunk chunk = ChunkAt(center);
            const float size = 2f;
            chunk.Of(_look.Lamp).Ceiling(center + Vector3.down * 0.012f, size, size);
            MeshBatch frame = chunk.Of(_look.Trim);
            for (int side = 0; side < 4; side++)
                frame.Box(center + Direction(side) * (size * 0.5f), Abs(Direction(side + 1 & 3)) * (size + 0.12f) + Abs(Direction(side)) * 0.12f + Vector3.up * 0.12f);
            frame.Box(center, new Vector3(size, 0.07f, 0.05f));
            frame.Box(center, new Vector3(0.05f, 0.07f, size));
            _lanterns.Add(center + Vector3.down * 0.7f);
        }

        private void AddLedPanel(int cell)
        {
            Vector3 center = Center(cell) + Vector3.up * _look.CeilingHeight;
            Chunk chunk = ChunkAt(center);
            for (int strip = -1; strip <= 1; strip += 2)
            {
                chunk.Of(_look.Trim).Box(center + new Vector3(strip * 0.62f, -0.02f, 0f), new Vector3(0.34f, 0.04f, 2.5f));
                chunk.Of(_look.Lamp).Ceiling(center + new Vector3(strip * 0.62f, -0.045f, 0f), 0.24f, 2.4f);
            }
            _lanterns.Add(center + Vector3.down * 0.6f);
        }

        private void AddFloodLight(int cell)
        {
            Vector3 center = Center(cell) + Vector3.up * 4.7f;
            Chunk chunk = ChunkAt(center);
            float drop = _look.CeilingHeight - center.y;
            chunk.Of(_look.Trim).Box(center + Vector3.up * (drop * 0.5f), new Vector3(0.05f, drop, 0.05f));
            chunk.Of(_look.Trim).Box(center + Vector3.up * 0.1f, new Vector3(0.9f, 0.18f, 0.6f));
            chunk.Of(_look.Lamp).Ceiling(center, 0.82f, 0.52f);
            _lanterns.Add(center + Vector3.down * 0.5f);
        }

        private void AddCeiling()
        {
            for (int cell = 0; cell < Maze.Count; cell++)
            {
                if (Enclosed && Maze.IsSolid(cell)) continue;
                Vector3 center = Center(cell) + Vector3.up * _look.CeilingHeight;
                Chunk chunk = ChunkAt(center);
                chunk.Of(_look.Ceiling).Ceiling(center, CellSize, CellSize);
                if (!Enclosed && Maze.Y(cell) % 2 == 0) // Roof girders.
                {
                    chunk.Of(_look.Trim).Box(center + Vector3.down * 0.35f, new Vector3(CellSize, 0.12f, 0.24f));
                    chunk.Of(_look.Trim).Box(center + Vector3.down * 0.05f, new Vector3(CellSize, 0.1f, 0.24f));
                    chunk.Of(_look.Trim).Box(center + Vector3.down * 0.2f, new Vector3(0.1f, 0.3f, 0.1f));
                }
            }
            if (Enclosed) return;
            // The hall is higher than the maze in it, so its outer walls go on up to the roof.
            float rise = _look.CeilingHeight;
            for (int cell = 0; cell < Maze.Count; cell++)
                for (int dir = 0; dir < 4; dir++)
                {
                    if (Maze.Neighbor(cell, dir) >= 0) continue;
                    Vector3 edge = Center(cell) + Direction(dir) * (CellSize * 0.5f + 0.25f) + Vector3.up * (rise * 0.5f);
                    ChunkAt(Center(cell)).Of(_look.Wall).Box(edge, Abs(Direction(dir + 1 & 3)) * CellSize + Abs(Direction(dir)) * 0.1f + Vector3.up * rise);
                }
        }

        // Things on the walls

        private void DecorateWalls(MissionPlan plan)
        {
            var taken = new HashSet<int>();
            foreach (Obstacle o in plan.Obstacles) if (o.Kind == ObstacleKind.AgainstWall) taken.Add(o.Cell * 4 + o.Dir);
            if (_look.LampStyle == LampStyle.Torch) foreach (WallSpot spot in plan.Lanterns) taken.Add(spot.Cell * 4 + spot.Dir);

            for (int cell = 0; cell < Maze.Count; cell++)
            {
                if (Maze.IsSolid(cell)) continue;
                for (int dir = 0; dir < 4; dir++)
                {
                    if (Maze.Linked(cell, dir)) continue;
                    Vector3 way = Direction(dir), across = Vector3.Cross(Vector3.up, way);
                    Vector3 face = Center(cell) + way * ((CellSize - WallThickness) * 0.5f);
                    Chunk chunk = ChunkAt(Center(cell));
                    if (_look.LeafyWalls)
                    {
                        // A few stones in the bed, but never in the way.
                        if (!taken.Contains(cell * 4 + dir) && _rng.Chance(14))
                            chunk.Of(_look.Trim).Shape(Pick(_look.Ornaments), Matrix4x4.TRS(face + across * Between(-1.4f, 1.4f) - way * 0.19f + Vector3.up * BedHeight,
                                Quaternion.LookRotation(-way) * Quaternion.Euler(0f, Between(-35f, 35f), 0f), Vector3.one * Between(0.85f, 1.2f)));
                        for (int i = 0; i < 9; i++)
                        {
                            bool top = i >= 5;
                            Vector3 at = face + across * Between(-1.9f, 1.9f) + Vector3.up * (top ? WallHeight + Between(-0.35f, -0.2f) : Between(0.35f, 2.8f));
                            AddSprig(chunk, at + way * -0.075f, -way, Between(0.42f, 0.62f), _rng.Chance(7));
                        }
                        if (_rng.Chance(24)) // A rose climbs up the hedge.
                        {
                            int color = _rng.Next(4);
                            float middle = Between(-1.2f, 1.2f);
                            for (int i = 0; i < 12; i++) // Wide at the bottom, narrow at the top.
                            {
                                float up = i / 11f;
                                Sprig(chunk, face + across * (middle + Between(-0.75f, 0.75f) * (1f - 0.7f * up)) + Vector3.up * (0.45f + up * 2.3f) - way * 0.09f, -way, Between(0.45f, 0.62f), Greenery.Part(Greenery.Kind.Blooms, color));
                            }
                        }
                        continue;
                    }
                    int next = Maze.Neighbor(cell, dir);
                    PanelStyle style = next < 0 || Maze.IsSolid(next) ? _look.OuterPanels : _look.InnerPanels;
                    if (_look.Panels == null || taken.Contains(cell * 4 + dir) || !_rng.Chance(style.chance)) continue;
                    int picture = style.firstPicture + _rng.Next(style.pictures);
                    var part = new Rect(picture % 4 * 0.25f + 0.002f, picture < 4 ? 0.504f : 0.004f, 0.246f, 0.492f);
                    chunk.Of(_look.Panels).Picture(face - way * 0.045f + Vector3.up * style.height, across * style.size.x, Vector3.up * style.size.y, -way, part);
                    chunk.Of(_look.Trim).Box(face - way * 0.02f + Vector3.up * style.height, Abs(across) * (style.size.x + 0.06f) + Vector3.up * (style.size.y + 0.06f) + Abs(way) * 0.04f);
                }
            }
        }

        /// <summary>Grass and wild flowers along the foot of every hedge, with stones between them and the path. Nothing to bump into.</summary>
        private void AddBeds()
        {
            const float half = CellSize * 0.5f;
            bool Wall(int cell, int dir) => !Maze.Linked(cell, dir);
            for (int cell = 0; cell < Maze.Count; cell++)
            {
                if (Maze.IsSolid(cell)) continue;
                Vector3 center = Center(cell);
                Chunk chunk = ChunkAt(center);
                MeshBatch lawn = chunk.Of(_look.Lawn), stones = chunk.Of(_look.Edging), plants = chunk.Of(_look.Sprigs);
                for (int dir = 0; dir < 4; dir++)
                {
                    int next = dir + 1 & 3, before = dir + 3 & 3;
                    Vector3 way = Direction(dir), side = Direction(next);
                    if (Wall(cell, dir))
                    {
                        lawn.Ground(center + way * (half - BedEdge * 0.5f) + Vector3.up * BedHeight, Mathf.Abs(way.x) > 0.5f ? BedEdge : CellSize, Mathf.Abs(way.x) > 0.5f ? CellSize : BedEdge);
                        // Where two beds meet in a corner, only one of the rows has the corner stone.
                        float to = Wall(cell, next) ? half - BedEdge : half, from = Wall(cell, before) ? half - BedEdge - KerbWidth : half;
                        Vector3 edge = center + way * (half - BedEdge);
                        stones.Kerb(edge - side * from, edge + side * to, -way, KerbWidth, 0.055f);
                        int flowers = _rng.Chance(55) ? 1 + _rng.Next(3) : Greenery.PlainGrass;
                        for (int i = 0; i < 9; i++)
                        {
                            Vector3 foot = center + way * (half - Between(0.27f, 0.47f)) + side * ((i + Between(0f, 1f)) / 9f * 3.5f - 1.75f) + Vector3.up * (BedHeight - 0.01f);
                            Greenery.Tuft(plants, foot, Between(0f, 90f), Between(0.24f, 0.46f), _rng.Chance(50) ? flowers : Greenery.PlainGrass);
                        }
                    }
                    else if (!Wall(cell, next) && (Wall(Maze.Neighbor(cell, dir), next) || Wall(Maze.Neighbor(cell, next), dir)))
                    {
                        // The end of a hedge reaches into this corner, and the bed goes around it.
                        Vector3 corner = center + (way + side) * half;
                        lawn.Ground(corner - (way + side) * (BedEdge * 0.5f) + Vector3.up * BedHeight, BedEdge, BedEdge);
                        stones.Kerb(corner - way * BedEdge - side * (BedEdge + KerbWidth), corner - way * BedEdge, -way, KerbWidth, 0.055f);
                        stones.Kerb(corner - side * BedEdge - way * BedEdge, corner - side * BedEdge, -side, KerbWidth, 0.055f);
                        for (int i = 0; i < 2; i++)
                            Greenery.Tuft(plants, corner - way * (i == 0 ? 0.42f : Between(0.1f, 0.4f)) - side * (i == 0 ? Between(0.1f, 0.4f) : 0.42f) + Vector3.up * (BedHeight - 0.01f), Between(0f, 90f), Between(0.24f, 0.4f), Greenery.PlainGrass);
                    }
                }
            }
        }

        /// <summary>Trees behind the hedges: around the maze, and where it has no paths.</summary>
        private void AddTrees()
        {
            void Plant(Vector3 at)
            {
                Chunk chunk = ChunkAt(at);
                Greenery.Tree(chunk.Of(_look.Sprigs), chunk.Of(_look.Wall), chunk.Of(_look.Trim), _look.Tree, at, Between(0f, 360f), Between(0.85f, 1.3f), Between);
            }
            for (int cell = 0; cell < Maze.Count; cell++)
            {
                if (Maze.IsSolid(cell))
                {
                    if (_rng.Chance(40)) Plant(Center(cell) + new Vector3(Between(-0.4f, 0.4f), 0f, Between(-0.4f, 0.4f)));
                    continue;
                }
                for (int dir = 0; dir < 4; dir++)
                    if (Maze.Neighbor(cell, dir) < 0 && _rng.Chance(50))
                        Plant(Center(cell) + Direction(dir) * (CellSize * 0.5f + Between(2.4f, 4.5f)) + Direction(dir + 1 & 3) * Between(-1.6f, 1.6f));
            }
        }

        /// <summary>A tuft of leaves at a slight angle to the surface, so a hedge never looks like a box.</summary>
        private void AddSprig(Chunk chunk, Vector3 at, Vector3 facing, float size, bool flowers) =>
            Sprig(chunk, at, facing, size, Greenery.Part(flowers ? Greenery.Kind.Blooms : Greenery.Kind.Leaves, _rng.Next(4)));

        private void Sprig(Chunk chunk, Vector3 at, Vector3 facing, float size, Rect part)
        {
            Quaternion turn = Quaternion.LookRotation(-facing) * Quaternion.Euler(Between(-16f, 16f), Between(-16f, 16f), _rng.Next(360));
            chunk.Of(_look.Sprigs).Picture(at, turn * Vector3.right * size, turn * Vector3.up * size, facing, part);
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

        private Mesh Pick(Mesh[] shapes) => shapes[_rng.Next(shapes.Length)];

        private static void Solid(Chunk chunk, Material material, Vector3 center, Vector3 size)
        {
            chunk.Of(material).Box(center, size);
            Collide(chunk, center, size);
        }

        private static void Collide(Chunk chunk, Vector3 center, Vector3 size)
        {
            var collider = chunk.Root.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }

        private void Finish(Chunk chunk, MeshBatch batch, Material material)
        {
            Mesh mesh = batch.ToMesh(material.name);
            _meshes.Add(mesh);
            var holder = new GameObject(material.name);
            holder.transform.SetParent(chunk.Root.transform, false);
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            // Loose leaves would only speckle the hedge behind them with shade.
            if (material == _look.Sprigs || material == _look.Lawn || material == _look.Edging) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
