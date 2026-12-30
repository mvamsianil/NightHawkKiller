using System;
using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    /// <summary>
    /// The kinds of layout. The last five belong to one place each: homes around courtyards, the lanes of a market,
    /// the blocks of a town, trails through a jungle, and ledges around mountain tops.
    /// </summary>
    public enum MazeFamily { Backtracker, Prim, Braided, Rooms, Ring, Cavern, Hub, Hybrid, Courtyards, Lanes, Blocks, Trails, Ledges }

    /// <summary>Builds a layout from a family, a size and a seed. The same three values always give the same layout.</summary>
    public static partial class MazeGenerator
    {
        /// <summary>Raise this whenever a change here alters existing layouts, then rebuild the library.</summary>
        public const int Version = 1;
        public const int MinWallLoops = 4;
        public const int MinCombatSpaces = 3;

        public static MazeLayout Generate(MazeFamily family, int size, uint seed)
        {
            var maze = new MazeLayout(size, size);
            Rng rng = Rng.Stream(seed, 100u + (uint)family);
            var region = new int[maze.Count];

            switch (family)
            {
                case MazeFamily.Backtracker:
                    Carve(maze, rng, region, 0, 95);
                    AddRooms(maze, rng, rng.Range(1, 3));
                    break;
                case MazeFamily.Prim:
                    Carve(maze, rng, region, 0, 5);
                    AddRooms(maze, rng, rng.Range(1, 3));
                    break;
                case MazeFamily.Braided:
                    Carve(maze, rng, region, 0, rng.Range(40, 90));
                    OpenDeadEnds(maze, rng, region, 0, 100);
                    break;
                case MazeFamily.Rooms:
                    Partition(maze, rng, 0, 0, size, size);
                    break;
                case MazeFamily.Ring: Rings(maze, rng); break;
                case MazeFamily.Cavern: Cavern(maze, rng); break;
                case MazeFamily.Hub: Hub(maze, rng, region); break;
                case MazeFamily.Hybrid: Hybrid(maze, rng, region); break;
                case MazeFamily.Courtyards: Courtyards(maze, rng, region); break;
                case MazeFamily.Lanes: Lanes(maze, rng); break;
                case MazeFamily.Blocks: Blocks(maze, rng); break;
                case MazeFamily.Trails: Trails(maze, rng, region); break;
                case MazeFamily.Ledges: Ledges(maze, rng); break;
                default: throw new ArgumentOutOfRangeException(nameof(family));
            }

            Connect(maze, rng);
            for (int i = 0; i < 50 && MazeAnalysis.CombatSpaces(maze) < MinCombatSpaces; i++) AddRooms(maze, rng, 1);
            AddLoops(maze, rng, region, rng.Range(10, 18));
            if (family == MazeFamily.Braided) OpenDeadEnds(maze, rng, region, 0, 100);
            return maze;
        }

        /// <summary>Growing tree: a high newest-first share winds, a low one branches.</summary>
        private static void Carve(MazeLayout maze, Rng rng, int[] region, int id, int newestPercent)
        {
            var cells = new List<int>();
            for (int i = 0; i < maze.Count; i++) if (region[i] == id && !maze.IsSolid(i)) cells.Add(i);
            if (cells.Count == 0) return;

            var seen = new bool[maze.Count];
            var active = new List<int> { rng.Pick(cells) };
            seen[active[0]] = true;
            var options = new List<int>(4);
            while (active.Count > 0)
            {
                int at = rng.Chance(newestPercent) ? active.Count - 1 : rng.Next(active.Count);
                int cell = active[at];
                options.Clear();
                for (int dir = 0; dir < 4; dir++)
                {
                    int next = maze.Neighbor(cell, dir);
                    if (next >= 0 && !seen[next] && region[next] == id && !maze.IsSolid(next)) options.Add(dir);
                }
                if (options.Count == 0)
                {
                    active.RemoveAt(at);
                    continue;
                }
                int chosen = rng.Pick(options);
                int target = maze.Neighbor(cell, chosen);
                maze.SetLink(cell, chosen, true);
                seen[target] = true;
                active.Add(target);
            }
        }

        private static void OpenDeadEnds(MazeLayout maze, Rng rng, int[] region, int id, int percent)
        {
            var options = new List<int>(4);
            for (int cell = 0; cell < maze.Count; cell++)
            {
                if (region[cell] != id || maze.IsSolid(cell) || maze.Degree(cell) != 1 || !rng.Chance(percent)) continue;
                options.Clear();
                for (int dir = 0; dir < 4; dir++)
                {
                    int next = maze.Neighbor(cell, dir);
                    if (next >= 0 && region[next] == id && !maze.IsSolid(next) && !maze.Linked(cell, dir)) options.Add(dir);
                }
                if (options.Count > 0) maze.SetLink(cell, rng.Pick(options), true);
            }
        }

        private static void AddRooms(MazeLayout maze, Rng rng, int count)
        {
            for (int i = 0; i < count; i++)
            {
                int w = rng.Range(2, 3), h = rng.Range(2, 3);
                if (rng.Chance(25)) { if (rng.Chance(50)) w = 4; else h = 4; }
                OpenRoom(maze, rng.Next(maze.Width - w + 1), rng.Next(maze.Height - h + 1), w, h);
            }
        }

        private static void OpenRoom(MazeLayout maze, int x0, int y0, int w, int h)
        {
            for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
            {
                if (y + 1 < y0 + h) maze.SetLink(maze.Cell(x, y), 0, true);
                if (x + 1 < x0 + w) maze.SetLink(maze.Cell(x, y), 1, true);
            }
        }

        private static void Partition(MazeLayout maze, Rng rng, int x, int y, int w, int h)
        {
            bool mustSplit = w > 4 || h > 4;
            if (!mustSplit && (w * h <= 6 || rng.Chance(55)))
            {
                OpenRoom(maze, x, y, w, h);
                return;
            }
            bool alongX = w == h ? rng.Chance(50) : w > h;
            int length = alongX ? w : h;
            // Slivers one cell wide become the corridors between rooms.
            int least = rng.Chance(30) || length < 4 ? 1 : 2;
            int cut = rng.Range(least, length - least);
            if (alongX)
            {
                Partition(maze, rng, x, y, cut, h);
                Partition(maze, rng, x + cut, y, w - cut, h);
            }
            else
            {
                Partition(maze, rng, x, y, w, cut);
                Partition(maze, rng, x, y + cut, w, h - cut);
            }
        }

        private static void Rings(MazeLayout maze, Rng rng)
        {
            int n = maze.Width;
            int RingOf(int cell)
            {
                int x = maze.X(cell), y = maze.Y(cell);
                return Math.Min(Math.Min(x, y), Math.Min(n - 1 - x, n - 1 - y));
            }

            for (int cell = 0; cell < maze.Count; cell++)
            for (int dir = 0; dir < 2; dir++)
            {
                int next = maze.Neighbor(cell, dir);
                if (next >= 0 && RingOf(next) == RingOf(cell)) maze.SetLink(cell, dir, true);
            }

            for (int ring = 0; ring < n / 2 - 1; ring++)
            {
                var gates = new List<(int cell, int dir)>();
                var along = new List<(int cell, int dir)>();
                for (int cell = 0; cell < maze.Count; cell++)
                {
                    if (RingOf(cell) != ring) continue;
                    for (int dir = 0; dir < 4; dir++)
                    {
                        int next = maze.Neighbor(cell, dir);
                        if (next < 0) continue;
                        if (RingOf(next) == ring + 1) gates.Add((cell, dir));
                        else if (RingOf(next) == ring) along.Add((cell, dir));
                    }
                }
                rng.Shuffle(gates);
                int open = rng.Range(2, 4);
                for (int i = 0; i < open && i < gates.Count; i++) maze.SetLink(gates[i].cell, gates[i].dir, true);
                int blocks = rng.Range(1, 3);
                for (int i = 0; i < blocks; i++)
                {
                    (int cell, int dir) wall = rng.Pick(along);
                    Block(maze, wall.cell, wall.dir);
                }
            }
        }

        private static void Cavern(MazeLayout maze, Rng rng)
        {
            int n = maze.Width;
            for (int fill = 40; ; fill -= 4)
            {
                var solid = new bool[maze.Count];
                for (int i = 0; i < solid.Length; i++) solid[i] = rng.Chance(fill);
                for (int pass = 0; pass < 2; pass++)
                {
                    var next = new bool[solid.Length];
                    for (int i = 0; i < solid.Length; i++)
                    {
                        int around = 0;
                        for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            if (ox == 0 && oy == 0) continue;
                            int x = maze.X(i) + ox, y = maze.Y(i) + oy;
                            // The border counts as half rock, which keeps caves off a perfect square outline.
                            if (!maze.Inside(x, y)) around += (ox + oy) & 1;
                            else if (solid[maze.Cell(x, y)]) around++;
                        }
                        next[i] = around >= 5 || (solid[i] && around >= 4);
                    }
                    solid = next;
                }

                for (int i = 0; i < solid.Length; i++) maze.SetSolid(i, solid[i]);
                for (int i = 0; i < solid.Length; i++)
                {
                    maze.SetLink(i, 0, true);
                    maze.SetLink(i, 1, true);
                }

                int[] best = null;
                int bestSize = 0;
                var counted = new bool[maze.Count];
                for (int i = 0; i < maze.Count; i++)
                {
                    if (solid[i] || counted[i]) continue;
                    int[] reach = maze.Distances(i);
                    int size = 0;
                    for (int j = 0; j < reach.Length; j++) if (reach[j] >= 0) { size++; counted[j] = true; }
                    if (size > bestSize) { bestSize = size; best = reach; }
                }
                if (bestSize * 100 >= n * n * 60)
                {
                    for (int i = 0; i < maze.Count; i++) if (best[i] < 0) maze.SetSolid(i, true);
                    break;
                }
                for (int i = 0; i < maze.Count; i++)
                {
                    maze.SetSolid(i, false);
                    maze.SetLink(i, 0, false);
                    maze.SetLink(i, 1, false);
                }
            }

            // Rock ribs break up long sightlines.
            int ribs = maze.LinkCount() * rng.Range(18, 28) / 100;
            for (int i = 0; i < ribs; i++)
            {
                int cell = rng.Next(maze.Count), dir = rng.Next(4);
                if (maze.Linked(cell, dir)) Block(maze, cell, dir);
            }
        }

        private static void Hub(MazeLayout maze, Rng rng, int[] region)
        {
            int n = maze.Width;
            int w = rng.Range(3, n / 2 - 1), h = rng.Range(3, n / 2 - 1);
            int x0 = (n - w) / 2 + rng.Range(-1, 1), y0 = (n - h) / 2 + rng.Range(-1, 1);
            for (int i = 0; i < maze.Count; i++)
            {
                int x = maze.X(i), y = maze.Y(i);
                bool east = x >= x0 + w, west = x < x0, north = y >= y0 + h, south = y < y0;
                // Pinwheel: each wing owns one side and one corner.
                region[i] = north && !east ? 1 : east && !south ? 2 : south && !west ? 3 : west && !north ? 4 : 0;
            }
            OpenRoom(maze, x0, y0, w, h);
            for (int wing = 1; wing <= 4; wing++)
            {
                Carve(maze, rng, region, wing, rng.Pick(new[] { 5, 50, 95 }));
                JoinRegions(maze, rng, region, 0, wing, rng.Range(1, 2));
                if (rng.Chance(60)) JoinRegions(maze, rng, region, wing, wing % 4 + 1, 1);
            }
        }

        private static void Hybrid(MazeLayout maze, Rng rng, int[] region)
        {
            int n = maze.Width;
            bool vertical = rng.Chance(50);
            int cut = n / 2 + rng.Range(-1, 1);
            for (int i = 0; i < maze.Count; i++) region[i] = (vertical ? maze.X(i) : maze.Y(i)) < cut ? 0 : 1;

            int first = rng.Next(4), second = (first + rng.Range(1, 3)) % 4;
            for (int side = 0; side < 2; side++)
            {
                switch (side == 0 ? first : second)
                {
                    case 0: Carve(maze, rng, region, side, 95); break;
                    case 1: Carve(maze, rng, region, side, 5); break;
                    case 2:
                        Carve(maze, rng, region, side, 60);
                        OpenDeadEnds(maze, rng, region, side, 100);
                        break;
                    default:
                        int from = side == 0 ? 0 : cut, length = side == 0 ? cut : n - cut;
                        if (vertical) Partition(maze, rng, from, 0, length, n);
                        else Partition(maze, rng, 0, from, n, length);
                        break;
                }
            }
            JoinRegions(maze, rng, region, 0, 1, rng.Range(2, 3));
        }

        private static void JoinRegions(MazeLayout maze, Rng rng, int[] region, int a, int b, int count)
        {
            var edges = new List<(int cell, int dir)>();
            for (int cell = 0; cell < maze.Count; cell++)
            for (int dir = 0; dir < 4; dir++)
            {
                int next = maze.Neighbor(cell, dir);
                if (next >= 0 && region[cell] == a && region[next] == b) edges.Add((cell, dir));
            }
            rng.Shuffle(edges);
            for (int i = 0; i < count && i < edges.Count; i++) maze.SetLink(edges[i].cell, edges[i].dir, true);
        }

        /// <summary>Closes an opening, unless that would cut the maze in two.</summary>
        private static void Block(MazeLayout maze, int cell, int dir)
        {
            maze.SetLink(cell, dir, false);
            if (maze.Distances(cell)[maze.Neighbor(cell, dir)] < 0) maze.SetLink(cell, dir, true);
        }

        private static List<(int cell, int dir)> ClosedEdges(MazeLayout maze, Rng rng)
        {
            var edges = new List<(int cell, int dir)>();
            for (int cell = 0; cell < maze.Count; cell++)
            for (int dir = 0; dir < 2; dir++)
            {
                int next = maze.Neighbor(cell, dir);
                if (next >= 0 && !maze.IsSolid(cell) && !maze.IsSolid(next) && !maze.Linked(cell, dir))
                    edges.Add((cell, dir));
            }
            rng.Shuffle(edges);
            return edges;
        }

        /// <summary>Joins any separate parts with as few openings as possible.</summary>
        private static void Connect(MazeLayout maze, Rng rng)
        {
            var parent = new int[maze.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int i)
            {
                while (parent[i] != i) i = parent[i] = parent[parent[i]];
                return i;
            }

            for (int cell = 0; cell < maze.Count; cell++)
            for (int dir = 0; dir < 2; dir++)
                if (maze.Linked(cell, dir)) parent[Find(cell)] = Find(maze.Neighbor(cell, dir));

            foreach ((int cell, int dir) in ClosedEdges(maze, rng))
            {
                int a = Find(cell), b = Find(maze.Neighbor(cell, dir));
                if (a == b) continue;
                parent[a] = b;
                maze.SetLink(cell, dir, true);
            }
        }

        /// <summary>Adds flanking routes. Openings between regions are left alone so chokepoints survive.</summary>
        private static void AddLoops(MazeLayout maze, Rng rng, int[] region, int percent)
        {
            int cells = maze.OpenCells();
            int wanted = ((cells - 1) * (100 + percent) + 99) / 100;
            int links = maze.LinkCount();
            foreach ((int cell, int dir) in ClosedEdges(maze, rng))
            {
                if (links >= wanted && MazeAnalysis.WallLoops(maze) >= MinWallLoops) return;
                if (region[cell] != region[maze.Neighbor(cell, dir)]) continue;
                maze.SetLink(cell, dir, true);
                links++;
            }
        }
    }
}
