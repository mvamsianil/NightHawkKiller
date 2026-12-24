using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>Development builds only: logs frame timing every five seconds for device tests.</summary>
    public sealed class PerformanceLog : MonoBehaviour
    {
        private const float Window = 5f;

        private int _frames;
        private int _slow;
        private float _elapsed;
        private float _worst;

        public float LastFps { get; private set; }

        private void Awake()
        {
            if (!Debug.isDebugBuild) enabled = false;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _frames++;
            _elapsed += dt;
            _worst = Mathf.Max(_worst, dt);
            if (dt > 0.025f) _slow++;
            if (_elapsed < Window) return;

            LastFps = _frames / _elapsed;
            Debug.Log($"[Perf] fps={LastFps:F1} worst={_worst * 1000f:F1}ms slow={_slow}/{_frames}");
            _frames = _slow = 0;
            _elapsed = _worst = 0f;
        }
    }
}
