using NightHawkKiller.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace NightHawkKiller.UI
{
    /// <summary>Ammunition, crosshair, reload ring, hit marker and accuracy.</summary>
    [DefaultExecutionOrder(30)]
    public sealed class ArenaHud : MonoBehaviour
    {
        [SerializeField] private WeaponController weapon;
        [SerializeField] private PlayerController player;
        [SerializeField] private PerformanceLog performance;
        [SerializeField] private Text weaponName;
        [SerializeField] private Text magazine;
        [SerializeField] private Text reserve;
        [SerializeField] private Text score;
        [SerializeField] private Text fps;
        [SerializeField] private Image reloadRing;
        [SerializeField] private CanvasGroup hitMarker;
        [SerializeField] private Graphic[] hitMarkerParts;
        [SerializeField] private RectTransform[] crosshair;
        [SerializeField] private WeaponView weaponView;
        [SerializeField] private GameObject scope;

        private float _shownFps = -1f;
        private float _spread;

        private void OnEnable()
        {
            weapon.AmmoChanged += ShowAmmo;
            weapon.HitConfirmed += ShowHit;
            weapon.Fired += Bloom;
            weapon.SilencerChanged += ShowName;
            weapon.WeaponChanged += ShowName;
            if (weapon.Weapon == null) return; // The first time, Start fills everything in.
            ShowName();
            ShowAmmo();
            ShowScore();
        }

        private void OnDisable()
        {
            weapon.AmmoChanged -= ShowAmmo;
            weapon.HitConfirmed -= ShowHit;
            weapon.Fired -= Bloom;
            weapon.SilencerChanged -= ShowName;
            weapon.WeaponChanged -= ShowName;
            scope.SetActive(false);
        }

        private void Start()
        {
            fps.gameObject.SetActive(Debug.isDebugBuild);
            hitMarker.alpha = 0f;
            ShowName();
            ShowAmmo();
            ShowScore();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            reloadRing.fillAmount = weapon.Weapon.ReloadProgress;
            hitMarker.alpha = Mathf.MoveTowards(hitMarker.alpha, 0f, dt * 5f);

            bool scoped = weaponView.ThroughScope;
            if (scope.activeSelf != scoped)
            {
                scope.SetActive(scoped);
                foreach (RectTransform line in crosshair) line.gameObject.SetActive(!scoped);
            }
            float rest = player.IsAiming ? 6f : 14f + player.PlanarSpeed * 2.5f;
            _spread = Mathf.Lerp(_spread, rest, 1f - Mathf.Exp(-14f * dt));
            crosshair[0].anchoredPosition = new Vector2(0f, _spread);
            crosshair[1].anchoredPosition = new Vector2(0f, -_spread);
            crosshair[2].anchoredPosition = new Vector2(-_spread, 0f);
            crosshair[3].anchoredPosition = new Vector2(_spread, 0f);

            if (!Mathf.Approximately(_shownFps, performance.LastFps))
            {
                _shownFps = performance.LastFps;
                fps.text = _shownFps.ToString("F0") + " FPS";
            }
        }

        private void ShowName() => weaponName.text =
            weapon.Definition.DisplayName.ToUpperInvariant() + (weapon.Silenced ? "  SILENCED" : "");

        private void Bloom() => _spread += 16f;

        private void ShowAmmo()
        {
            magazine.text = weapon.Weapon.Magazine.ToString();
            magazine.color = weapon.Weapon.Magazine <= 3 ? new Color(0.95f, 0.35f, 0.25f) : new Color(0.96f, 0.93f, 0.86f);
            reserve.text = "/ " + weapon.Weapon.Reserve;
            ShowScore();
        }

        private void ShowHit(bool killed, bool head)
        {
            hitMarker.alpha = 1f;
            Color color = killed ? new Color(0.95f, 0.3f, 0.2f) : head ? new Color(1f, 0.8f, 0.3f) : Color.white;
            foreach (Graphic part in hitMarkerParts) part.color = color;
        }

        private void ShowScore()
        {
            int accuracy = weapon.ShotsFired == 0 ? 0 : Mathf.RoundToInt(100f * weapon.ShotsHit / weapon.ShotsFired);
            score.text = "ACCURACY " + accuracy + "%";
        }
    }
}
