using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>Practice target: falls when defeated, then stands up again. Can slide side to side.</summary>
    [RequireComponent(typeof(Damageable))]
    public sealed class TargetDummy : MonoBehaviour
    {
        [SerializeField] private Transform pivot;
        [SerializeField] private float riseAfter = 2.5f;
        [SerializeField] private float slideDistance;
        [SerializeField] private float slideSpeed = 1.5f;

        private Damageable _health;
        private Vector3 _origin;
        private float _downFor;
        private float _tilt;
        private float _flinch;
        private float _slide;

        private void Awake()
        {
            _health = GetComponent<Damageable>();
            _origin = transform.position;
        }

        private void OnEnable() { _health.Damaged += OnDamaged; _health.Died += OnDied; }
        private void OnDisable() { _health.Damaged -= OnDamaged; _health.Died -= OnDied; }

        private void OnDamaged() => _flinch = 1f;
        private void OnDied() => _downFor = 0f;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_health.IsAlive)
            {
                if (slideDistance > 0f)
                {
                    _slide += dt * slideSpeed;
                    transform.position = _origin +
                        transform.right * (Mathf.PingPong(_slide, slideDistance * 2f) - slideDistance);
                }
            }
            else if ((_downFor += dt) >= riseAfter)
            {
                _health.Restore();
            }

            _tilt = Mathf.MoveTowards(_tilt, _health.IsAlive ? 0f : 88f, dt * 320f);
            _flinch = Mathf.MoveTowards(_flinch, 0f, dt * 6f);
            pivot.localRotation = Quaternion.Euler(-_tilt - _flinch * 8f, 0f, 0f);
        }
    }
}
