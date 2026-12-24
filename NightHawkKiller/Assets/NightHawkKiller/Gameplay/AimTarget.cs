using System.Collections.Generic;
using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>Marks something aim assist may help with while it is alive.</summary>
    [RequireComponent(typeof(Damageable))]
    public sealed class AimTarget : MonoBehaviour
    {
        private static readonly List<AimTarget> Active = new List<AimTarget>();

        [SerializeField] private Transform aimPoint;
        private Damageable _damageable;

        public static IReadOnlyList<AimTarget> All => Active;
        public bool IsValid => _damageable.IsAlive;
        public Vector3 Point => aimPoint.position;

        private void Awake() => _damageable = GetComponent<Damageable>();
        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);
    }
}
