using NightHawkKiller.Gameplay;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>Visible, dodgeable throwing stars, reused from a fixed pool.</summary>
    public sealed class ShurikenPool : MonoBehaviour
    {
        private const float Speed = 15f;
        private const float Life = 2.5f;
        private const float PlayerRadius = 0.42f;

        [SerializeField] private Transform[] stars;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private CharacterController body;
        [SerializeField] private ImpactEffects impacts;

        private struct Flight { public Vector3 Velocity, Origin; public float Left, Damage; }

        private Flight[] _flights;
        private int _next;

        private void Awake()
        {
            _flights = new Flight[stars.Length];
            Clear();
        }

        public void Clear()
        {
            for (int i = 0; i < stars.Length; i++)
            {
                _flights[i].Left = 0f;
                stars[i].gameObject.SetActive(false);
            }
        }

        public void Throw(Vector3 from, Vector3 target, float damage)
        {
            Vector3 direction = (target - from).normalized;
            _flights[_next] = new Flight { Velocity = direction * Speed, Origin = from, Left = Life, Damage = damage };
            stars[_next].SetPositionAndRotation(from, Quaternion.LookRotation(direction));
            stars[_next].gameObject.SetActive(true);
            _next = (_next + 1) % stars.Length;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < stars.Length; i++)
            {
                if (_flights[i].Left <= 0f) continue;
                _flights[i].Left -= dt;
                Vector3 from = stars[i].position, move = _flights[i].Velocity * dt;
                bool wall = Physics.Raycast(from, move, out RaycastHit hit, move.magnitude, Ninja.SolidMask, QueryTriggerInteraction.Ignore);
                Vector3 to = wall ? hit.point : from + move;
                if (HitsPlayer(from, to))
                {
                    health.Damage(_flights[i].Damage, _flights[i].Origin);
                    _flights[i].Left = 0f;
                }
                else if (wall)
                {
                    impacts.Play(hit.point, hit.normal, false);
                    _flights[i].Left = 0f;
                }
                stars[i].position = to;
                stars[i].Rotate(0f, 1400f * dt, 0f, Space.Self);
                if (_flights[i].Left <= 0f) stars[i].gameObject.SetActive(false);
            }
        }

        private bool HitsPlayer(Vector3 from, Vector3 to)
        {
            Vector3 feet = body.transform.position;
            Vector3 step = to - from, offset = feet - from;
            step.y = offset.y = 0f;
            float along = step.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(offset, step) / step.sqrMagnitude);
            if ((offset - step * along).sqrMagnitude > PlayerRadius * PlayerRadius) return false;
            float height = Mathf.Lerp(from.y, to.y, along) - feet.y;
            return height >= 0f && height <= body.height;
        }
    }
}
