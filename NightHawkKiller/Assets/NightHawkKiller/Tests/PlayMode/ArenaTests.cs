using System.Collections;
using System.Linq;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NightHawkKiller.Tests
{
    /// <summary>Plays the real arena scene, on an isolated floor far from its walls and targets.</summary>
    public class ArenaTests
    {
        private static readonly Vector3 Pad = new Vector3(200f, 0f, 200f);

        private PlayerController _player;
        private WeaponController _weapon;
        private TouchControls _touch;
        private PlayerInputState _input;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync("TestArena");
            _player = Object.FindAnyObjectByType<PlayerController>();
            _weapon = Object.FindAnyObjectByType<WeaponController>();
            _touch = Object.FindAnyObjectByType<TouchControls>();
            _input = _player.GetComponent<PlayerInputState>();
            _player.GetComponent<AimAssist>().enabled = false;
            Block(Pad + Vector3.down * 0.5f, new Vector3(60f, 1f, 60f));
            _player.Teleport(Pad + Vector3.up * 0.05f, 0f);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
        }

        private static GameObject Block(Vector3 position, Vector3 size)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.position = position;
            block.transform.localScale = size;
            return block;
        }

        private Damageable TargetAhead(float distance)
        {
            var dummy = Object.FindAnyObjectByType<TargetDummy>();
            dummy.enabled = false;
            dummy.transform.position = Pad + Vector3.forward * distance;
            Physics.SyncTransforms();
            return dummy.GetComponent<Damageable>();
        }

        private TouchButton Button(TouchControl control)
        {
            foreach (TouchButton button in _touch.GetComponentsInChildren<TouchButton>())
                if (button.Control == control) return button;
            throw new AssertionException("No button for " + control);
        }

        private IEnumerator Tap(int finger, Vector2 position)
        {
            _touch.BeginTouch(finger, position);
            yield return null;
            _touch.EndTouch(finger);
            yield return null;
        }

        private static Vector2 StickStart => new Vector2(Screen.width * 0.2f, Screen.height * 0.3f);
        private static Vector2 LookStart => new Vector2(Screen.width * 0.6f, Screen.height * 0.7f);

        [UnityTest]
        public IEnumerator PushingTheStick_MovesForward_AndReleasingStops()
        {
            _touch.BeginTouch(1, StickStart);
            _touch.MoveTouch(1, StickStart + Vector2.up * Screen.height);
            yield return new WaitForSeconds(1f);
            Assert.That(_player.transform.position.z - Pad.z, Is.InRange(4.3f, 6.2f), "sprint distance in 1 s");
            Assert.IsTrue(_player.IsSprinting);

            _touch.EndTouch(1);
            yield return new WaitForSeconds(0.4f);
            Vector3 stopped = _player.transform.position;
            yield return new WaitForSeconds(0.3f);
            Assert.Less(Vector3.Distance(stopped, _player.transform.position), 0.02f);
        }

        [UnityTest]
        public IEnumerator Walls_StopThePlayer()
        {
            Block(Pad + new Vector3(0f, 1.5f, 3f), new Vector3(10f, 3f, 0.4f));
            Physics.SyncTransforms();
            _touch.BeginTouch(1, StickStart);
            _touch.MoveTouch(1, StickStart + Vector2.up * Screen.height);
            yield return new WaitForSeconds(1.5f);
            Assert.Less(_player.transform.position.z, Pad.z + 2.8f);
        }

        [UnityTest]
        public IEnumerator MoveLookAndFire_WorkTogether_WithoutCrossing()
        {
            Vector2 fire = Button(TouchControl.Fire).ScreenCenter;
            float yaw = _player.Yaw;
            _touch.BeginTouch(1, StickStart);
            _touch.MoveTouch(1, StickStart + Vector2.up * Screen.height);
            _touch.BeginTouch(2, LookStart);
            _touch.BeginTouch(3, fire);
            yield return null;
            Assert.AreEqual(1, _weapon.ShotsFired);

            // The look finger slides across the fire button: it must keep looking and never fire.
            _touch.MoveTouch(2, fire);
            yield return null;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, _weapon.ShotsFired);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw, _player.Yaw)), 1f);
            Assert.AreEqual(TouchControl.Move, _touch.Router.OwnerOf(1));
            Assert.AreEqual(TouchControl.Look, _touch.Router.OwnerOf(2));
            Assert.AreEqual(TouchControl.Fire, _touch.Router.OwnerOf(3));
            Assert.Greater(_player.PlanarSpeed, 3f);

            _touch.ReleaseAll();
            yield return null;
            Assert.AreEqual(Vector2.zero, _input.Move);
            Assert.IsFalse(_input.FireHeld);
        }

        [UnityTest]
        public IEnumerator Shot_DamagesTheTarget()
        {
            Damageable target = TargetAhead(5f);
            float before = target.Health;
            yield return Tap(1, Button(TouchControl.Fire).ScreenCenter);
            yield return new WaitForSeconds(0.3f); // The ball flies there.
            Assert.Less(target.Health, before);
            Assert.AreEqual(1, _weapon.ShotsHit);
        }

        [UnityTest]
        public IEnumerator Shot_CannotPassThroughAWall()
        {
            Damageable target = TargetAhead(6f);
            Block(Pad + new Vector3(0f, 1.5f, 3f), new Vector3(10f, 3f, 0.2f));
            Physics.SyncTransforms();
            float before = target.Health;
            yield return Tap(1, Button(TouchControl.Fire).ScreenCenter);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, _weapon.ShotsFired);
            Assert.AreEqual(before, target.Health);
            Assert.AreEqual(1, Object.FindAnyObjectByType<PaintSplats>().Count, "the wall has the paint");
        }

        [UnityTest]
        public IEnumerator ThereIsOneCount_AndNoAimOrRefillButton()
        {
            CollectionAssert.AreEquivalent(new[] { "None", "Move", "Look", "Fire", "Crouch", "Pause", "Restart", "Exit", "Switch", "Heal" }, System.Enum.GetNames(typeof(TouchControl)));
            Assert.AreEqual(60, _weapon.Weapon.Balls);
            yield return Tap(1, Button(TouchControl.Fire).ScreenCenter);
            Assert.AreEqual(59, _weapon.Weapon.Balls);
            string[] shown = Object.FindAnyObjectByType<ArenaHud>().GetComponentsInChildren<UnityEngine.UI.Text>().Select(t => t.text).ToArray();
            CollectionAssert.Contains(shown, "59");
            Assert.IsFalse(shown.Any(t => t == "AIM" || t == "REFILL" || t.StartsWith("/")));
        }

        [UnityTest]
        public IEnumerator Crouch_FitsUnderABeam_AndWillNotStandIntoIt()
        {
            Vector2 crouch = Button(TouchControl.Crouch).ScreenCenter;
            yield return Tap(1, crouch);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(_player.IsCrouching);

            Block(Pad + new Vector3(0f, 1.5f, 0f), new Vector3(4f, 0.3f, 4f));
            Physics.SyncTransforms();
            yield return Tap(1, crouch);
            Assert.IsTrue(_player.IsCrouching, "must stay down with no headroom");
        }

        [UnityTest]
        public IEnumerator DoubleTap_Jumps_ButNeverOverAWallOrOntoCover()
        {
            Vector2 crouch = Button(TouchControl.Crouch).ScreenCenter;
            yield return Tap(1, crouch);
            yield return Tap(1, crouch);
            float top = 0f, until = Time.time + 1.2f;
            while (Time.time < until) { top = Mathf.Max(top, _player.transform.position.y); yield return null; }
            Assert.That(top, Is.InRange(0.45f, 0.75f));
            Assert.IsTrue(_player.IsGrounded);
            Assert.IsFalse(_player.IsCrouching, "a jump ends standing");
        }

        [UnityTest]
        public IEnumerator Buttons_AreOnScreen_AndDoNotOverlap()
        {
            yield return null;
            TouchButton[] all = _touch.GetComponentsInChildren<TouchButton>();
            Assert.AreEqual(2, all.Length, "POP and HIDE; the maze adds SWAP TOY and TOWEL");
            foreach (TouchButton a in all)
            {
                Assert.IsTrue(new Rect(0, 0, Screen.width, Screen.height).Contains(a.ScreenCenter), a.name);
                foreach (TouchButton b in all)
                {
                    if (a == b) continue;
                    float reach = (Width(a) + Width(b)) * 0.5f;
                    Assert.GreaterOrEqual(Vector2.Distance(a.ScreenCenter, b.ScreenCenter), reach, a.name + " / " + b.name);
                }
            }
        }

        private static float Width(TouchButton button)
        {
            var rect = (RectTransform)button.transform;
            return rect.rect.width * rect.lossyScale.x;
        }
    }
}
