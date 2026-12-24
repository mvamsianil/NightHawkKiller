using System.Collections.Generic;

namespace NightHawkKiller.Core
{
    /// <summary>Checks missions independently of the code that creates them. Returns null when valid, or the first problem.</summary>
    public static class MissionValidator
    {
        public static string CheckLayout(MazeLayout maze)
        {
            int start = -1, open = 0;
            for (int i = 0; i < maze.Count; i++)
            {
                if (maze.IsSolid(i))
                {
                    if (maze.LinkMask(i) != 0) return "solid cell has an opening";
                    continue;
                }
                open++;
                if (start < 0) start = i;
                for (int dir = 0; dir < 4; dir++)
                {
                    if (!maze.Linked(i, dir)) continue;
                    int next = maze.Neighbor(i, dir);
                    if (next < 0) return "opening leads outside";
                    if (!maze.Linked(next, MazeLayout.Opposite(dir))) return "one-way opening";
                }
            }
            if (start < 0) return "no open cells";
            int reached = 0;
            foreach (int steps in maze.Distances(start)) if (steps >= 0) reached++;
            if (reached != open) return "unreachable cells";
            if (maze.LinkCount() * 10 < (open - 1) * 11) return "too few connections";
            if (MazeAnalysis.WallLoops(maze) < MazeGenerator.MinWallLoops) return "too few loops";
            if (MazeAnalysis.CombatSpaces(maze) < MazeGenerator.MinCombatSpaces) return "too little combat space";
            return null;
        }

        public static string Check(MissionPlan plan)
        {
            MazeLayout maze = plan.Maze;
            string layout = CheckLayout(maze);
            if (layout != null) return layout;

            int[] steps = maze.Distances(plan.Entrance);
            bool Reachable(int cell) => cell >= 0 && cell < maze.Count && steps[cell] >= 0;

            if (!Reachable(plan.Entrance)) return "entrance is blocked";
            if (!maze.Linked(plan.Entrance, plan.EntranceDir)) return "player starts facing a wall";
            if (!Reachable(plan.Exit) || plan.Exit == plan.Entrance) return "exit is blocked";

            var used = new HashSet<int> { plan.Entrance, plan.Exit };
            if (plan.Spawns.Count != MissionPlan.EnemyCount) return "wrong number of enemies";
            if (plan.PatrolEnds.Count != plan.Spawns.Count) return "missing patrol";
            int[] roster = DifficultyRules.For(plan.Difficulty).Roster;
            if (plan.Kinds.Count != plan.Spawns.Count) return "missing archetype";
            for (int kind = 0; kind < roster.Length; kind++)
                if (plan.Kinds.FindAll(k => (int)k == kind).Count != roster[kind]) return "wrong mix of enemies";
            for (int i = 0; i < plan.Spawns.Count; i++)
            {
                int spawn = plan.Spawns[i], end = plan.PatrolEnds[i];
                if (!Reachable(spawn) || !used.Add(spawn)) return "bad enemy position";
                if (steps[spawn] < MissionPlan.SafeSteps) return "enemy too close to the entrance";
                if (maze.InSight(plan.Entrance, spawn)) return "enemy sees the entrance";
                if (maze.Degree(spawn) < 2) return "enemy has no retreat";
                if (!Reachable(end)) return "patrol is blocked";
                if (maze.X(end) != maze.X(spawn) && maze.Y(end) != maze.Y(spawn)) return "patrol is not straight";
                if (!maze.InSight(spawn, end)) return "patrol crosses a wall";
            }

            if (plan.WeaponPickups.Count == 0 || plan.AmmoPickups.Count == 0) return "no pickups";
            foreach (int cell in plan.WeaponPickups) if (!Reachable(cell) || !used.Add(cell)) return "bad weapon position";
            foreach (int cell in plan.AmmoPickups) if (!Reachable(cell) || !used.Add(cell)) return "bad ammo position";

            if (plan.WeaponKinds.Count != plan.WeaponPickups.Count) return "unknown weapon";
            if (new HashSet<WeaponKind>(plan.WeaponKinds).Count != plan.WeaponKinds.Count) return "same weapon twice";
            if (plan.Medkits.Count != MissionPlan.MedkitCount) return "wrong number of medkits";
            foreach (int cell in plan.Medkits) if (!Reachable(cell) || !used.Add(cell)) return "bad medkit position";

            // Obstacle sizes leave at least 2.4 m clear, provided these placement rules hold.
            var crates = new HashSet<int>();
            foreach (Obstacle obstacle in plan.Obstacles)
            {
                if (obstacle.Kind == ObstacleKind.OpenCorner)
                {
                    if (!maze.IsOpenCorner(maze.X(obstacle.Cell), maze.Y(obstacle.Cell))) return "block in a corridor";
                    continue;
                }
                if (!Reachable(obstacle.Cell) || maze.Linked(obstacle.Cell, obstacle.Dir)) return "crate blocks an opening";
                if (used.Contains(obstacle.Cell)) return "crate on a pickup or spawn";
                if (!crates.Add(obstacle.Cell)) return "two crates in one cell";
            }
            return null;
        }
    }
}
