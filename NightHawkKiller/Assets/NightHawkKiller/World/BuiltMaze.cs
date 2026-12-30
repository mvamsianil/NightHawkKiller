using System.Collections.Generic;
using NightHawkKiller.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightHawkKiller.World
{
    /// <summary>
    /// The 3D form of a mission: merged meshes and colliders. Frees its meshes when destroyed. This part has what every
    /// place shares; the plants, houses and rocks are in the other parts.
    /// </summary>
    public sealed partial class BuiltMaze : MonoBehaviour
    {
        public const float CellSize = 4f;
        public const float WallThickness = 0.4f;
        public const float WallHeight = 3.2f;
        private const int ChunkCells = 4;
        private const float CrateSize = 1.2f;
        private const float BlockSize = 1.4f;
        private const float Half = CellSize * 0.5f;

        private readonly List<Mesh> _meshes = new List<Mesh>();

        public MazeLayout Maze { get; private set; }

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

            FindHouses();
            if (Stony) PlanStonework();
            AddFloor();
            AddWalls();
            if (Stony) AddPillars();
            foreach (Obstacle obstacle in plan.Obstacles) AddObstacle(obstacle);
            DecorateWalls(plan);
            if (_look.Lawn != null) AddBeds();
            switch (_look.Style)
            {
                case BuildStyle.Hedge:
                case BuildStyle.Jungle:
                    if (Stony) { AddArches(plan); AddLandmarks(); }
                    AddTrees();
                    break;
                case BuildStyle.Rock: AddPeaks(); break;
                default: AddHouses(); break;
            }
            if (_look.Style == BuildStyle.Street) AddRoadMarks();
            if (_look.Style == BuildStyle.Market) AddBunting();
            if (_look.Style == BuildStyle.Jungle) AddCreepers();

            foreach (Chunk chunk in _chunks)
                foreach (KeyValuePair<Material, MeshBatch> part in chunk.Batches) Finish(chunk, part.Value, part.Key);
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
            {
                if (Maze.IsSolid(cell)) continue;
                ChunkAt(Center(cell)).Of(_look.Floor).Floor(Center(cell), CellSize);
            }

            float width = Maze.Width * CellSize, depth = Maze.Height * CellSize;
            var ground = gameObject.AddComponent<BoxCollider>();
            ground.center = new Vector3(width * 0.5f, -0.5f, depth * 0.5f);
            ground.size = new Vector3(width + 2f, 1f, depth + 2f);
        }

        // Walls

        private const int Divider = -1, NoWall = -2;

        private void AddWalls()
        {
            // Rows of walls running east, then north. Runs stop at chunk edges, so that hidden chunks are not drawn, and where another house begins.
            for (int line = 0; line <= Maze.Height; line++)
                AddLine(Maze.Width, line, true);
            for (int line = 0; line <= Maze.Width; line++)
                AddLine(Maze.Height, line, false);
        }

        private void AddLine(int length, int line, bool alongX)
        {
            int start = -1, kind = NoWall;
            for (int i = 0; i <= length; i++)
            {
                int now = i == length ? NoWall : alongX ? WallKind(i, line - 1, i, line, 0) : WallKind(line - 1, i, line, i, 1);
                if (start >= 0 && (now != kind || i % ChunkCells == 0 || Stony && HasPillar(i, line, alongX))) { AddRun(start, i, line, alongX, kind); start = -1; }
                if (now != NoWall && start < 0) (start, kind) = (i, now);
            }
        }

        /// <summary>No wall, a wall between two paths, or the number of the house whose front it is.</summary>
        private int WallKind(int ax, int ay, int bx, int by, int dir)
        {
            bool a = Maze.Inside(ax, ay) && !Maze.IsSolid(Maze.Cell(ax, ay));
            bool b = Maze.Inside(bx, by) && !Maze.IsSolid(Maze.Cell(bx, by));
            if (!a && !b) return NoWall;
            if (a && b) return Maze.Linked(Maze.Cell(ax, ay), dir) ? NoWall : Divider;
            return a ? HouseAt(bx, by) : HouseAt(ax, ay);
        }

        private Material WallOf(int kind) => kind < 0 || _look.Walls.Length == 1 ? _look.Walls[0] : _look.Walls[1 + kind % (_look.Walls.Length - 1)];

        private void AddRun(int from, int to, int line, bool alongX, int kind)
        {
            float middle = (from + to) * 0.5f * CellSize, length = (to - from) * CellSize + WallThickness, at = line * CellSize;
            Vector3 center = alongX ? new Vector3(middle, 0f, at) : new Vector3(at, 0f, middle);
            Vector3 Size(float l, float h, float t) => alongX ? new Vector3(l, h, t) : new Vector3(t, h, l);

            Chunk chunk = ChunkAt(center);
            Vector3 middleOf = center + Vector3.up * (WallHeight * 0.5f), size = Size(length, WallHeight, WallThickness);
            if (Stony)
            {
                AddGardenWall(chunk, from, to, line, alongX, center, length);
                return;
            }
            if (_look.Leafy)
            {
                AddHedge(chunk, center, length, Size);
                return;
            }
            Collide(chunk, middleOf, size);
            MeshBatch trim = chunk.Of(_look.Trim);
            Vector3 along = alongX ? Vector3.right : Vector3.forward, out1 = alongX ? Vector3.forward : Vector3.right;
            switch (_look.Style)
            {
                case BuildStyle.Rock:
                    AddCliff(chunk, center, along, out1, length);
                    return;
                case BuildStyle.Courtyard:
                    chunk.Of(WallOf(kind)).Box(middleOf, size);
                    // Grey bricks at the foot. Too thin to matter for movement, so they have no collider.
                    chunk.Of(_look.Edging).Box(center + Vector3.up * 0.4f, Size(length + 0.07f, 0.8f, WallThickness + 0.07f));
                    if (kind != Divider) return; // The house brings its own roof.
                    const float eave = 0.46f, low = 3.1f, high = 3.46f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 right = Vector3.Cross(Vector3.up, -out1 * side) * (length * 0.5f + 0.06f), edge = center + out1 * (side * eave) + Vector3.up * low, top = center + Vector3.up * high;
                        chunk.Of(_look.Roof).Slope(edge - right, edge + right, top + right, top - right);
                        trim.Sheet(RoofDark, edge + right + Vector3.down * 0.05f, edge - right + Vector3.down * 0.05f, center - right + Vector3.up * (low - 0.05f), center + right + Vector3.up * (low - 0.05f), true);
                        trim.Sheet(RoofDark, edge - right + Vector3.down * 0.05f, edge + right + Vector3.down * 0.05f, edge + right, edge - right);
                        Vector3 end = center + along * (side * (length * 0.5f + 0.06f));
                        trim.Sheet(Lime, end - out1 * eave + Vector3.up * low, end + out1 * eave + Vector3.up * low, end + Vector3.up * high, end + Vector3.up * high, true);
                    }
                    trim.Block(RoofDark, center + Vector3.up * (high + 0.02f), Size(length + 0.2f, 0.12f, 0.14f));
                    return;
                case BuildStyle.Market:
                    chunk.Of(WallOf(kind)).Box(middleOf, size);
                    Color band = Bands[(kind + Bands.Length + 1) % Bands.Length];
                    trim.Block(band, center + Vector3.up * 0.22f, Size(length + 0.05f, 0.44f, WallThickness + 0.05f));
                    if (kind != Divider) return;
                    trim.Block(Cream, center + Vector3.up * (WallHeight + 0.05f), Size(length + 0.12f, 0.12f, WallThickness + 0.14f));
                    for (float x = -length * 0.5f + 0.3f; x < length * 0.5f; x += 0.8f) trim.Block(Cream, center + along * x + Vector3.up * (WallHeight + 0.2f), Size(0.42f, 0.22f, 0.18f));
                    return;
                default:
                    if (kind == Divider) // A fence of boards, with posts and a rail on top.
                    {
                        chunk.Of(_look.Walls[0]).Box(middleOf, Size(length, WallHeight, 0.16f));
                        chunk.Of(_look.Walls[0]).Box(center + Vector3.up * 0.2f, Size(length, 0.4f, WallThickness));
                        for (float x = -length * 0.5f + 0.2f; x < length * 0.5f; x += 2f)
                        {
                            trim.Block(PostWood, center + along * x + Vector3.up * 1.62f, Size(0.2f, 3.24f, WallThickness));
                            trim.Block(White, center + along * x + Vector3.up * 3.28f, Size(0.28f, 0.1f, WallThickness + 0.08f));
                        }
                        trim.Block(PostWood, center + Vector3.up * 3.12f, Size(length, 0.14f, 0.3f));
                        return;
                    }
                    chunk.Of(WallOf(kind)).Box(middleOf, size);
                    trim.Block(Stone, center + Vector3.up * 0.14f, Size(length + 0.05f, 0.28f, WallThickness + 0.05f));
                    trim.Block(White, center + Vector3.up * (WallHeight - 0.04f), Size(length + 0.1f, 0.2f, WallThickness + 0.12f));
                    return;
            }
        }

        // Things to hide behind

        private void AddObstacle(Obstacle obstacle)
        {
            Vector3 center = Center(obstacle.Cell);
            if (obstacle.Kind == ObstacleKind.OpenCorner)
            {
                AddCover(center + new Vector3(Half, 0f, Half), BlockSize);
                return;
            }
            float offset = (CellSize - WallThickness - CrateSize) * 0.5f;
            AddCover(center + Direction(obstacle.Dir) * offset, CrateSize, Direction(obstacle.Dir));
        }

        /// <summary>Something 1.2 m high to hide behind. Only its looks depend on the place. Some stand at a wall, in the given direction.</summary>
        private void AddCover(Vector3 at, float width, Vector3? wall = null)
        {
            const float height = CrateSize;
            Chunk chunk = ChunkAt(at);
            Collide(chunk, at + Vector3.up * (height * 0.5f), new Vector3(width, height, width));
            if (_look.Style == BuildStyle.Rock || _look.Style == BuildStyle.Jungle && _rng.Chance(45))
            {
                AddBoulder(chunk, at, width * 0.56f, height * 1.06f);
                return;
            }
            float wide = width / CrateSize;
            if (Stony)
            {
                AddParkCover(chunk, at, wide, wall);
                return;
            }
            int chosen = _rng.Next(_look.Planters.Length + _look.Covers.Length);
            Matrix4x4 place = Matrix4x4.TRS(at, Quaternion.Euler(0f, _rng.Next(4) * 90f, 0f), new Vector3(wide, 1f, wide));
            if (chosen >= _look.Planters.Length)
            {
                chunk.Of(_look.Trim).Shape(_look.Covers[chosen - _look.Planters.Length], place);
                return;
            }
            chunk.Of(_look.Trim).Shape(_look.Planters[chosen], place);
            Leaves(chunk, at + Vector3.up * 0.86f, 0.36f * wide, 0.56f, 35);
            if (!_rng.Chance(30)) return; // Some have a small tree in them, with a crown above everyone's head.
            chunk.Of(_look.Trim).Shape(_look.SmallTree, Matrix4x4.Translate(at));
            Leaves(chunk, at + Vector3.up * 2.4f, 0.4f, 0.62f, 0);
        }

        // Helpers

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        private float Between(float low, float high) => low + (high - low) * _rng.Next(1000) / 999f;

        private T Pick<T>(T[] all) => all[_rng.Next(all.Length)];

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
            if (material == _look.Plants || material == _look.Lawn || material == _look.Floor || material == _look.Glow || material == _look.Edging && _look.Style != BuildStyle.Courtyard) renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
