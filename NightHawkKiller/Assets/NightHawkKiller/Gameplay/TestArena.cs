using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>Practice rules: never runs out of ammunition for good.</summary>
    public sealed class TestArena : MonoBehaviour
    {
        [SerializeField] private WeaponController weapon;
        [SerializeField] private int resupply = 48;

        private void Update()
        {
            if (weapon.Weapon.IsDry) weapon.AddReserve(resupply);
        }
    }
}
