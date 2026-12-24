using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>A collider that passes hits to its owner.</summary>
    public sealed class Hitbox : MonoBehaviour
    {
        [SerializeField] private Damageable owner;
        [SerializeField] private bool isHead;

        public Damageable Owner => owner;
        public bool IsHead => isHead;
    }
}
