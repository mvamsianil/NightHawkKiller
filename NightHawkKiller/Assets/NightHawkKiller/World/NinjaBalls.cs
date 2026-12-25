using NightHawkKiller.Gameplay;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>The colour balls that ninjas throw: big, bright and slow enough to step aside. Reused from a fixed pool.</summary>
    public sealed class NinjaBalls : MonoBehaviour
    {
        private const float Life = 3f;
        private const float PlayerRadius = 0.42f;

        [SerializeField] private Renderer[] balls;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private CharacterController body;
        [SerializeField] private PaintSplats splats;

        /// <summary>Metres a second. Higher missions throw faster.</summary>
        public float Speed { get; set; } = 9f;

        private struct Flight { public Vector3 Velocity, Origin; public float Left, Damage; public Color Color; }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock _block;

        private Flight[] _flights;
        private int _next;

        private void Awake()
        {
            _flights = new Flight[balls.Length];
            _block = new MaterialPropertyBlock();
            Clear();
        }

        public void Clear()
        {
            for (int i = 0; i < balls.Length; i++)
            {
                _flights[i].Left = 0f;
                balls[i].gameObject.SetActive(false);
            }
        }

        public void Throw(Vector3 from, Vector3 target, float damage, Color color)
        {
            Vector3 direction = (target - from).normalized;
            _flights[_next] = new Flight { Velocity = direction * Speed, Origin = from, Left = Life, Damage = damage, Color = color };
            balls[_next].transform.position = from;
            _block.SetColor(BaseColor, color);
            balls[_next].SetPropertyBlock(_block);
            balls[_next].gameObject.SetActive(true);
            _next = (_next + 1) % balls.Length;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < balls.Length; i++)
            {
                if (_flights[i].Left <= 0f) continue;
                _flights[i].Left -= dt;
                Vector3 from = balls[i].transform.position, move = _flights[i].Velocity * dt;
                bool wall = Physics.Raycast(from, move, out RaycastHit hit, move.magnitude, Ninja.SolidMask, QueryTriggerInteraction.Ignore);
                Vector3 to = wall ? hit.point : from + move;
                if (HitsPlayer(from, to))
                {
                    health.Damage(_flights[i].Damage, _flights[i].Origin, _flights[i].Color);
                    _flights[i].Left = 0f;
                }
                else if (wall)
                {
                    splats.Splash(hit.point, hit.normal, _flights[i].Color, true);
                    _flights[i].Left = 0f;
                }
                balls[i].transform.position = to;
                if (_flights[i].Left <= 0f) balls[i].gameObject.SetActive(false);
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
