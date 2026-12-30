using System;
using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    /// <summary>Layouts that look like real places from above.</summary>
    public static partial class MazeGenerator
    {
        /// <summary>A Chinese housing society: homes around courtyards, each behind a wall with a gate or two, along narrow lanes.</summary>
        private static void Courtyards(MazeLayout maze, Rng rng, int[] region)
        {
            bool[] across = Stripes(maze.Width, rng, 3, 4, false), along = Stripes(maze.Height, rng, 3, 4, false);
            LinkStripes(maze, across, along);
            int home = 0;
            foreach ((int x, int y, int w, int h) in Between(across, along))
            {
                home++;
                // The house takes one side, and sometimes a wing reaches forward. The rest is the courtyard.
                int side = rng.Next(4);
                bool wing = w > 3 && h > 3 && rng.Chance(45);
                for (int cy = y; cy < y + h; cy++)
                    for (int cx = x; cx < x + w; cx++)
                    {
                        region[maze.Cell(cx, cy)] = home;
                        int[] away = { y + h - 1 - cy, x + w - 1 - cx, cy - y, cx - x };
                        bool house = w > 2 && h > 2 && (away[side] == 0 || wing && away[(side + 1) & 3] == 0 && away[side] == 1);
                        if (house) maze.SetSolid(maze.Cell(cx, cy), true);
                    }
                OpenRoom(maze, x, y, w, h);
                if (rng.Chance(55)) BlockSome(maze, rng, x, y, w, h, rng.Range(1, 3));
                JoinRegions(maze, rng, region, home, 0, rng.Range(1, 3));
            }
            BlockLanes(maze, rng, region, 9);
        }

        /// <summary>An Indian market: one wide bazaar, narrow lanes of shops beside it, and many short ways between them.</summary>
        private static void Lanes(MazeLayout maze, Rng rng)
        {
            int n = maze.Width;
            bool turned = rng.Chance(50);
            int At(int along, int lane) => turned ? maze.Cell(lane, along) : maze.Cell(along, lane);
            int forward = turned ? 0 : 1, sideways = turned ? 1 : 0;
            int bazaar = n / 2 - 1 + rng.Range(-1, 1);

            // Blocks of houses between the lanes.
            for (int i = 0; i < n * 2 / 3; i++)
            {
                int w = rng.Range(2, 3), h = rng.Range(1, 2), x = rng.Next(n - w + 1), lane = rng.Next(n - h + 1);
                if (lane <= bazaar + 1 && lane + h > bazaar) continue;
                for (int dx = 0; dx < w; dx++) for (int dy = 0; dy < h; dy++) maze.SetSolid(At(x + dx, lane + dy), true);
            }
            KeepLargest(maze);

            for (int lane = 0; lane < n; lane++)
            {
                bool main = lane == bazaar || lane == bazaar + 1;
                for (int x = 0; x < n; x++)
                {
                    maze.SetLink(At(x, lane), forward, main || rng.Chance(84));
                    maze.SetLink(At(x, lane), sideways, lane == bazaar || rng.Chance(main || lane == bazaar - 1 ? 36 : 24));
                }
            }
            AddRooms(maze, rng, 1); // A small square, where the fountain would be.
        }

        /// <summary>An American town: streets that cross at right angles around blocks of houses, an avenue, and alleys and back yards.</summary>
        private static void Blocks(MazeLayout maze, Rng rng)
        {
            bool[] across = Stripes(maze.Width, rng, 2, 3, true), along = Stripes(maze.Height, rng, 2, 3, rng.Chance(50));
            foreach ((int x, int y, int w, int h) in Between(across, along))
            {
                int kind = rng.Next(100);
                bool upright = w == h ? rng.Chance(50) : w > h;
                int alley = kind < 50 ? (upright ? x + rng.Next(w) : y + rng.Next(h)) : -1;
                for (int cy = y; cy < y + h; cy++)
                    for (int cx = x; cx < x + w; cx++)
                    {
                        bool open = alley >= 0 ? (upright ? cx : cy) == alley : kind < 72 && w * h > 4 && cx > x && cy > y;
                        if (!open) maze.SetSolid(maze.Cell(cx, cy), true);
                    }
                if (alley >= 0) // A way through between the houses, or closed by a fence at one end.
                {
                    for (int i = 0; i + 1 < (upright ? h : w); i++) maze.SetLink(upright ? maze.Cell(alley, y + i) : maze.Cell(x + i, alley), upright ? 0 : 1, true);
                    int first = upright ? maze.Cell(alley, y) : maze.Cell(x, alley), last = upright ? maze.Cell(alley, y + h - 1) : maze.Cell(x + w - 1, alley);
                    bool both = rng.Chance(70), front = rng.Chance(50);
                    if (both || front) maze.SetLink(first, upright ? 2 : 3, true);
                    if (both || !front) maze.SetLink(last, upright ? 0 : 1, true);
                }
                else OpenRoom(maze, x, y, w, h); // A back yard. The gate comes when everything is joined up.
            }
            LinkStripes(maze, across, along);
            BlockLanes(maze, rng, null, 12);
        }

        /// <summary>A jungle: winding trails around thickets, with a few clearings.</summary>
        private static void Trails(MazeLayout maze, Rng rng, int[] region)
        {
            int n = maze.Width;
            for (int i = 0; i < n * n / 18; i++)
            {
                int x = rng.Next(n), y = rng.Next(n), size = rng.Range(1, 3);
                for (int k = 0; k < size; k++)
                {
                    maze.SetSolid(maze.Cell(x, y), true);
                    if (rng.Chance(50)) x = Math.Min(n - 1, x + 1); else y = Math.Min(n - 1, y + 1);
                }
            }
            KeepLargest(maze);
            Carve(maze, rng, region, 0, rng.Range(68, 88));
            OpenDeadEnds(maze, rng, region, 0, 45);
            AddRooms(maze, rng, rng.Range(3, 4));
        }

        /// <summary>Mountains: ledges that run around the peaks at the same height, with few ways up or down.</summary>
        private static void Ledges(MazeLayout maze, Rng rng)
        {
            int n = maze.Width, peaks = rng.Range(2, 2 + n / 6);
            // Whole numbers only, in tenths of a cell: a phone may round fractions in another way, and would get another maze.
            var top = new List<(int x, int y, int size)>();
            for (int i = 0; i < peaks; i++) top.Add((rng.Next(n * 10), rng.Next(n * 10), rng.Range(7, 18)));
            var bumps = new int[(n / 3 + 2) * (n / 3 + 2)];
            for (int i = 0; i < bumps.Length; i++) bumps[i] = rng.Range(-9, 9);
            int Bump(int x, int y) => bumps[y * (n / 3 + 2) + x];
            var level = new int[maze.Count];
            for (int cell = 0; cell < maze.Count; cell++)
            {
                int x = maze.X(cell), y = maze.Y(cell), down = int.MaxValue;
                foreach ((int px, int py, int size) in top) down = Math.Min(down, Root((x * 10 - px) * (x * 10 - px) + (y * 10 - py) * (y * 10 - py)) - size);
                if (down < 0) maze.SetSolid(cell, true);
                int bx = x / 3, by = y / 3, fx = x % 3, fy = y % 3;
                down += ((Bump(bx, by) * (3 - fx) + Bump(bx + 1, by) * fx) * (3 - fy) + (Bump(bx, by + 1) * (3 - fx) + Bump(bx + 1, by + 1) * fx) * fy) / 9;
                level[cell] = Math.Max(0, down) / 13;
            }
            KeepLargest(maze);
            for (int cell = 0; cell < maze.Count; cell++)
                for (int dir = 0; dir < 2; dir++)
                {
                    int next = maze.Neighbor(cell, dir);
                    if (next >= 0 && (level[next] == level[cell] || rng.Chance(7))) maze.SetLink(cell, dir, true);
                }
            BlockLanes(maze, rng, null, 8);
        }

        // Helpers

        /// <summary>The square root, rounded down.</summary>
        private static int Root(int value)
        {
            int root = 0;
            while ((root + 1) * (root + 1) <= value) root++;
            return root;
        }

        /// <summary>Which rows or columns are streets. The blocks between them are as wide as asked, and one street may be a wide avenue.</summary>
        private static bool[] Stripes(int n, Rng rng, int least, int most, bool avenue)
        {
            while (true)
            {
                var street = new bool[n];
                bool wide = avenue, fits = true;
                int at = rng.Chance(50) ? 0 : rng.Range(least, most);
                while (at < n)
                {
                    street[at++] = true;
                    if (wide && at < n && rng.Chance(45)) { street[at++] = true; wide = false; }
                    if (at == n) break;
                    int block = rng.Range(least, most);
                    if (at + block > n) { fits = false; break; }
                    at += block;
                }
                if (fits && !(avenue && wide)) return street;
            }
        }

        private static void LinkStripes(MazeLayout maze, bool[] across, bool[] along)
        {
            bool Street(int cell) => across[maze.X(cell)] || along[maze.Y(cell)];
            for (int cell = 0; cell < maze.Count; cell++)
                for (int dir = 0; dir < 2; dir++)
                {
                    int next = maze.Neighbor(cell, dir);
                    if (next >= 0 && Street(cell) && Street(next)) maze.SetLink(cell, dir, true);
                }
        }

        /// <summary>The blocks that the streets leave over.</summary>
        private static IEnumerable<(int x, int y, int w, int h)> Between(bool[] across, bool[] along)
        {
            for (int y = 0; y < along.Length; y++)
            {
                if (along[y] || y > 0 && !along[y - 1]) continue;
                int h = 1;
                while (y + h < along.Length && !along[y + h]) h++;
                for (int x = 0; x < across.Length; x++)
                {
                    if (across[x] || x > 0 && !across[x - 1]) continue;
                    int w = 1;
                    while (x + w < across.Length && !across[x + w]) w++;
                    yield return (x, y, w, h);
                }
            }
        }

        private static void BlockSome(MazeLayout maze, Rng rng, int x, int y, int w, int h, int count)
        {
            for (int i = 0; i < count; i++)
            {
                int cell = maze.Cell(x + rng.Next(w), y + rng.Next(h)), dir = rng.Next(4);
                if (maze.Linked(cell, dir)) Block(maze, cell, dir);
            }
        }

        /// <summary>Walls across some of the ways, so that nobody sees from one end of the maze to the other.</summary>
        private static void BlockLanes(MazeLayout maze, Rng rng, int[] region, int percent)
        {
            for (int cell = 0; cell < maze.Count; cell++)
                for (int dir = 0; dir < 2; dir++)
                    if (maze.Linked(cell, dir) && (region == null || region[cell] == 0 && region[maze.Neighbor(cell, dir)] == 0) && rng.Chance(percent)) Block(maze, cell, dir);
        }

        /// <summary>Fills up pockets that nobody could reach.</summary>
        private static void KeepLargest(MazeLayout maze)
        {
            var group = new int[maze.Count];
            var size = new List<int> { 0 };
            var queue = new Queue<int>();
            for (int start = 0; start < maze.Count; start++)
            {
                if (group[start] > 0 || maze.IsSolid(start)) continue;
                group[start] = size.Count;
                size.Add(0);
                queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    int cell = queue.Dequeue();
                    size[group[start]]++;
                    for (int dir = 0; dir < 4; dir++)
                    {
                        int next = maze.Neighbor(cell, dir);
                        if (next < 0 || group[next] > 0 || maze.IsSolid(next)) continue;
                        group[next] = group[start];
                        queue.Enqueue(next);
                    }
                }
            }
            int best = 1;
            for (int i = 2; i < size.Count; i++) if (size[i] > size[best]) best = i;
            for (int cell = 0; cell < maze.Count; cell++) if (group[cell] != best) maze.SetSolid(cell, true);
        }
    }
}
