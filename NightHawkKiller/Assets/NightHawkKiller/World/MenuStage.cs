using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>
    /// The scene behind the home page: a sunny morning, and ninjas that peep out from behind a garden gate.
    /// It keeps moving while the game itself is stopped.
    /// </summary>
    public sealed class MenuStage : MonoBehaviour
    {
        private const float PeepSeconds = 7f;

        [SerializeField] private Camera view;
        [SerializeField] private NinjaRig[] figures;
        [Tooltip("Scout, Ambush, Hunter, Elite")]
        [SerializeField] private Mesh[] bodies;
        [Tooltip("Where each figure goes when it hides. The hero stays where it is.")]
        [SerializeField] private Transform[] hideouts;
        [Tooltip("The figure the picture is built around")]
        [SerializeField] private Transform hero;
        [Tooltip("Where the hero stands across the screen: -1 is the left edge, 1 the right")]
        [SerializeField] private float heroAcross;

        private Vector3 _home;
        private Quaternion _facing;
        private float _aspect;
        private Vector3[] _places;

        private void Awake()
        {
            _home = view.transform.localPosition;
            _facing = view.transform.localRotation;
            _places = System.Array.ConvertAll(figures, f => f.transform.localPosition);
        }

        private void Start()
        {
            for (int i = 0; i < figures.Length; i++)
            {
                figures[i].Viewer = view;
                figures[i].Dress(bodies[i], (NinjaKind)i, i * 2.3f);
            }
        }

        public void Show(bool visible)
        {
            view.enabled = visible;
            gameObject.SetActive(visible);
        }

        private void Update()
        {
            float time = Time.unscaledTime;
            if (!Mathf.Approximately(_aspect, view.aspect)) Compose();
            view.transform.localPosition = _home + new Vector3(0.07f * Mathf.Sin(time * 0.21f), 0.025f * Mathf.Sin(time * 0.33f), 0f);
            view.transform.localRotation = _facing * Quaternion.Euler(0.15f * Mathf.Sin(time * 0.27f), 0.4f * Mathf.Sin(time * 0.17f), 0f);

            for (int i = 0; i < figures.Length; i++)
            {
                figures[i].Stand(Time.unscaledDeltaTime);
                if (figures[i].transform == hero) continue;
                // Out most of the time, and away for a moment now and then.
                float hidden = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 0.95f, Mathf.Sin(time * 2f * Mathf.PI / (PeepSeconds + i) + i * 1.9f)));
                figures[i].transform.localPosition = Vector3.Lerp(_places[i], hideouts[i].localPosition, hidden);
            }
        }

        /// <summary>Keeps the hero at the same place on the screen, on wide phones and square tablets alike.</summary>
        private void Compose()
        {
            _aspect = view.aspect;
            float reach = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * _aspect;
            _home.x = hero.localPosition.x - heroAcross * reach * (hero.localPosition.z - _home.z);
        }
    }
}
