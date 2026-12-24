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
    /// <summary>Plays the real maze scene.</summary>
    public class MazeSceneTests
    {
        private MazeGame _game;
        private PlayerController _player;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync("Maze");
            _game = Object.FindAnyObjectByType<MazeGame>();
            _player = Object.FindAnyObjectByType<PlayerController>();
            yield return null;
        }

        private static void Kill(MazeTarget target) => target.GetComponent<Damageable>().ApplyDamage(1000f);

        [UnityTest]
        public IEnumerator BuiltWalls_MatchTheGrid_InManyMazes()
        {
            for (int round = 0; round < 24; round++)
            {
                _game.NextMaze();
                yield return null;
                BuiltMaze built = _game.Maze;
                MazeLayout maze = built.Maze;
                foreach (MazeTarget target in _game.Targets) target.Disappear();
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
        public IEnumerator DefeatedTarget_IsRemoved_ThenReplacedElsewhere()
        {
            MazeTarget target = _game.Targets[0];
            Vector3 fell = target.transform.position;
            Kill(target);
            Assert.AreEqual(1, _game.Eliminated);
            Assert.IsFalse(target.GetComponentsInChildren<Collider>().Any(c => c.enabled), "must not block shots");

            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(target.gameObject.activeSelf, "body must be gone");
            Assert.IsFalse(AimTarget.All.Any(a => a.gameObject == target.gameObject), "aim assist must forget it");

            yield return new WaitForSeconds(2.5f);
            Assert.IsTrue(target.IsAlive);
            Assert.Greater(Vector3.Distance(fell, target.transform.position), 3.9f, "must appear somewhere else");
            Assert.Greater(Vector3.Distance(_player.transform.position, target.transform.position), 3.9f);
            Assert.AreEqual(10, _game.Targets.Count(t => t.IsAlive));
        }

        [UnityTest]
        public IEnumerator Exit_StaysSealedUntilTen_ThenLeadsToANewMaze()
        {
            string id = _game.Plan.Id;
            Vector3 exit = _game.Maze.Center(_game.Plan.Exit) + Vector3.up * 0.05f;
            for (int i = 0; i < 9; i++) Kill(_game.Targets[i]);
            _player.Teleport(exit, 0f);
            yield return null;
            yield return null;
            Assert.IsFalse(_game.Exit.IsOpen);
            Assert.AreEqual(id, _game.Plan.Id, "nine is not enough");

            GameObject old = _game.Maze.gameObject;
            Kill(_game.Targets[9]);
            Assert.IsTrue(_game.Exit.IsOpen);
            yield return null;
            yield return null;
            Assert.AreNotEqual(id, _game.Plan.Id);
            Assert.AreEqual(0, _game.Eliminated);
            Assert.IsFalse(_game.Exit.IsOpen);
            Assert.IsTrue(old == null, "old maze must be destroyed");
            Assert.AreEqual(1, Object.FindObjectsByType<BuiltMaze>(FindObjectsInactive.Include).Length);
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
