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

        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<Vector3> _lanterns = new List<Vector3>();

        public MazeLayout Maze { get; private set; }
        public IReadOnlyList<Vector3> Lanterns => _lanterns;

        private sealed class Chunk
        {
            public GameObject Root;
            public readonly MeshBatch Wall = new MeshBatch(), Trim = new MeshBatch(), Floor = new MeshBatch(), Lamp = new MeshBatch();
        }

        private Chunk[] _chunks;
        private int _chunksAcross;

        public static BuiltMaze Build(MissionPlan plan, MazeMaterials materials)
        {
            var built = new GameObject("Maze " + plan.Id).AddComponent<BuiltMaze>();
            built.Construct(plan, materials);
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

        private void Construct(MissionPlan plan, MazeMaterials materials)
        {
            Maze = plan.Maze;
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
            foreach (WallSpot spot in plan.Lanterns) AddLantern(spot);

            foreach (Chunk chunk in _chunks)
            {
                Finish(chunk, chunk.Wall, materials.wall, "Walls");
                Finish(chunk, chunk.Trim, materials.trim, "Trim");
                Finish(chunk, chunk.Floor, materials.floor, "Floor");
                Finish(chunk, chunk.Lamp, materials.lamp, "Lamps");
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
                if (!Maze.IsSolid(cell)) ChunkAt(Center(cell)).Floor.Floor(Center(cell), CellSize);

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
            Solid(chunk, chunk.Wall, center + Vector3.up * (WallHeight * 0.5f), Size(length, WallHeight, WallThickness));
            chunk.Trim.Box(center + Vector3.up * (WallHeight + 0.06f), Size(length + 0.16f, 0.12f, WallThickness + 0.16f));
            // A low plinth breaks up the flat wall face. Too thin to matter for movement, so it has no collider.
            chunk.Trim.Box(center + Vector3.up * 0.09f, Size(length + 0.06f, 0.18f, WallThickness + 0.06f));
        }

        private void AddObstacle(Obstacle obstacle)
        {
            Vector3 center = Center(obstacle.Cell);
            Chunk chunk = ChunkAt(center);
            if (obstacle.Kind == ObstacleKind.OpenCorner)
            {
                Vector3 corner = center + new Vector3(CellSize * 0.5f, 0f, CellSize * 0.5f);
                Solid(chunk, chunk.Wall, corner + Vector3.up * 0.6f, new Vector3(BlockSize, 1.2f, BlockSize));
                chunk.Trim.Box(corner + Vector3.up * 1.24f, new Vector3(BlockSize + 0.1f, 0.08f, BlockSize + 0.1f));
                return;
            }
            float offset = (CellSize - WallThickness - CrateSize) * 0.5f;
            Solid(chunk, chunk.Trim, center + Direction(obstacle.Dir) * offset + Vector3.up * (CrateSize * 0.5f), Vector3.one * CrateSize);
        }

        private void AddLantern(WallSpot spot)
        {
            Vector3 outward = Direction(spot.Dir);
            Vector3 position = Center(spot.Cell) + outward * ((CellSize - WallThickness) * 0.5f - 0.2f) + Vector3.up * 2.3f;
            Chunk chunk = ChunkAt(position);
            chunk.Lamp.Box(position, new Vector3(0.22f, 0.32f, 0.22f));
            chunk.Trim.Box(position + Vector3.up * 0.2f, new Vector3(0.32f, 0.06f, 0.32f));
            chunk.Trim.Box(position + Vector3.down * 0.18f, new Vector3(0.28f, 0.04f, 0.28f));
            _lanterns.Add(position - outward * 0.3f);
        }

        private static void Solid(Chunk chunk, MeshBatch batch, Vector3 center, Vector3 size)
        {
            batch.Box(center, size);
            var collider = chunk.Root.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }

        private void Finish(Chunk chunk, MeshBatch batch, Material material, string part)
        {
            if (batch.IsEmpty) return;
            Mesh mesh = batch.ToMesh(part);
            _meshes.Add(mesh);
            var holder = new GameObject(part);
            holder.transform.SetParent(chunk.Root.transform, false);
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            holder.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
