using NightHawkKiller.Core;
using NUnit.Framework;

namespace NightHawkKiller.Tests
{
    public class WeaponTests
    {
        private static WeaponStats Pistol(bool automatic = false) =>
            new WeaponStats(25f, 300f, 25f, 2f, automatic);

        [Test]
        public void Firing_UsesOneBall_AndRespectsFireRate()
        {
            var weapon = new Weapon(Pistol(), 24);
            Assert.AreEqual(FireResult.Fired, weapon.TryFire());
            Assert.AreEqual(23, weapon.Balls);
            Assert.AreEqual(FireResult.CoolingDown, weapon.TryFire());
            weapon.Tick(0.1f);
            Assert.AreEqual(FireResult.CoolingDown, weapon.TryFire());
            weapon.Tick(0.1f);
            Assert.AreEqual(FireResult.Fired, weapon.TryFire());
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void HeldFire_KeepsItsRate_AtAnyFrameRate(int fps)
        {
            var weapon = new Weapon(new WeaponStats(17f, 750f, 18f, 2f, true), 1000);
            int shots = 0;
            for (int i = 0; i < fps * 4; i++)
            {
                weapon.Tick(1f / fps);
                if (weapon.TryFire() == FireResult.Fired) shots++;
            }
            Assert.That(shots, Is.InRange(49, 51));
        }

        [Test]
        public void EveryBallCanBeFired_WithoutEverRefilling_AndMoreCanBeAdded()
        {
            var weapon = new Weapon(Pistol(), 60);
            for (int i = 0; i < 60; i++) { weapon.Tick(1f); Assert.AreEqual(FireResult.Fired, weapon.TryFire()); }
            weapon.Tick(1f);
            Assert.AreEqual(FireResult.Empty, weapon.TryFire());
            Assert.IsTrue(weapon.IsDry);
            weapon.Add(15);
            Assert.AreEqual(15, weapon.Balls);
            Assert.AreEqual(FireResult.Fired, weapon.TryFire());
        }

        [TestCase(0f, false, 25f)]
        [TestCase(25f, false, 25f)]
        [TestCase(37.5f, false, 18.75f)]
        [TestCase(50f, false, 12.5f)]
        [TestCase(500f, false, 12.5f)]
        [TestCase(10f, true, 50f)]
        public void Damage_FallsOffWithDistance(float distance, bool head, float expected)
        {
            Assert.AreEqual(expected, Pistol().DamageAt(distance, head), 0.01f);
        }
    }
}
