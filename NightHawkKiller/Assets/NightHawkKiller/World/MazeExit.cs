using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>The way out: a red seal while closed, a tall green beam once open.</summary>
    public sealed class MazeExit : MonoBehaviour
    {
        [SerializeField] private GameObject seal;
        [SerializeField] private GameObject beam;
        [SerializeField] private float reach = 1.4f;

        public bool IsOpen { get; private set; }

        public void Place(Vector3 position)
        {
            transform.position = position;
            SetOpen(false);
        }

        public void SetOpen(bool open)
        {
            IsOpen = open;
            seal.SetActive(!open);
            beam.SetActive(open);
        }

        public float DistanceTo(Vector3 player)
        {
            Vector3 offset = player - transform.position;
            offset.y = 0f;
            return offset.magnitude;
        }

        public bool Contains(Vector3 player) => DistanceTo(player) <= reach;
    }
}
