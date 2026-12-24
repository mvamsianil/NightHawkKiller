using System;
using NightHawkKiller.Gameplay;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>
    /// Practice target that walks a short patrol. When defeated it falls, turns to ash and leaves the maze
    /// completely: no body, collider or aim assist remains. The same object is reused for its replacement.
    /// </summary>
    [RequireComponent(typeof(Damageable))]
    public sealed class MazeTarget : MonoBehaviour
    {
        private const float FallSeconds = 0.35f;
        private const float DissolveSeconds = 0.5f;

        [SerializeField] private Transform pivot;
        [SerializeField] private float speed = 1.5f;
        [SerializeField] private float pause = 1.2f;

        private Damageable _health;
        private Collider[] _colliders;
        private Vector3 _from, _to;
        private float _wait;
        private float _flinch;
        private float _down;

        public bool IsAlive => gameObject.activeSelf && _health.IsAlive;
        public event Action<MazeTarget> Defeated;
        /// <summary>Raised once the target has completely vanished.</summary>
        public event Action<MazeTarget> Removed;

        private void Awake()
        {
            _health = GetComponent<Damageable>();
            _colliders = GetComponentsInChildren<Collider>(true);
            _health.Damaged += () => _flinch = 1f;
            _health.Died += OnDied;
        }

        public void Appear(Vector3 at, Vector3 patrolEnd)
        {
            gameObject.SetActive(true); // Runs Awake the first time.
            _from = at;
            _to = patrolEnd;
            _wait = pause;
            _flinch = _down = 0f;
            _health.Restore();
            foreach (Collider part in _colliders) part.enabled = true;
            pivot.localScale = Vector3.one;
            pivot.localRotation = Quaternion.identity;
            Vector3 facing = patrolEnd - at;
            transform.SetPositionAndRotation(at, facing == Vector3.zero ? Quaternion.identity : Quaternion.LookRotation(facing));
        }

        public void Disappear() => gameObject.SetActive(false);

        private void OnDied()
        {
            // Off at once, so a falling target never blocks shots or movement.
            foreach (Collider part in _colliders) part.enabled = false;
            Defeated?.Invoke(this);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _flinch = Mathf.MoveTowards(_flinch, 0f, dt * 6f);
            if (!_health.IsAlive)
            {
                _down += dt;
                pivot.localRotation = Quaternion.Euler(-88f * Mathf.Clamp01(_down / FallSeconds), 0f, 0f);
                pivot.localScale = Vector3.one * Mathf.Clamp01(1f - (_down - FallSeconds) / DissolveSeconds);
                if (_down < FallSeconds + DissolveSeconds) return;
                Disappear();
                Removed?.Invoke(this);
                return;
            }

            pivot.localRotation = Quaternion.Euler(-_flinch * 8f, 0f, 0f);
            if (_from == _to || (_wait -= dt) > 0f) return;
            transform.position = Vector3.MoveTowards(transform.position, _to, speed * dt);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(_to - _from), 240f * dt);
            if (transform.position != _to) return;
            (_from, _to) = (_to, _from);
            _wait = pause;
        }
    }
}
