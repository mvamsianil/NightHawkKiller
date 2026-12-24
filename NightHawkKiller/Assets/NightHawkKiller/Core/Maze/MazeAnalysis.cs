using System;
using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    /// <summary>Measures layouts, to prove that two of them are genuinely different.</summary>
    public static class MazeAnalysis
    {
        /// <summary>Loops around walls, not counting the trivial ones inside open rooms.</summary>
        public static int WallLoops(MazeLayout maze)
        {
            int corners = 0;
            for (int y = 0; y < maze.Height; y++)
            for (int x = 0; x < maze.Width; x++)
                if (maze.IsOpenCorner(x, y)) corners++;
            return maze.LinkCount() - maze.OpenCells() + 1 - corners;
        }

        /// <summary>Separate open areas of 2×2 cells, about 58 m² each.</summary>
        public static int CombatSpaces(MazeLayout maze)
        {
            var used = new bool[maze.Count];
            int count = 0;
            for (int y = 0; y < maze.Height; y++)
            for (int x = 0; x < maze.Width; x++)
            {
                if (!maze.IsOpenCorner(x, y)) continue;
                int a = maze.Cell(x, y), b = a + 1, c = a + maze.Width, d = c + 1;
                if (used[a] || used[b] || used[c] || used[d]) continue;
                used[a] = used[b] = used[c] = used[d] = true;
                count++;
            }
            return count;
        }

        /// <summary>The same for a layout and all its rotations and mirror images.</summary>
        public static ulong ShapeHash(MazeLayout maze)
        {
            int n = maze.Width;
            if (n != maze.Height) throw new ArgumentException("Layouts must be square.");
            byte[] best = null;
            for (int form = 0; form < 8; form++)
            {
                var map = new byte[maze.Count];
                for (int cell = 0; cell < maze.Count; cell++)
                {
                    int x = maze.X(cell), y = maze.Y(cell);
                    if (form >= 4) x = n - 1 - x;
                    for (int turn = 0; turn < (form & 3); turn++) (x, y) = (y, n - 1 - x);
                    int mask = maze.IsSolid(cell) ? 16 : 0;
                    for (int dir = 0; dir < 4; dir++)
                    {
                        if (!maze.Linked(cell, dir)) continue;
                        int moved = form >= 4 ? (4 - dir) & 3 : dir;
                        mask |= 1 << ((moved + form) & 3);
                    }
                    map[y * n + x] = (byte)mask;
                }
                if (best == null || Compare(map, best) < 0) best = map;
            }
            ulong hash = (ulong)n;
            foreach (byte value in best) hash = Rng.Mix(hash ^ value);
            return hash;
        }

        private static int Compare(byte[] a, byte[] b)
        {
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return a[i] - b[i];
            return 0;
        }

        /// <summary>
        /// Weisfeiler–Lehman hash of the junction graph: dead ends and junctions, with plain corridors
        /// collapsed into single edges. Equivalent graphs always share a hash.
        /// </summary>
        public static ulong StructureHash(MazeLayout maze)
        {
            var nodes = new List<int>();
            var id = new int[maze.Count];
            for (int i = 0; i < maze.Count; i++)
            {
                id[i] = -1;
                if (maze.IsSolid(i) || maze.Degree(i) == 2) continue;
                id[i] = nodes.Count;
                nodes.Add(i);
            }

            var edges = new List<int>[nodes.Count];
            var label = new ulong[nodes.Count];
            for (int i = 0; i < nodes.Count; i++)
            {
                edges[i] = new List<int>(4);
                label[i] = Rng.Mix((ulong)maze.Degree(nodes[i]));
                for (int dir = 0; dir < 4; dir++)
                    if (maze.Linked(nodes[i], dir)) edges[i].Add(id[Follow(maze, id, nodes[i], dir)]);
            }

            var around = new List<ulong>(4);
            for (int round = 0; round < 12; round++)
            {
                var next = new ulong[label.Length];
                for (int i = 0; i < label.Length; i++)
                {
                    around.Clear();
                    foreach (int other in edges[i]) around.Add(label[other]);
                    around.Sort();
                    ulong hash = Rng.Mix(label[i]);
                    foreach (ulong value in around) hash = Rng.Mix(hash ^ value);
                    next[i] = hash;
                }
                label = next;
            }
            Array.Sort(label);
            ulong total = (ulong)label.Length;
            foreach (ulong value in label) total = Rng.Mix(total ^ value);
            return total;
        }

        private static int Follow(MazeLayout maze, int[] id, int cell, int dir)
        {
            while (true)
            {
                cell = maze.Neighbor(cell, dir);
                if (id[cell] >= 0) return cell;
                int back = MazeLayout.Opposite(dir);
                for (int next = 0; next < 4; next++)
                    if (next != back && maze.Linked(cell, next)) { dir = next; break; }
            }
        }

        /// <summary>How a layout plays, as numbers between roughly 0 and 1.</summary>
        public static double[] Features(MazeLayout maze)
        {
            double cells = maze.OpenCells();
            int dead = 0, three = 0, four = 0, runs = 0, roomy = 0;
            for (int cell = 0; cell < maze.Count; cell++)
            {
                if (maze.IsSolid(cell)) continue;
                int degree = maze.Degree(cell);
                if (degree == 1) dead++;
                if (degree == 3) three++;
                if (degree == 4) four++;
                if (maze.Linked(cell, 0) && !maze.Linked(cell, 2)) runs++;
                if (maze.Linked(cell, 1) && !maze.Linked(cell, 3)) runs++;
                int x = maze.X(cell), y = maze.Y(cell);
                if (maze.IsOpenCorner(x, y) || maze.IsOpenCorner(x - 1, y) || maze.IsOpenCorner(x, y - 1)
                    || maze.IsOpenCorner(x - 1, y - 1)) roomy++;
            }

            int start = 0;
            while (maze.IsSolid(start)) start++;
            int longest = Farthest(maze, Farthest(maze, start).cell).distance;
            return new[]
            {
                dead / cells, three / cells, four / cells, roomy / cells,
                Math.Min(1.0, WallLoops(maze) / cells * 3.0),
                Math.Min(1.0, maze.LinkCount() / (double)Math.Max(1, runs) / 6.0),
                Math.Min(1.0, longest / cells * 1.5),
                cells / maze.Count
            };
        }

        public static double Difference(double[] a, double[] b)
        {
            double sum = 0;
            for (int i = 0; i < a.Length; i++) sum += (a[i] - b[i]) * (a[i] - b[i]);
            return Math.Sqrt(sum);
        }

        private static (int cell, int distance) Farthest(MazeLayout maze, int from)
        {
            int[] distances = maze.Distances(from);
            int best = from;
            for (int i = 0; i < distances.Length; i++) if (distances[i] > distances[best]) best = i;
            return (best, distances[best]);
        }
    }
}
