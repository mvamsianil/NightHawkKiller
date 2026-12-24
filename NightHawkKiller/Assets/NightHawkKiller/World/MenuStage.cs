using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>The line-up of ninjas behind the main menu. It keeps moving while the game itself is stopped.</summary>
    public sealed class MenuStage : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private NinjaRig[] figures;
        [Tooltip("Scout, Ambush, Hunter, Elite")]
        [SerializeField] private Material[] outfits;
        [SerializeField] private Mesh[] bodies;

        private void Start()
        {
            for (int i = 0; i < figures.Length; i++) figures[i].Dress(bodies[i], outfits[i], (NinjaKind)i, i * 2.3f);
        }

        public void Show(bool visible)
        {
            view.enabled = visible;
            gameObject.SetActive(visible);
        }

        private void Update()
        {
            foreach (NinjaRig figure in figures) figure.Stand(Time.unscaledDeltaTime);
        }
    }
}
