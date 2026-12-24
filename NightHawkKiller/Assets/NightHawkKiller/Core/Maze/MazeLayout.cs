namespace NightHawkKiller.Core
{
    /// <summary>A grid of cells and the openings between them. Directions: 0 north (+y), 1 east (+x), 2 south, 3 west.</summary>
    public sealed class MazeLayout
    {
        private static readonly int[] Dx = { 0, 1, 0, -1 };
        private static readonly int[] Dy = { 1, 0, -1, 0 };

        private readonly byte[] _links;
        private readonly bool[] _solid;

        public int Width { get; }
        public int Height { get; }
        public int Count => _links.Length;

        public MazeLayout(int width, int height)
        {
            Width = width;
            Height = height;
            _links = new byte[width * height];
            _solid = new bool[width * height];
        }

        public static int Opposite(int dir) => (dir + 2) & 3;
        public static int DeltaX(int dir) => Dx[dir];
        public static int DeltaY(int dir) => Dy[dir];

        public int Cell(int x, int y) => y * Width + x;
        public int X(int cell) => cell % Width;
        public int Y(int cell) => cell / Width;
        public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        /// <summary>The adjacent cell, or -1 beyond the edge of the grid.</summary>
        public int Neighbor(int cell, int dir)
        {
            int x = X(cell) + Dx[dir], y = Y(cell) + Dy[dir];
            return Inside(x, y) ? Cell(x, y) : -1;
        }

        public bool IsSolid(int cell) => _solid[cell];
        public void SetSolid(int cell, bool solid) => _solid[cell] = solid;
        public int LinkMask(int cell) => _links[cell];
        public bool Linked(int cell, int dir) => (_links[cell] & (1 << dir)) != 0;

        public void SetLink(int cell, int dir, bool open)
        {
            int other = Neighbor(cell, dir);
            if (other < 0 || _solid[cell] || _solid[other]) return;
            Write(cell, dir, open);
            Write(other, Opposite(dir), open);
        }

        private void Write(int cell, int dir, bool open)
        {
            if (open) _links[cell] |= (byte)(1 << dir);
            else _links[cell] &= (byte)~(1 << dir);
        }

        public int Degree(int cell)
        {
            int mask = _links[cell];
            return (mask & 1) + ((mask >> 1) & 1) + ((mask >> 2) & 1) + (mask >> 3);
        }

        public int OpenCells()
        {
            int count = 0;
            foreach (bool solid in _solid) if (!solid) count++;
            return count;
        }

        public int LinkCount()
        {
            int total = 0;
            for (int i = 0; i < Count; i++) total += Degree(i);
            return total / 2;
        }

        /// <summary>Whether the four cells sharing the corner north-east of (x, y) form one open space.</summary>
        public bool IsOpenCorner(int x, int y)
        {
            if (x < 0 || y < 0 || x + 1 >= Width || y + 1 >= Height) return false;
            int a = Cell(x, y), d = Cell(x + 1, y + 1);
            return Linked(a, 0) && Linked(a, 1) && Linked(d, 2) && Linked(d, 3);
        }

        /// <summary>Steps from a cell to every other cell; -1 where there is no way through.</summary>
        public int[] Distances(int from)
        {
            var result = new int[Count];
            Distances(from, result, new int[Count]);
            return result;
        }

        /// <summary>The same into arrays the caller keeps, for use during play without creating garbage.</summary>
        public void Distances(int from, int[] result, int[] queue)
        {
            for (int i = 0; i < Count; i++) result[i] = -1;
            if (from < 0 || _solid[from]) return;
            int head = 0, tail = 0;
            result[from] = 0;
            queue[tail++] = from;
            while (head < tail)
            {
                int cell = queue[head++];
                for (int dir = 0; dir < 4; dir++)
                {
                    if (!Linked(cell, dir)) continue;
                    int next = Neighbor(cell, dir);
                    if (result[next] >= 0) continue;
                    result[next] = result[cell] + 1;
                    queue[tail++] = next;
                }
            }
        }

        /// <summary>
        /// Whether a straight line between two cell centres is free of walls. A line that grazes a corner
        /// counts as clear if either way around is open, so "hidden" is never claimed wrongly.
        /// </summary>
        public bool InSight(int from, int to)
        {
            int x = X(from), y = Y(from);
            int dx = X(to) - x, dy = Y(to) - y;
            int nx = System.Math.Abs(dx), ny = System.Math.Abs(dy);
            int dirX = dx > 0 ? 1 : 3, dirY = dy > 0 ? 0 : 2;
            int cell = from;
            for (int ix = 0, iy = 0; ix < nx || iy < ny;)
            {
                int side = (1 + 2 * ix) * ny - (1 + 2 * iy) * nx;
                if (side == 0)
                {
                    bool viaX = Linked(cell, dirX) && Linked(Neighbor(cell, dirX), dirY);
                    bool viaY = Linked(cell, dirY) && Linked(Neighbor(cell, dirY), dirX);
                    if (!viaX && !viaY) return false;
                    cell = Neighbor(Neighbor(cell, dirX), dirY);
                    ix++;
                    iy++;
                }
                else
                {
                    int dir = side < 0 ? dirX : dirY;
                    if (!Linked(cell, dir)) return false;
                    cell = Neighbor(cell, dir);
                    if (side < 0) ix++; else iy++;
                }
            }
            return true;
        }
    }
}
