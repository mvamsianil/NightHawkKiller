using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>One toy as held in the hands: where it sits, where the ball leaves, and the part that bounces back.</summary>
    public sealed class WeaponModel : MonoBehaviour
    {
        [SerializeField] private Vector3 hipPosition;
        [SerializeField] private Vector3 aimPosition;
        [SerializeField] private Vector3 muzzle;
        [SerializeField] private Transform slide;
        [SerializeField] private float slideTravel;
        [SerializeField] private Renderer nextBall;

        private Vector3 _slideHome;

        public Vector3 HipPosition => hipPosition;
        public Vector3 AimPosition => aimPosition;
        public Vector3 Muzzle => muzzle;
        public Renderer NextBall => nextBall;

        private void Awake() { if (slide != null) _slideHome = slide.localPosition; }

        /// <summary>0 is closed and 1 is fully back.</summary>
        public void Cycle(float open)
        {
            if (slide != null) slide.localPosition = _slideHome + Vector3.back * (slideTravel * open);
        }
    }
}
