using System.Collections;
using System.Linq;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.UI;
using NightHawkKiller.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NightHawkKiller.Tests
{
    /// <summary>Plays the real mission scene.</summary>
    public class MazeSceneTests
    {
        private MazeGame _game;
        private PlayerController _player;
        private PlayerHealth _health;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("Maze");
            _game = Object.FindAnyObjectByType<MazeGame>();
            _player = Object.FindAnyObjectByType<PlayerController>();
            _health = _player.GetComponent<PlayerHealth>();
            yield return null;
        }

        [TearDown]
        public void TearDown() => Time.timeScale = 1f;

        private static void Kill(Ninja ninja) => ninja.GetComponent<Damageable>().ApplyDamage(1000f);

        /// <summary>Stands the player in the open, a few metres along a ninja's line of sight.</summary>
        private void Confront(Ninja ninja)
        {
            foreach (Ninja other in _game.Squad.Ninjas) if (other != ninja) other.Disappear();
            MazeLayout maze = _game.Plan.Maze;
            int cell = _game.Maze.CellAt(ninja.transform.position), dir = 0;
            while (!maze.Linked(cell, dir)) dir++;
            Vector3 at = _game.Maze.Center(maze.Neighbor(cell, dir));
            _player.Teleport(at + Vector3.up * 0.05f, MazeLayout.Opposite(dir) * 90f);
            ninja.transform.rotation = Quaternion.LookRotation(BuiltMaze.Direction(dir));
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator BuiltWalls_MatchTheGrid_InManyMazes()
        {
            for (int round = 0; round < 24; round++)
            {
                _game.NextMaze();
                yield return null;
                BuiltMaze built = _game.Maze;
                MazeLayout maze = built.Maze;
                foreach (Ninja ninja in _game.Squad.Ninjas) ninja.Disappear();
                Physics.SyncTransforms();
                for (int cell = 0; cell < maze.Count; cell++)
                {
                    if (maze.IsSolid(cell)) continue;
                    Vector3 low = built.Center(cell) + Vector3.up * 0.45f, high = low + Vector3.up;
                    Assert.IsFalse(Physics.CheckCapsule(low, high, 0.35f), _game.Plan.Id + " centre " + cell);
                    for (int dir = 0; dir < 4; dir++)
                    {
                        // The player's own width must fit through every opening, and not even a bullet through a wall.
                        Vector3 way = BuiltMaze.Direction(dir);
                        if (maze.Linked(cell, dir))
                            Assert.IsFalse(Physics.CapsuleCast(low, high, 0.35f, way, BuiltMaze.CellSize), _game.Plan.Id + " blocked " + cell);
                        else
                            Assert.IsTrue(Physics.Raycast(high, way, BuiltMaze.CellSize), _game.Plan.Id + " gap " + cell);
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator DefeatedNinja_IsRemovedForGood_AndCountedOnce()
        {
            Ninja ninja = _game.Squad.Ninjas[0];
            Kill(ninja);
            Kill(ninja);
            Assert.AreEqual(1, _game.Flow.Defeated);
            Assert.IsFalse(ninja.GetComponentsInChildren<Collider>().Any(c => c.enabled), "must not block shots");
            yield return new WaitForSeconds(1.4f);
            Assert.IsFalse(ninja.gameObject.activeSelf, "body must be gone");
            Assert.IsFalse(AimTarget.All.Any(a => a.gameObject == ninja.gameObject), "aim assist must forget it");
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(9, _game.Squad.Ninjas.Count(n => n.IsAlive));
        }

        [UnityTest]
        public IEnumerator Exit_StaysSealedUntilTen_ThenWins_AndNextMazeStartsFresh()
        {
            Vector3 exit = _game.Maze.Center(_game.Plan.Exit) + Vector3.up * 0.05f;
            for (int i = 0; i < 9; i++) Kill(_game.Squad.Ninjas[i]);
            _player.Teleport(exit, 0f);
            yield return null;
            yield return null;
            Assert.IsFalse(_game.Exit.IsOpen);
            Assert.AreEqual(MissionState.Hunting, _game.Flow.State, "nine is not enough");

            Kill(_game.Squad.Ninjas[9]);
            Assert.IsTrue(_game.Exit.IsOpen);
            yield return null;
            yield return null;
            Assert.AreEqual(MissionState.Victory, _game.Flow.State);

            string id = _game.Plan.Id;
            GameObject old = _game.Maze.gameObject;
            _game.NextMaze();
            yield return null;
            Assert.AreNotEqual(id, _game.Plan.Id);
            Assert.AreEqual(0, _game.Flow.Defeated);
            Assert.IsFalse(_game.Exit.IsOpen);
            Assert.IsFalse(_player.Frozen);
            Assert.AreEqual(10, _game.Squad.Ninjas.Count(n => n.IsAlive));
            Assert.IsTrue(old == null, "old maze must be destroyed");
        }

        [UnityTest]
        public IEnumerator EveryArchetype_NoticesAndHurtsAPlayerInPlainView()
        {
            Time.timeScale = 3f;
            foreach (NinjaKind kind in new[] { NinjaKind.Scout, NinjaKind.Ambush, NinjaKind.Hunter, NinjaKind.Elite })
            {
                while (!_game.Plan.Kinds.Contains(kind)) { _game.NextMaze(); yield return null; }
                _game.Load(_game.Plan);
                yield return null;
                Ninja ninja = _game.Squad.Ninjas[_game.Plan.Kinds.IndexOf(kind)];
                Confront(ninja);
                float until = Time.time + 15f;
                while (_health.DamageTaken <= 0f && Time.time < until) yield return null;
                Assert.Greater(_health.DamageTaken, 0f, kind + " never landed an attack, state " + ninja.Brain.State);
            }
        }

        [UnityTest]
        public IEnumerator PlayerBehindAWall_IsNeverSeen()
        {
            for (int round = 0; round < 12; round++)
            {
                _game.NextMaze();
                yield return null;
                MazeLayout maze = _game.Plan.Maze;
                Ninja ninja = _game.Squad.Ninjas[0];
                foreach (Ninja other in _game.Squad.Ninjas) if (other != ninja) other.Disappear();
                int cell = _game.Maze.CellAt(ninja.transform.position), hidden = -1;
                for (int dir = 0; dir < 4; dir++)
                    if (!maze.Linked(cell, dir) && maze.Neighbor(cell, dir) >= 0 && !maze.IsSolid(maze.Neighbor(cell, dir))) hidden = dir;
                if (hidden < 0) continue;
                Vector3 way = BuiltMaze.Direction(hidden);
                _player.Teleport(_game.Maze.Center(maze.Neighbor(cell, hidden)) + Vector3.up * 0.05f, 0f);
                ninja.transform.rotation = Quaternion.LookRotation(way);
                Physics.SyncTransforms();
                yield return new WaitForSeconds(0.25f);
                Assert.IsFalse(ninja.SeesPlayer, _game.Plan.Id);
            }
        }

        [UnityTest]
        public IEnumerator Ninjas_NeverWalkThroughWalls_WhileHunting()
        {
            Time.timeScale = 4f;
            for (int round = 0; round < 3; round++)
            {
                _game.NextMaze();
                yield return null;
                foreach (Ninja ninja in _game.Squad.Ninjas) ninja.Brain.Hunt(_game.Plan.Entrance);
                float until = Time.time + 24f;
                while (Time.time < until)
                {
                    _health.Revive(0f);
                    foreach (Ninja ninja in _game.Squad.Ninjas)
                        Assert.IsFalse(Physics.CheckSphere(ninja.transform.position + Vector3.up * 0.8f, 0.12f, Ninja.SolidMask),
                            _game.Plan.Id + " ninja " + ninja.Id + " " + ninja.Brain.State + " at " + ninja.transform.position);
                    yield return null;
                }
                int arrived = _game.Squad.Ninjas.Count(n => _game.Squad.StepsFromPlayer(_game.Maze.CellAt(n.transform.position)) <= 6);
                Assert.GreaterOrEqual(arrived, 5, "most should have reached the player");
            }
        }

        [UnityTest]
        public IEnumerator Death_CostsALife_RespawnsProtected_KeepsKills_AndTheThirdEndsIt()
        {
            Kill(_game.Squad.Ninjas[0]);
            for (int life = 2; life >= 1; life--)
            {
                _health.Damage(500f, Vector3.zero);
                Assert.AreEqual(life, _game.Flow.Lives);
                Assert.IsTrue(_player.Frozen);
                yield return new WaitForSeconds(2.1f);
                Assert.AreEqual(MissionState.Hunting, _game.Flow.State);
                Assert.AreEqual(PlayerHealth.Max, _health.Health);
                Assert.IsTrue(_health.IsProtected);
                Assert.IsFalse(_health.Damage(50f, Vector3.zero), "protected after respawning");
                Assert.AreEqual(1, _game.Flow.Defeated, "kills are kept");
                _health.Revive(0f);
            }
            _health.Damage(500f, Vector3.zero);
            Assert.AreEqual(MissionState.GameOver, _game.Flow.State);
            yield return new WaitForSeconds(2.1f);
            Assert.AreEqual(MissionState.GameOver, _game.Flow.State);

            string id = _game.Plan.Id;
            var touch = Object.FindAnyObjectByType<TouchControls>();
            TouchButton restart = touch.GetComponentsInChildren<TouchButton>().Single(b => b.Control == TouchControl.Restart);
            touch.BeginTouch(1, restart.ScreenCenter);
            yield return null;
            touch.EndTouch(1);
            yield return null;
            Assert.AreEqual(id, _game.Plan.Id, "restart replays the same mission");
            Assert.AreEqual(3, _game.Flow.Lives);
            Assert.AreEqual(0, _game.Flow.Defeated);
        }

        [UnityTest]
        public IEnumerator NewMazeButton_Works_AndFitsBesideTheOthers()
        {
            string id = _game.Plan.Id;
            var touch = Object.FindAnyObjectByType<TouchControls>();
            TouchButton[] all = touch.GetComponentsInChildren<TouchButton>();
            TouchButton next = all.Single(b => b.Control == TouchControl.NextMaze);
            foreach (TouchButton other in all) if (other != next) Assert.IsFalse(other.Contains(next.ScreenCenter));
            touch.BeginTouch(1, next.ScreenCenter);
            yield return null;
            touch.EndTouch(1);
            yield return null;
            Assert.AreNotEqual(id, _game.Plan.Id);
        }
    }
}
