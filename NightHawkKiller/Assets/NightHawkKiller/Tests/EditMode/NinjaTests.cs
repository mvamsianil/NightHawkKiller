using System;
using System.Collections.Generic;
using NightHawkKiller.Core;
using NUnit.Framework;

namespace NightHawkKiller.Tests
{
    /// <summary>Plays whole hunts on the grid: thinking ninjas against a wandering player.</summary>
    public class NinjaTests
    {
        private const float Step = 0.05f;

        private sealed class Hunt
        {
            public readonly MissionPlan Plan;
            public readonly SquadBoard Board;
            public readonly List<NinjaBrain> Ninjas = new List<NinjaBrain>();
            public readonly HashSet<NinjaState> Seen = new HashSet<NinjaState>();
            public int Player;
            public int Strikes;
            private readonly float[] _travel;

            public Hunt(Difficulty difficulty, uint seed)
            {
                LevelRules rules = LevelRules.For(LevelRules.FirstOf(difficulty));
                int size = rules.Size;
                var entry = new LayoutEntry(1, (MazeFamily)(seed % 8), size, seed, 0, 0);
                // Not every seed makes an acceptable layout. The library only holds ones that do, and so must this.
                for (uint next = seed; MissionValidator.CheckLayout(entry.Generate()) != null;)
                    entry = new LayoutEntry(1, entry.Family, size, next += 100, 0, 0);
                Plan = MissionPlanner.Create(entry, rules, seed);
                Board = new SquadBoard(Plan.Maze, rules);
                for (int i = 0; i < Plan.Spawns.Count; i++)
                    Ninjas.Add(new NinjaBrain(NinjaStats.For(Plan.Kinds[i]), Board, Plan.Spawns[i], Plan.PatrolEnds[i], new Rng(seed + (uint)i)));
                Player = Plan.Entrance;
                _travel = new float[Ninjas.Count];
            }

            public bool Sees(NinjaBrain ninja) => Plan.Maze.InSight(ninja.Cell, Player) && Distance(ninja) <= ninja.Stats.VisionRange;

            public float Distance(NinjaBrain ninja)
            {
                int dx = Plan.Maze.X(ninja.Cell) - Plan.Maze.X(Player), dy = Plan.Maze.Y(ninja.Cell) - Plan.Maze.Y(Player);
                return Math.Max(1f, 4f * (float)Math.Sqrt(dx * dx + dy * dy));
            }

            public void Tick()
            {
                for (int i = 0; i < Ninjas.Count; i++)
                {
                    NinjaBrain ninja = Ninjas[i];
                    int cell = ninja.Cell;
                    if (ninja.Goal >= 0 && ninja.Goal != cell)
                    {
                        _travel[i] += Step * (ninja.Running ? ninja.Stats.ChaseSpeed : ninja.Stats.PatrolSpeed) / 4f;
                        if (_travel[i] >= 1f)
                        {
                            _travel[i] = 0f;
                            int[] steps = Plan.Maze.Distances(ninja.Goal);
                            for (int dir = 0; dir < 4; dir++)
                                if (Plan.Maze.Linked(cell, dir) && steps[Plan.Maze.Neighbor(cell, dir)] < steps[cell])
                                {
                                    cell = Plan.Maze.Neighbor(cell, dir);
                                    break;
                                }
                        }
                    }
                    bool sees = Sees(ninja);
                    ninja.Tick(Step, new NinjaSenses
                    {
                        Cell = cell, PlayerCell = sees ? Player : -99, SeesPlayer = sees,
                        Distance = Distance(ninja), Visibility = 1f, HealthFraction = 1f
                    });
                    Seen.Add(ninja.State);
                    Assert.AreNotEqual(-99, ninja.LastKnown, "used the player's position without seeing them");
                    if (!ninja.TakeStrike()) continue;
                    Strikes++;
                    Assert.IsTrue(sees, "attacked without line of sight");
                }
                Assert.LessOrEqual(Board.Attackers, Board.Rules.MaxAttackers);
            }
        }

        [Test]
        public void Hunts_ReachEveryState_AndObeyTheFairnessRules([Values] Difficulty difficulty)
        {
            var seen = new HashSet<NinjaState>();
            int strikes = 0;
            for (uint seed = 1; seed <= 16; seed++)
            {
                var hunt = new Hunt(difficulty, seed);
                var rng = new Rng(seed);
                for (int tick = 0; tick < 2400; tick++)
                {
                    if (tick % 20 == 19)
                    {
                        int dir = rng.Next(4);
                        if (hunt.Plan.Maze.Linked(hunt.Player, dir)) hunt.Player = hunt.Plan.Maze.Neighbor(hunt.Player, dir);
                        int[] steps = hunt.Plan.Maze.Distances(hunt.Player);
                        foreach (NinjaBrain ninja in hunt.Ninjas) if (steps[ninja.Cell] <= 3) ninja.Hear(hunt.Player);
                    }
                    hunt.Tick();
                }
                hunt.Ninjas[0].Defeat();
                seen.Add(hunt.Ninjas[0].State);
                seen.UnionWith(hunt.Seen);
                strikes += hunt.Strikes;
            }
            foreach (NinjaState state in Enum.GetValues(typeof(NinjaState))) Assert.IsTrue(seen.Contains(state), state + " never reached");
            Assert.Greater(strikes, 20);
        }

        [Test]
        public void HiddenPlayer_IsForgotten_AndEveryoneGoesHome()
        {
            var hunt = new Hunt(Difficulty.Hard, 3);
            foreach (NinjaBrain ninja in hunt.Ninjas) ninja.Hurt(ninja.Cell);
            for (int tick = 0; tick < 4000; tick++)
                for (int i = 0; i < hunt.Ninjas.Count; i++)
                {
                    NinjaBrain ninja = hunt.Ninjas[i];
                    ninja.Tick(Step, new NinjaSenses { Cell = ninja.Goal >= 0 ? ninja.Goal : ninja.Cell, SeesPlayer = false, HealthFraction = 1f });
                }
            foreach (NinjaBrain ninja in hunt.Ninjas)
                Assert.That(ninja.State, Is.EqualTo(NinjaState.Idle).Or.EqualTo(NinjaState.Patrol), ninja.Stats.Kind.ToString());
            Assert.AreEqual(0, hunt.Board.Attackers);
        }

        [Test]
        public void EveryAttack_GivesFairWarning()
        {
            foreach (NinjaKind kind in Enum.GetValues(typeof(NinjaKind)))
            foreach (AttackSpec attack in NinjaStats.For(kind).Attacks)
                Assert.GreaterOrEqual(attack.Windup, 0.6f, kind.ToString());
        }

        [Test]
        public void DefeatedNinja_GivesUpItsTurnToAttack()
        {
            var hunt = new Hunt(Difficulty.Easy, 5);
            NinjaBrain ninja = hunt.Ninjas[0];
            var close = new NinjaSenses { Cell = ninja.Cell, PlayerCell = ninja.Cell, SeesPlayer = true, Distance = 2f, Visibility = 1f, HealthFraction = 1f };
            for (int i = 0; i < 200 && ninja.State != NinjaState.Attack; i++) ninja.Tick(Step, close);
            Assert.AreEqual(1, hunt.Board.Attackers);
            ninja.Defeat();
            Assert.AreEqual(0, hunt.Board.Attackers);
            ninja.Hurt(0);
            Assert.AreEqual(NinjaState.Defeated, ninja.State);
        }

        [Test]
        public void Mission_CannotBeWonEarly_OrCountANinjaTwice()
        {
            var flow = new MissionFlow(10);
            for (int i = 0; i < 9; i++) Assert.IsTrue(flow.Defeat(i));
            Assert.IsFalse(flow.Defeat(3));
            Assert.AreEqual(9, flow.Defeated);
            Assert.IsFalse(flow.ReachExit());
            Assert.IsTrue(flow.Defeat(9));
            Assert.IsTrue(flow.ReachExit());
            Assert.IsFalse(flow.Cover(), "cannot be covered after winning");
        }

        [Test]
        public void TaggingTheLastNinja_WhileCovered_DoesNotSaveTheMission()
        {
            var flow = new MissionFlow(1);
            Assert.IsTrue(flow.Cover());
            Assert.IsTrue(flow.Defeat(0));
            Assert.AreEqual(MissionState.Covered, flow.State);
            Assert.IsFalse(flow.ReachExit(), "a covered player cannot leave");
            Assert.IsTrue(flow.Lose());
            Assert.IsFalse(flow.ReachExit());
        }

        [Test]
        public void ThereIsOneLife()
        {
            var flow = new MissionFlow(10);
            flow.Defeat(0);
            Assert.IsFalse(flow.Lose(), "only a covered player can lose");
            Assert.IsTrue(flow.Cover());
            Assert.IsFalse(flow.Cover(), "once is enough");
            Assert.IsFalse(flow.IsPlaying);
            Assert.IsTrue(flow.Lose());
            Assert.AreEqual(MissionState.Lost, flow.State);
            Assert.IsTrue(flow.IsOver);
            Assert.IsFalse(flow.Defeat(1), "nothing counts after the end");
        }
    }
}
