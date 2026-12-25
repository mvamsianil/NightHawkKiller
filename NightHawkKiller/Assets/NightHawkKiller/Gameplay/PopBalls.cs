using System;
using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>
    /// The player's colour balls in flight. Where a ball lands is known when it leaves the toy; whoever it was meant for
    /// is only splashed when it gets there. Balls come from a fixed pool.
    /// </summary>
    [DefaultExecutionOrder(12)]
    public sealed class PopBalls : MonoBehaviour
    {
        private const float Speed = 42f, Farthest = 45f;

        [SerializeField] private Renderer[] balls;
        [SerializeField] private PaintSplats splats;

        /// <summary>What a ball carries to its target.</summary>
        public struct Cargo
        {
            public Hitbox Target;
            public float Paint;
            public bool Sneaky;
            public int Shot;
            public Color Color;
        }

        private struct Flight
        {
            public bool Active, Lands;
            public Vector3 From, To, Normal;
            public Transform Mark; // The target may move on while the ball is in the air.
            public float Gone, Seconds;
            public Cargo Cargo;
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private Flight[] _flights;
        private MaterialPropertyBlock _block;
        private int _next;

        public event Action<Cargo> Landed;

        /// <summary>Takes every ball out of the air. The weapon calls this before anything else here runs.</summary>
        public void Clear()
        {
            _flights ??= new Flight[balls.Length];
            _block ??= new MaterialPropertyBlock();
            for (int i = 0; i < balls.Length; i++)
            {
                _flights[i].Active = false;
                balls[i].gameObject.SetActive(false);
            }
        }

        /// <summary>Sends a ball to a point. Without a surface there, it flies on and is gone.</summary>
        public void Launch(Vector3 from, Vector3 to, Vector3 normal, bool lands, Cargo cargo)
        {
            if (!lands) to = from + (to - from).normalized * Farthest;
            var flight = new Flight
            {
                Active = true, Lands = lands, From = from, To = to, Normal = normal, Cargo = cargo,
                Seconds = Vector3.Distance(from, to) / Speed
            };
            if (cargo.Target != null)
            {
                flight.Mark = cargo.Target.transform;
                flight.To = flight.Mark.InverseTransformPoint(to);
            }
            _flights[_next] = flight;
            Renderer ball = balls[_next];
            ball.transform.position = from;
            _block.SetColor(BaseColor, cargo.Color);
            ball.SetPropertyBlock(_block);
            ball.gameObject.SetActive(true);
            _next = (_next + 1) % balls.Length;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            for (int i = 0; i < _flights.Length; i++)
            {
                if (!_flights[i].Active) continue;
                Flight flight = _flights[i];
                flight.Gone += dt;
                Vector3 to = flight.Mark != null ? flight.Mark.TransformPoint(flight.To) : flight.To;
                float t = Mathf.Clamp01(flight.Gone / Mathf.Max(0.001f, flight.Seconds));
                balls[i].transform.position = Vector3.Lerp(flight.From, to, t);
                flight.Active = t < 1f;
                _flights[i] = flight;
                if (flight.Active) continue;
                balls[i].gameObject.SetActive(false);
                if (!flight.Lands) continue;
                splats.Splash(to, flight.Normal, flight.Cargo.Color, flight.Cargo.Target == null);
                Landed?.Invoke(flight.Cargo);
            }
        }
    }
}
