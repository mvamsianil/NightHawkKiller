using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>Droplets and splats of paint from fixed pools. The oldest splat makes room for the newest.</summary>
    public sealed class PaintSplats : MonoBehaviour
    {
        private const float SpreadSeconds = 0.14f;
        private const float Large = 0.95f, Small = 0.34f;

        [SerializeField] private ParticleSystem drops;
        [SerializeField] private Renderer[] marks;
        [Tooltip("Different shapes of splat")]
        [SerializeField] private Material[] shapes;
        [SerializeField] private AudioSource speaker;
        [SerializeField] private AudioClip[] sounds;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock _block;
        private float[] _age, _size;
        private int _next;

        /// <summary>How many splats are on show.</summary>
        public int Count { get; private set; }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _age = new float[marks.Length];
            _size = new float[marks.Length];
            Clear();
        }

        /// <summary>Wipes everything clean, for when the walls the paint was on are gone.</summary>
        public void Clear()
        {
            foreach (Renderer mark in marks) mark.gameObject.SetActive(false);
            Count = 0;
        }

        public void Splash(Vector3 point, Vector3 normal, Color color, bool stays)
        {
            var emit = new ParticleSystem.EmitParams { position = point + normal * 0.05f, startColor = color };
            for (int i = 0; i < 12; i++)
            {
                emit.velocity = (normal + Random.insideUnitSphere * 0.9f) * Random.Range(1.2f, 3.6f);
                emit.startSize = Random.Range(0.04f, 0.11f);
                drops.Emit(emit, 1);
            }
            speaker.transform.position = point;
            speaker.pitch = Random.Range(0.92f, 1.12f);
            speaker.PlayOneShot(sounds[Random.Range(0, sounds.Length)]);
            if (!stays) return;

            Renderer mark = marks[_next];
            Quaternion facing = Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            _size[_next] = Fits(point, normal, facing) ? Large * Random.Range(0.8f, 1.1f) : Small;
            _age[_next] = 0f;
            mark.sharedMaterial = shapes[Random.Range(0, shapes.Length)];
            _block.SetColor(BaseColor, color);
            mark.SetPropertyBlock(_block);
            // Each a hair further out than the last, so newer paint always covers older paint.
            mark.transform.SetPositionAndRotation(point + normal * (0.006f + 0.0004f * _next), facing);
            mark.transform.localScale = Vector3.zero;
            if (!mark.gameObject.activeSelf) Count++;
            mark.gameObject.SetActive(true);
            _next = (_next + 1) % marks.Length;
        }

        /// <summary>Whether there is wall behind a large splat on every side, so none hangs in the air.</summary>
        private static bool Fits(Vector3 point, Vector3 normal, Quaternion facing)
        {
            for (int side = 0; side < 4; side++)
            {
                Vector3 edge = facing * Quaternion.Euler(0f, 0f, side * 90f) * Vector3.up * (Large * 0.42f);
                if (!Physics.Raycast(point + edge + normal * 0.1f, -normal, 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            }
            return true;
        }

        private void Update()
        {
            for (int i = 0; i < marks.Length; i++)
            {
                if (_age[i] >= SpreadSeconds || !marks[i].gameObject.activeSelf) continue;
                _age[i] += Time.deltaTime;
                float t = Mathf.Clamp01(_age[i] / SpreadSeconds);
                marks[i].transform.localScale = Vector3.one * (_size[i] * (1f - (1f - t) * (1f - t)));
            }
        }
    }
}
