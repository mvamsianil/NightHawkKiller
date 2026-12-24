using System;
using System.Collections.Generic;
using NightHawkKiller.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NightHawkKiller.Tests
{
    public class MazeTests
    {
        private static LayoutLibrary _library;

        private static LayoutLibrary Library => _library ??= LayoutLibrary.Parse(
            AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/NightHawkKiller/Data/Layouts.txt").text);

        private static Difficulty DifficultyOf(LayoutEntry entry) =>
            (Difficulty)(Array.IndexOf(LayoutLibrary.Sizes, entry.Size) + 1);

        [Test]
        public void Library_HasOverAHundredValidLayouts_AllDistinct()
        {
            Assert.GreaterOrEqual(Library.Entries.Count, 100);
            var shapes = new HashSet<ulong>();
            var structures = new HashSet<ulong>();
            var features = new List<double[]>();
            foreach (LayoutEntry entry in Library.Entries)
            {
                MazeLayout maze = entry.Generate();
                Assert.IsNull(MissionValidator.CheckLayout(maze), "layout " + entry.Number);
                Assert.AreEqual(entry.Shape, MazeAnalysis.ShapeHash(maze), "generator changed: rebuild the library");
                Assert.AreEqual(entry.Structure, MazeAnalysis.StructureHash(maze));
                Assert.IsTrue(shapes.Add(entry.Shape), "repeated shape " + entry.Number);
                Assert.IsTrue(structures.Add(entry.Structure), "repeated structure " + entry.Number);
                double[] feel = MazeAnalysis.Features(maze);
                foreach (double[] other in features)
                    Assert.GreaterOrEqual(MazeAnalysis.Difference(feel, other), LayoutLibrary.MinDifference);
                features.Add(feel);
            }
        }

        [Test]
        public void ShapeHash_IgnoresRotationAndMirroring()
        {
            foreach (LayoutEntry entry in Library.Entries)
            {
                MazeLayout maze = entry.Generate();
                Assert.AreEqual(entry.Shape, MazeAnalysis.ShapeHash(Transform(maze, (x, y, n) => (y, n - 1 - x))), "rotated");
                Assert.AreEqual(entry.Shape, MazeAnalysis.ShapeHash(Transform(maze, (x, y, n) => (n - 1 - x, y))), "mirrored");
            }
        }

        private static MazeLayout Transform(MazeLayout maze, Func<int, int, int, (int x, int y)> move)
        {
            int n = maze.Width;
            var result = new MazeLayout(n, n);
            int Moved(int cell)
            {
                (int x, int y) = move(maze.X(cell), maze.Y(cell), n);
                return result.Cell(x, y);
            }
            for (int i = 0; i < maze.Count; i++) result.SetSolid(Moved(i), maze.IsSolid(i));
            for (int i = 0; i < maze.Count; i++)
            for (int dir = 0; dir < 4; dir++)
            {
                if (!maze.Linked(i, dir)) continue;
                int from = Moved(i), to = Moved(maze.Neighbor(i, dir));
                for (int d = 0; d < 4; d++) if (result.Neighbor(from, d) == to) result.SetLink(from, d, true);
            }
            return result;
        }

        [Test]
        public void TenThousandMissions_AreValid_AndUnique()
        {
            var ids = new HashSet<string>();
            for (uint i = 0; i < 10000; i++)
            {
                LayoutEntry entry = Library.Entries[(int)(i % Library.Entries.Count)];
                MissionPlan plan = MissionPlanner.Create(entry, DifficultyOf(entry), (uint)Rng.Mix(i));
                Assert.IsNull(MissionValidator.Check(plan), plan.Id);
                Assert.IsTrue(ids.Add(plan.Id));
            }
        }

        [Test]
        public void SameSeed_GivesTheSameMission()
        {
            foreach (LayoutEntry entry in Library.Entries)
            {
                MissionPlan a = MissionPlanner.Create(entry, DifficultyOf(entry), 77), b = MissionPlanner.Create(entry, DifficultyOf(entry), 77);
                Assert.AreEqual(a.Id, b.Id);
                Assert.AreEqual(a.Entrance, b.Entrance);
                Assert.AreEqual(a.Exit, b.Exit);
                CollectionAssert.AreEqual(a.Spawns, b.Spawns);
                CollectionAssert.AreEqual(a.PatrolEnds, b.PatrolEnds);
                CollectionAssert.AreEqual(a.AmmoPickups, b.AmmoPickups);
                CollectionAssert.AreEqual(a.Obstacles, b.Obstacles);
                CollectionAssert.AreEqual(a.Lanterns, b.Lanterns);
            }
        }

        [Test]
        public void Replacements_AppearFarAway_OutOfSight_AndNotWhereTheLastOneFell()
        {
            for (uint i = 0; i < 2000; i++)
            {
                LayoutEntry entry = Library.Entries[(int)(i % Library.Entries.Count)];
                MissionPlan plan = MissionPlanner.Create(entry, DifficultyOf(entry), i);
                int fell = plan.Spawns[0], player = plan.PatrolEnds[0];
                List<int> others = plan.Spawns.GetRange(1, 9);
                int cell = MissionPlanner.PickReplacement(plan, player, fell, others, new Rng(i));
                Assert.GreaterOrEqual(cell, 0, plan.Id);
                Assert.AreNotEqual(fell, cell);
                CollectionAssert.DoesNotContain(others, cell);
                Assert.IsFalse(plan.Maze.InSight(player, cell), plan.Id);
                Assert.GreaterOrEqual(plan.Maze.Distances(player)[cell], 2);
            }
        }

        [Test]
        public void Choosing_AvoidsRecentLayouts()
        {
            var recent = new List<int>();
            var rng = new Rng(5);
            for (int i = 0; i < 200; i++)
            {
                LayoutEntry entry = Library.Choose(12, recent, rng);
                int last = recent.IndexOf(entry.Number);
                Assert.IsTrue(last < 0 || last >= 16, "repeated after " + last);
                recent.Insert(0, entry.Number);
            }
        }
    }
}
