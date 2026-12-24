using System;
using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    /// <summary>Turns a layout and a seed into a playable, validated mission.</summary>
    public static class MissionPlanner
    {
        private const int Attempts = 20;

        public static int SizeFor(Difficulty difficulty) => LayoutLibrary.Sizes[(int)difficulty - 1];

        public static MissionPlan Create(LayoutEntry entry, Difficulty difficulty, uint seed, Theme theme = Theme.Fortress)
        {
            MazeLayout maze = entry.Generate();
            for (uint attempt = 0; attempt < Attempts; attempt++)
            {
                uint current = attempt == 0 ? seed : (uint)Rng.Mix(((ulong)attempt << 32) | seed);
                MissionPlan plan = Draft(entry, maze, difficulty, current, theme);
                if (plan != null && MissionValidator.Check(plan) == null) return plan;
            }
            throw new InvalidOperationException($"Layout {entry.Number} gave no valid mission from seed {seed:X8}.");
        }

        private static MissionPlan Draft(LayoutEntry entry, MazeLayout maze, Difficulty difficulty, uint seed, Theme theme)
        {
            var plan = new MissionPlan
            {
                Entry = entry,
                Maze = maze,
                Difficulty = difficulty,
                Seed = seed,
                Theme = theme,
                Id = $"NM{MazeGenerator.Version}-T{(int)theme:00}-L{entry.Number:000}-D{(int)difficulty}-{seed:X8}"
            };
            var reserved = new HashSet<int>();
            if (!PlaceDoors(plan, Rng.Stream(seed, 1))) return null;
            reserved.Add(plan.Entrance);
            reserved.Add(plan.Exit);
            if (!PlaceEnemies(plan, Rng.Stream(seed, 2), reserved)) return null;
            if (!PlacePickups(plan, Rng.Stream(seed, 3), reserved)) return null;
            AssignKinds(plan, Rng.Stream(seed, 5));
            Decorate(plan, Rng.Stream(seed, 4), reserved);
            ChooseWeapons(plan, Rng.Stream(seed, 6));
            return PlaceMedkits(plan, Rng.Stream(seed, 7), reserved) ? plan : null;
        }

        private static bool PlaceDoors(MissionPlan plan, Rng rng)
        {
            MazeLayout maze = plan.Maze;
            List<int> edge = Cells(maze, c => IsEdge(maze, c));
            plan.Entrance = rng.Pick(edge);
            plan.EntranceDir = LongestView(maze, plan.Entrance);

            int[] steps = maze.Distances(plan.Entrance);
            int farthest = 0;
            foreach (int cell in edge) farthest = Math.Max(farthest, steps[cell]);
            List<int> exits = edge.FindAll(c => steps[c] * 100 >= farthest * 65 && !maze.InSight(plan.Entrance, c));
            if (exits.Count == 0) return false;
            plan.Exit = rng.Pick(exits);
            return true;
        }

        private static bool PlaceEnemies(MissionPlan plan, Rng rng, HashSet<int> reserved)
        {
            MazeLayout maze = plan.Maze;
            int[] steps = maze.Distances(plan.Entrance);
            List<int> cells = Cells(maze, c => !reserved.Contains(c) && maze.Degree(c) >= 2
                && steps[c] >= MissionPlan.SafeSteps && !maze.InSight(plan.Entrance, c));
            rng.Shuffle(cells);

            // Spread out first, then relax the spacing only if the maze is short of room.
            for (int spacing = 3; spacing >= 1 && plan.Spawns.Count < MissionPlan.EnemyCount; spacing--)
                foreach (int cell in cells)
                {
                    if (plan.Spawns.Count == MissionPlan.EnemyCount) break;
                    if (plan.Spawns.TrueForAll(other => Apart(maze, cell, other) >= spacing)) plan.Spawns.Add(cell);
                }
            if (plan.Spawns.Count < MissionPlan.EnemyCount) return false;

            foreach (int spawn in plan.Spawns)
            {
                reserved.Add(spawn);
                plan.PatrolEnds.Add(PatrolEnd(maze, spawn, rng));
            }
            return true;
        }

        /// <summary>Elites guard the exit, ambushers wait at bends, and the rest are dealt out at random.</summary>
        private static void AssignKinds(MissionPlan plan, Rng rng)
        {
            MazeLayout maze = plan.Maze;
            int[] roster = DifficultyRules.For(plan.Difficulty).Roster;
            int[] toExit = maze.Distances(plan.Exit);
            var kinds = new NinjaKind?[plan.Spawns.Count];
            var free = new List<int>();
            for (int i = 0; i < kinds.Length; i++) free.Add(i);

            free.Sort((a, b) => toExit[plan.Spawns[a]] != toExit[plan.Spawns[b]]
                ? toExit[plan.Spawns[a]].CompareTo(toExit[plan.Spawns[b]]) : a.CompareTo(b));
            for (int i = 0; i < roster[(int)NinjaKind.Elite]; i++) kinds[free[i]] = NinjaKind.Elite;
            free.RemoveRange(0, roster[(int)NinjaKind.Elite]);

            rng.Shuffle(free);
            var bends = free.FindAll(i => IsHidingPlace(maze, plan.Spawns[i]));
            bends.AddRange(free.FindAll(i => !IsHidingPlace(maze, plan.Spawns[i])));
            for (int i = 0; i < roster[(int)NinjaKind.Ambush]; i++) kinds[bends[i]] = NinjaKind.Ambush;
            bends.RemoveRange(0, roster[(int)NinjaKind.Ambush]);

            rng.Shuffle(bends);
            for (int i = 0; i < bends.Count; i++)
                kinds[bends[i]] = i < roster[(int)NinjaKind.Hunter] ? NinjaKind.Hunter : NinjaKind.Scout;
            foreach (NinjaKind? kind in kinds) plan.Kinds.Add(kind.Value);
        }

        /// <summary>A bend or side wall to stand behind, unlike a straight corridor or the middle of a room.</summary>
        private static bool IsHidingPlace(MazeLayout maze, int cell)
        {
            int mask = maze.LinkMask(cell);
            return mask != 15 && mask != 5 && mask != 10;
        }

        private static bool PlacePickups(MissionPlan plan, Rng rng, HashSet<int> reserved)
        {
            MazeLayout maze = plan.Maze;
            List<int> cells = Cells(maze, c => !reserved.Contains(c));
            rng.Shuffle(cells);
            // Dead ends come first: exploring one should pay off.
            var ordered = cells.FindAll(c => maze.Degree(c) == 1);
            ordered.AddRange(cells.FindAll(c => maze.Degree(c) != 1));
            const int weapons = MissionPlan.WeaponCount, ammo = MissionPlan.AmmoCount;
            if (ordered.Count < weapons + ammo) return false;
            for (int i = 0; i < weapons + ammo; i++)
            {
                // Every second ammo box goes anywhere, so some lie on the main routes.
                int at = i < weapons || i % 2 == 0 ? 0 : rng.Next(ordered.Count);
                int cell = ordered[at];
                ordered.RemoveAt(at);
                reserved.Add(cell);
                (i < weapons ? plan.WeaponPickups : plan.AmmoPickups).Add(cell);
            }
            return true;
        }

        private static void ChooseWeapons(MissionPlan plan, Rng rng)
        {
            var kinds = new List<WeaponKind> { WeaponKind.Uzi, WeaponKind.AssaultRifle, WeaponKind.Shotgun, WeaponKind.Sniper };
            rng.Shuffle(kinds);
            for (int i = 0; i < plan.WeaponPickups.Count; i++) plan.WeaponKinds.Add(kinds[i]);
        }

        /// <summary>The first lies somewhere on the way, and the second as far from it as the maze allows.</summary>
        private static bool PlaceMedkits(MissionPlan plan, Rng rng, HashSet<int> reserved)
        {
            MazeLayout maze = plan.Maze;
            int[] steps = maze.Distances(plan.Entrance);
            List<int> cells = Cells(maze, c => !reserved.Contains(c) && steps[c] >= MissionPlan.SafeSteps
                && !plan.Obstacles.Exists(o => o.Kind == ObstacleKind.AgainstWall && o.Cell == c));
            if (cells.Count < MissionPlan.MedkitCount) return false;
            int first = rng.Pick(cells), second = first;
            int[] away = maze.Distances(first);
            foreach (int cell in cells) if (away[cell] > away[second]) second = cell;
            plan.Medkits.Add(first);
            plan.Medkits.Add(second);
            return true;
        }

        private static void Decorate(MissionPlan plan, Rng rng, HashSet<int> reserved)
        {
            MazeLayout maze = plan.Maze;
            foreach (int cell in Cells(maze, c => true))
            {
                int x = maze.X(cell), y = maze.Y(cell);
                if (maze.IsOpenCorner(x, y) && rng.Chance(30))
                    plan.Obstacles.Add(new Obstacle(ObstacleKind.OpenCorner, cell, 0));
                int wall = RandomWall(maze, cell, rng);
                if (wall < 0 || reserved.Contains(cell)) continue;
                if (rng.Chance(14)) plan.Obstacles.Add(new Obstacle(ObstacleKind.AgainstWall, cell, wall));
            }

            List<int> lit = Cells(maze, c => RandomWall(maze, c, rng) >= 0);
            rng.Shuffle(lit);
            var chosen = new List<int>();
            foreach (int cell in lit)
            {
                if (!chosen.TrueForAll(other => Apart(maze, cell, other) >= 4)) continue;
                int wall = RandomWall(maze, cell, rng);
                if (plan.Obstacles.Exists(o => o.Kind == ObstacleKind.AgainstWall && o.Cell == cell && o.Dir == wall)) continue;
                chosen.Add(cell);
                plan.Lanterns.Add(new WallSpot(cell, wall));
            }
        }

        /// <summary>A walk of one to three cells in a straight line.</summary>
        private static int PatrolEnd(MazeLayout maze, int from, Rng rng)
        {
            var dirs = new List<int>(4);
            for (int dir = 0; dir < 4; dir++) if (maze.Linked(from, dir)) dirs.Add(dir);
            if (dirs.Count == 0) return from;
            int chosen = rng.Pick(dirs), length = rng.Range(1, 3), cell = from;
            for (int i = 0; i < length && maze.Linked(cell, chosen); i++) cell = maze.Neighbor(cell, chosen);
            return cell;
        }

        private static int Apart(MazeLayout maze, int a, int b) =>
            Math.Max(Math.Abs(maze.X(a) - maze.X(b)), Math.Abs(maze.Y(a) - maze.Y(b)));

        private static bool IsEdge(MazeLayout maze, int cell)
        {
            for (int dir = 0; dir < 4; dir++) if (maze.Neighbor(cell, dir) < 0) return true;
            return false;
        }

        private static List<int> Cells(MazeLayout maze, Predicate<int> wanted)
        {
            var result = new List<int>();
            for (int i = 0; i < maze.Count; i++) if (!maze.IsSolid(i) && wanted(i)) result.Add(i);
            return result;
        }

        private static int RandomWall(MazeLayout maze, int cell, Rng rng)
        {
            int start = rng.Next(4);
            for (int i = 0; i < 4; i++) if (!maze.Linked(cell, (start + i) & 3)) return (start + i) & 3;
            return -1;
        }

        private static int LongestView(MazeLayout maze, int cell)
        {
            int best = 0, bestLength = -1;
            for (int dir = 0; dir < 4; dir++)
            {
                int length = 0;
                for (int at = cell; maze.Linked(at, dir); at = maze.Neighbor(at, dir)) length++;
                if (length > bestLength) { bestLength = length; best = dir; }
            }
            return best;
        }
    }
}
