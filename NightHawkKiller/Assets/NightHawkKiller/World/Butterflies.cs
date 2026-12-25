using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>A few butterflies that flutter near the player, wherever that is.</summary>
    public sealed class Butterflies : MonoBehaviour
    {
        private const float Far = 14f, Near = 2.4f;

        [SerializeField] private Transform[] all;

        private Vector3[] _home;
        private float _clock;

        public void Follow(BuiltMaze maze, Vector3 player)
        {
            _home ??= new Vector3[all.Length];
            _clock += Time.deltaTime;
            for (int i = 0; i < all.Length; i++)
            {
                Vector3 away = _home[i] - player;
                away.y = 0f;
                // One left behind turns up at a new place further on.
                if (away.sqrMagnitude > Far * Far || _home[i] == Vector3.zero)
                {
                    Vector2 near = Random.insideUnitCircle.normalized * Random.Range(4f, Far - 2f);
                    _home[i] = maze.Center(maze.CellAt(player + new Vector3(near.x, 0f, near.y))) + Vector3.up * Random.Range(1.5f, 2.7f);
                }
                float t = _clock * 0.55f + i * 2.1f;
                var offset = new Vector3(Mathf.Sin(t) * 1.3f, 0.3f * Mathf.Sin(t * 2.7f), Mathf.Sin(t * 1.6f + i) * 1.3f);
                var way = new Vector3(Mathf.Cos(t) * 1.3f, 0f, 1.6f * Mathf.Cos(t * 1.6f + i) * 1.3f);
                Vector3 at = _home[i] + offset, fromPlayer = at - player;
                fromPlayer.y = 0f;
                // Never right in front of the eyes.
                if (fromPlayer.sqrMagnitude < Near * Near) at += fromPlayer.normalized * (Near - fromPlayer.magnitude);
                all[i].SetPositionAndRotation(at, Quaternion.LookRotation(way + Vector3.forward * 0.001f));
                float flap = 20f + 55f * Mathf.Sin(_clock * 17f + i);
                all[i].GetChild(0).localRotation = Quaternion.Euler(0f, 0f, -flap);
                all[i].GetChild(1).localRotation = Quaternion.Euler(0f, 0f, flap);
            }
        }
    }
}
