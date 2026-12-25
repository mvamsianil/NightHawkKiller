using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NightHawkKiller.Core
{
    public sealed class LayoutEntry
    {
        public int Number { get; }
        public MazeFamily Family { get; }
        public int Size { get; }
        public uint Seed { get; }
        public ulong Shape { get; }
        public ulong Structure { get; }

        public LayoutEntry(int number, MazeFamily family, int size, uint seed, ulong shape, ulong structure)
        {
            Number = number;
            Family = family;
            Size = size;
            Seed = seed;
            Shape = shape;
            Structure = structure;
        }

        public MazeLayout Generate() => MazeGenerator.Generate(Family, Size, Seed);
    }

    /// <summary>The accepted layouts: each valid, and each different from all others in shape, structure and feel.</summary>
    public sealed class LayoutLibrary
    {
        public const double MinDifference = 0.05;
        public static readonly int[] Sizes = { 10, 12, 14, 16 };

        public IReadOnlyList<LayoutEntry> Entries { get; }

        private LayoutLibrary(List<LayoutEntry> entries) => Entries = entries;

        /// <summary>Tries seeds in order until every family has enough accepted layouts at every size.</summary>
        public static LayoutLibrary Build(int perFamilyAndSize, out int rejected)
        {
            var entries = new List<LayoutEntry>();
            var features = new List<double[]>();
            var shapes = new HashSet<ulong>();
            var structures = new HashSet<ulong>();
            rejected = 0;
            foreach (int size in Sizes)
            foreach (MazeFamily family in Enum.GetValues(typeof(MazeFamily)))
            {
                int accepted = 0;
                for (uint seed = 1; accepted < perFamilyAndSize; seed++)
                {
                    if (seed > 5000) throw new InvalidOperationException($"Not enough distinct {family} layouts at size {size}.");
                    MazeLayout maze = MazeGenerator.Generate(family, size, seed);
                    ulong shape = MazeAnalysis.ShapeHash(maze), structure = MazeAnalysis.StructureHash(maze);
                    double[] feel = MazeAnalysis.Features(maze);
                    if (MissionValidator.CheckLayout(maze) != null || shapes.Contains(shape) || structures.Contains(structure)
                        || features.Exists(other => MazeAnalysis.Difference(feel, other) < MinDifference))
                    {
                        rejected++;
                        continue;
                    }
                    shapes.Add(shape);
                    structures.Add(structure);
                    features.Add(feel);
                    entries.Add(new LayoutEntry(entries.Count + 1, family, size, seed, shape, structure));
                    accepted++;
                }
            }
            return new LayoutLibrary(entries);
        }

        /// <summary>A new valid layout for a mission beyond the library.</summary>
        public static LayoutEntry Fresh(int number, int size, Rng rng)
        {
            int families = Enum.GetValues(typeof(MazeFamily)).Length;
            while (true)
            {
                var entry = new LayoutEntry(number, (MazeFamily)rng.Next(families), size, (uint)rng.Next(int.MaxValue), 0, 0);
                if (MissionValidator.CheckLayout(entry.Generate()) == null) return entry;
            }
        }

        public string Write()
        {
            var text = new StringBuilder();
            text.Append("generator ").Append(MazeGenerator.Version).Append('\n');
            foreach (LayoutEntry e in Entries)
                text.Append(e.Number).Append(' ').Append(e.Family).Append(' ').Append(e.Size).Append(' ').Append(e.Seed)
                    .Append(' ').Append(e.Shape.ToString("X16")).Append(' ').Append(e.Structure.ToString("X16")).Append('\n');
            return text.ToString();
        }

        public static LayoutLibrary Parse(string text)
        {
            string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length < 2 || lines[0] != "generator " + MazeGenerator.Version)
                throw new FormatException("The layout library does not match this generator. Rebuild it.");
            var entries = new List<LayoutEntry>(lines.Length - 1);
            for (int i = 1; i < lines.Length; i++)
            {
                string[] part = lines[i].Split(' ');
                CultureInfo plain = CultureInfo.InvariantCulture;
                entries.Add(new LayoutEntry(int.Parse(part[0], plain), (MazeFamily)Enum.Parse(typeof(MazeFamily), part[1]),
                    int.Parse(part[2], plain), uint.Parse(part[3], plain),
                    ulong.Parse(part[4], NumberStyles.HexNumber, plain), ulong.Parse(part[5], NumberStyles.HexNumber, plain)));
            }
            return new LayoutLibrary(entries);
        }

        /// <summary>
        /// Picks a layout of one size, avoiding recent ones. Never avoids more than half the choices,
        /// so the pick stays unpredictable.
        /// </summary>
        public LayoutEntry Choose(int size, IReadOnlyList<int> recentNewestFirst, Rng rng)
        {
            var choices = new List<LayoutEntry>();
            foreach (LayoutEntry entry in Entries) if (entry.Size == size) choices.Add(entry);
            if (choices.Count == 0) throw new ArgumentException("No layouts of size " + size);
            int removable = choices.Count / 2;
            for (int i = 0; i < recentNewestFirst.Count && removable > 0; i++)
                if (choices.RemoveAll(e => e.Number == recentNewestFirst[i]) > 0) removable--;
            return rng.Pick(choices);
        }
    }
}
