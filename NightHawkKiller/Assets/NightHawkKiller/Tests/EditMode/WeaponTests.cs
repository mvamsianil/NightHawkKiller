using NightHawkKiller.Core;
using NUnit.Framework;

namespace NightHawkKiller.Tests
{
    public class WeaponTests
    {
        private static WeaponStats Pistol(bool automatic = false) =>
            new WeaponStats(25f, 300f, 12, 1.4f, 25f, 2f, automatic);

        [Test]
        public void Firing_UsesOneRound_AndRespectsFireRate()
        {
            var weapon = new Weapon(Pistol(), 24);
            Assert.AreEqual(FireResult.Fired, weapon.TryFire());
            Assert.AreEqual(11, weapon.Magazine);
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
            var weapon = new Weapon(new WeaponStats(17f, 750f, 1000, 2f, 18f, 2f, true), 0);
            int shots = 0;
            for (int i = 0; i < fps * 4; i++)
            {
                weapon.Tick(1f / fps);
                if (weapon.TryFire() == FireResult.Fired) shots++;
            }
            Assert.That(shots, Is.InRange(49, 51));
        }

        [Test]
        public void EmptyMagazine_CannotFire()
        {
            var weapon = new Weapon(Pistol(), 0);
            for (int i = 0; i < 12; i++) { weapon.Tick(1f); Assert.AreEqual(FireResult.Fired, weapon.TryFire()); }
            weapon.Tick(1f);
            Assert.AreEqual(FireResult.Empty, weapon.TryFire());
            Assert.IsTrue(weapon.IsDry);
            Assert.IsFalse(weapon.TryStartReload());
        }

        [Test]
        public void Reload_MovesAmmoOnlyWhenComplete_AndBlocksFiring()
        {
            var weapon = new Weapon(Pistol(), 5);
            for (int i = 0; i < 10; i++) { weapon.Tick(1f); weapon.TryFire(); }
            Assert.IsTrue(weapon.TryStartReload());
            Assert.IsFalse(weapon.Tick(1.3f));
            Assert.AreEqual(2, weapon.Magazine);
            Assert.AreEqual(FireResult.Reloading, weapon.TryFire());
            Assert.IsTrue(weapon.Tick(0.1f));
            Assert.AreEqual(7, weapon.Magazine);
            Assert.AreEqual(0, weapon.Reserve);
        }

        [Test]
        public void CancelledReload_MovesNothing_AndRestartsFromZero()
        {
            var weapon = new Weapon(Pistol(), 24);
            weapon.TryFire();
            weapon.TryStartReload();
            weapon.Tick(1.3f);
            weapon.CancelReload();
            Assert.AreEqual(11, weapon.Magazine);
            Assert.AreEqual(24, weapon.Reserve);
            weapon.TryStartReload();
            Assert.IsFalse(weapon.Tick(0.2f));
        }

        [Test]
        public void FullMagazine_DoesNotReload()
        {
            Assert.IsFalse(new Weapon(Pistol(), 24).TryStartReload());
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
