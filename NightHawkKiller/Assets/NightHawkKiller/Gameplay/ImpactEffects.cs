using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>Sparks and bullet marks from fixed pools, so shooting never allocates.</summary>
    public sealed class ImpactEffects : MonoBehaviour
    {
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private Transform[] marks;

        private int _next;

        private void Awake() => Clear();

        /// <summary>Removes every bullet mark, for when the walls they were on are gone.</summary>
        public void Clear()
        {
            foreach (Transform mark in marks) mark.gameObject.SetActive(false);
        }

        public void Play(Vector3 point, Vector3 normal, bool onTarget)
        {
            var emit = new ParticleSystem.EmitParams
            {
                position = point + normal * 0.02f,
                startColor = onTarget ? new Color(1f, 0.35f, 0.2f) : new Color(1f, 0.8f, 0.45f)
            };
            for (int i = 0; i < 8; i++)
            {
                emit.velocity = (normal + Random.insideUnitSphere * 0.8f) * Random.Range(1.5f, 4f);
                sparks.Emit(emit, 1);
            }

            if (onTarget || marks.Length == 0) return;
            Transform mark = marks[_next];
            _next = (_next + 1) % marks.Length;
            mark.SetPositionAndRotation(point + normal * 0.004f, Quaternion.LookRotation(-normal));
            mark.gameObject.SetActive(true);
        }
    }
}
