using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>One gun as held in the hands: where it sits, where the shot leaves, and the part that cycles.</summary>
    public sealed class WeaponModel : MonoBehaviour
    {
        [SerializeField] private Vector3 hipPosition;
        [SerializeField] private Vector3 aimPosition;
        [SerializeField] private Vector3 muzzle;
        [SerializeField] private Transform slide;
        [SerializeField] private float slideTravel;

        private Vector3 _slideHome;

        public Vector3 HipPosition => hipPosition;
        public Vector3 AimPosition => aimPosition;
        public Vector3 Muzzle => muzzle;

        private void Awake() { if (slide != null) _slideHome = slide.localPosition; }

        /// <summary>0 is closed and 1 is fully back.</summary>
        public void Cycle(float open)
        {
            if (slide != null) slide.localPosition = _slideHome + Vector3.back * (slideTravel * open);
        }
    }
}
