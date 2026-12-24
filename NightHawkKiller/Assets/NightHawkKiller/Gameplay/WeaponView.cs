using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>Moves the first-person weapon: aiming, kick, reload, walking sway and wall avoidance.</summary>
    [DefaultExecutionOrder(20)]
    public sealed class WeaponView : MonoBehaviour
    {
        [SerializeField] private WeaponController weapon;
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform view;
        [SerializeField] private Light flashLight;
        [SerializeField] private Renderer flash;
        [SerializeField] private GameObject silencer;
        [SerializeField] private Transform muzzle;
        [SerializeField] private float silencerLength = 0.14f;
        [SerializeField] private Vector3 hipPosition = new Vector3(0.2f, -0.19f, 0.42f);
        [SerializeField] private Vector3 aimPosition = new Vector3(0f, -0.105f, 0.36f);
        [SerializeField] private float weaponLength = 0.75f;

        private const float FlashSeconds = 0.045f;

        private Vector3 _muzzleHome;
        private float _aim;
        private float _kick;
        private float _flashLeft;
        private float _stride;
        private float _retreat;

        private void OnEnable()
        {
            _muzzleHome = muzzle.localPosition;
            weapon.Fired += OnFired;
            weapon.SilencerChanged += ShowSilencer;
            ShowSilencer();
            SetFlash(false);
        }

        private void OnDisable()
        {
            weapon.Fired -= OnFired;
            weapon.SilencerChanged -= ShowSilencer;
            muzzle.localPosition = _muzzleHome;
        }

        private void ShowSilencer()
        {
            silencer.SetActive(weapon.Silenced);
            muzzle.localPosition = _muzzleHome + (weapon.Silenced ? Vector3.forward * silencerLength : Vector3.zero);
        }

        private void OnFired()
        {
            _kick = 1f;
            _flashLeft = FlashSeconds;
            flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            SetFlash(!weapon.Silenced); // A silencer hides the flash as well.
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            _aim = Mathf.MoveTowards(_aim, player.IsAiming ? 1f : 0f, dt * 7f);
            _kick = Mathf.Lerp(_kick, 0f, 1f - Mathf.Exp(-16f * dt));
            _stride += player.PlanarSpeed * dt * 1.9f;

            float moving = Mathf.Clamp01(player.PlanarSpeed / 4f) * Mathf.Lerp(1f, 0.2f, _aim);
            var sway = new Vector3(Mathf.Sin(_stride) * 0.012f, -Mathf.Abs(Mathf.Cos(_stride)) * 0.01f, 0f) * moving;

            float wanted = 0f;
            if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, weaponLength,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                wanted = weaponLength - hit.distance;
            _retreat = Mathf.Lerp(_retreat, wanted, 1f - Mathf.Exp(-18f * dt));

            // Dips and tilts out of sight halfway through a reload, then returns.
            float reload = Mathf.Sin(weapon.Weapon.ReloadProgress * Mathf.PI);
            float sprint = player.IsSprinting ? 1f : 0f;
            float lowered = player.IsDown ? 0.5f : 0f;

            Vector3 target = Vector3.Lerp(hipPosition, aimPosition, Mathf.SmoothStep(0f, 1f, _aim)) + sway;
            target += new Vector3(0f, -0.16f * reload - 0.04f * sprint - lowered, -0.05f * _kick - _retreat);
            transform.localPosition = target;
            transform.localRotation = Quaternion.Slerp(transform.localRotation,
                Quaternion.Euler(-7f * _kick + 38f * reload + 14f * sprint, -10f * sprint, 28f * reload),
                1f - Mathf.Exp(-22f * dt));

            if (_flashLeft > 0f && (_flashLeft -= dt) <= 0f) SetFlash(false);
        }

        private void SetFlash(bool on)
        {
            flash.enabled = on;
            flashLight.enabled = on;
        }
    }
}
