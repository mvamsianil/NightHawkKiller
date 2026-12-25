using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>
    /// The scene behind the home page: the ninjas before a gate, with a red moon at their backs.
    /// It keeps moving while the game itself is stopped.
    /// </summary>
    public sealed class MenuStage : MonoBehaviour
    {
        private const float HawkSeconds = 34f;

        [SerializeField] private Camera view;
        [SerializeField] private NinjaRig[] figures;
        [Tooltip("Scout, Ambush, Hunter, Elite")]
        [SerializeField] private Material[] outfits;
        [SerializeField] private Mesh[] bodies;

        [Header("Light")]
        [SerializeField] private Light sun;
        [SerializeField] private Color moonlight, skyLight, sideLight, groundLight, fogColor;
        [SerializeField] private float moonIntensity, fogDensity;
        [SerializeField] private Vector2 moonAngles;
        [SerializeField] private Light[] lanterns;

        [Header("Places")]
        [Tooltip("The figure the picture is built around")]
        [SerializeField] private Transform hero;
        [Tooltip("Where the hero stands across the screen: -1 is the left edge, 1 the right")]
        [SerializeField] private float heroAcross;
        [Tooltip("Things so far away that they must follow the camera to stay behind the hero")]
        [SerializeField] private Transform sky;
        [SerializeField] private Transform hawk;
        [SerializeField] private Transform[] mist;

        private Vector3 _home;
        private Quaternion _facing;
        private float _aspect;
        private float[] _glow, _mistAt;

        private void Awake()
        {
            _home = view.transform.localPosition;
            _facing = view.transform.localRotation;
            _glow = System.Array.ConvertAll(lanterns, l => l.intensity);
            _mistAt = System.Array.ConvertAll(mist, m => m.localPosition.x);
        }

        private void Start()
        {
            for (int i = 0; i < figures.Length; i++) figures[i].Dress(bodies[i], outfits[i], (NinjaKind)i, i * 2.3f);
        }

        public void Show(bool visible)
        {
            view.enabled = visible;
            gameObject.SetActive(visible);
            if (!visible) return;
            sun.enabled = true;
            sun.color = moonlight;
            sun.intensity = moonIntensity;
            sun.transform.rotation = Quaternion.Euler(moonAngles.x, moonAngles.y, 0f);
            RenderSettings.ambientSkyColor = skyLight;
            RenderSettings.ambientEquatorColor = sideLight;
            RenderSettings.ambientGroundColor = groundLight;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
        }

        private void Update()
        {
            float time = Time.unscaledTime;
            foreach (NinjaRig figure in figures) figure.Stand(Time.unscaledDeltaTime);
            if (!Mathf.Approximately(_aspect, view.aspect)) Compose();

            view.transform.localPosition = _home + new Vector3(0.07f * Mathf.Sin(time * 0.21f), 0.025f * Mathf.Sin(time * 0.33f), 0f);
            view.transform.localRotation = _facing * Quaternion.Euler(0.15f * Mathf.Sin(time * 0.27f), 0.4f * Mathf.Sin(time * 0.17f), 0f);

            for (int i = 0; i < lanterns.Length; i++) lanterns[i].intensity = _glow[i] * (0.86f + 0.14f * Mathf.PerlinNoise(time * 3f, i * 7.3f));
            for (int i = 0; i < mist.Length; i++)
            {
                Vector3 at = mist[i].localPosition;
                at.x = _mistAt[i] + (i % 2 == 0 ? 1.6f : -1.6f) * Mathf.Sin(time * (0.05f + 0.012f * i) + i);
                mist[i].localPosition = at;
            }

            // Across the moon from right to left, with a few wing beats now and then.
            float t = Mathf.Repeat(time / HawkSeconds + 0.35f, 1f);
            float beat = Mathf.Max(0f, Mathf.Sin(time * 0.7f)) * Mathf.Sin(time * 9f);
            hawk.localPosition = new Vector3(Mathf.Lerp(15f, -15f, t), 1.6f + 0.9f * Mathf.Sin(t * 5f), 0f);
            hawk.localRotation = Quaternion.Euler(0f, 0f, 9f * Mathf.Cos(t * 5f));
            hawk.localScale = new Vector3(4.6f, 4.6f * (0.8f + 0.25f * beat), 1f);
        }

        /// <summary>Keeps the hero and the moon at the same place on the screen, on wide phones and square tablets alike.</summary>
        private void Compose()
        {
            _aspect = view.aspect;
            float reach = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * _aspect;
            _home.x = hero.localPosition.x - heroAcross * reach * (hero.localPosition.z - _home.z);
            Vector3 at = sky.localPosition;
            at.x = _home.x + heroAcross * reach * (at.z - _home.z);
            sky.localPosition = at;
        }
    }
}
