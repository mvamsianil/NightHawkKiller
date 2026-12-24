using NightHawkKiller.Core;
using NUnit.Framework;

namespace NightHawkKiller.Tests
{
    public class TouchTests
    {
        [Test]
        public void Finger_KeepsItsControl_UntilReleased()
        {
            var router = new TouchRouter();
            Assert.IsTrue(router.TryClaim(1, TouchControl.Move));
            Assert.IsFalse(router.TryClaim(1, TouchControl.Fire));
            Assert.AreEqual(TouchControl.Move, router.OwnerOf(1));
            Assert.AreEqual(TouchControl.Move, router.Release(1));
            Assert.IsFalse(router.IsHeld(TouchControl.Move));
        }

        [Test]
        public void SecondFinger_CannotStealAControl()
        {
            var router = new TouchRouter();
            router.TryClaim(1, TouchControl.Look);
            Assert.IsFalse(router.TryClaim(2, TouchControl.Look));
            router.Release(2);
            Assert.AreEqual(1, router.FingerOn(TouchControl.Look));
        }

        [Test]
        public void ReleaseAll_LeavesNothingStuck()
        {
            var router = new TouchRouter();
            router.TryClaim(0, TouchControl.Move);
            router.TryClaim(7, TouchControl.Fire);
            router.ReleaseAll();
            Assert.IsFalse(router.IsHeld(TouchControl.Move));
            Assert.IsFalse(router.IsHeld(TouchControl.Fire));
        }

        [Test]
        public void Stick_IgnoresTinyMovement()
        {
            StickMath.Evaluate(5f, 5f, 100f, out float x, out float y, out bool sprint);
            Assert.AreEqual(0f, x);
            Assert.AreEqual(0f, y);
            Assert.IsFalse(sprint);
        }

        [Test]
        public void Stick_NeverExceedsFullSpeed_AndSprintsOnlyForward()
        {
            StickMath.Evaluate(0f, 400f, 100f, out _, out float y, out bool sprint);
            Assert.AreEqual(1f, y, 0.001f);
            Assert.IsTrue(sprint);

            StickMath.Evaluate(0f, -400f, 100f, out _, out y, out sprint);
            Assert.AreEqual(-1f, y, 0.001f);
            Assert.IsFalse(sprint);
        }
    }
}
