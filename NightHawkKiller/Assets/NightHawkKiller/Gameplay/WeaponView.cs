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
        [Tooltip("In the order of WeaponKind")]
        [SerializeField] private WeaponModel[] models;

        private const float FlashSeconds = 0.045f;

        private int _shown = -1;
        private float _open;
        private float _aim;
        private float _kick;
        private float _flashLeft;
        private float _stride;
        private float _retreat;

        /// <summary>True while looking through a scope, when the gun itself is out of the picture.</summary>
        public bool ThroughScope => _aim > 0.85f && weapon.Definition.Scoped && weapon.SwitchProgress <= 0f;

        private WeaponModel Model => models[_shown];

        private void OnEnable()
        {
            if (_shown < 0) Hold((int)weapon.Kind);
            weapon.Fired += OnFired;
            weapon.SilencerChanged += ShowSilencer;
            ShowSilencer();
            SetFlash(false);
        }

        private void OnDisable()
        {
            weapon.Fired -= OnFired;
            weapon.SilencerChanged -= ShowSilencer;
        }

        private void ShowSilencer()
        {
            silencer.SetActive(weapon.Silenced);
            silencer.transform.localPosition = Model.Muzzle + Vector3.forward * (silencerLength * 0.45f);
            muzzle.localPosition = Model.Muzzle + (weapon.Silenced ? Vector3.forward * silencerLength : Vector3.zero);
        }

        private void Hold(int kind)
        {
            _shown = kind;
            for (int i = 0; i < models.Length; i++) models[i].gameObject.SetActive(i == kind);
        }

        private void OnFired()
        {
            _kick = 1f;
            _open = 1f;
            _flashLeft = FlashSeconds;
            flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            SetFlash(!weapon.Silenced && !ThroughScope); // A silencer hides the flash as well.
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            _aim = Mathf.MoveTowards(_aim, player.IsAiming ? 1f : 0f, dt * 7f);
            _kick = Mathf.Lerp(_kick, 0f, 1f - Mathf.Exp(-16f * dt));
            // A new weapon comes up only after the old one has gone down.
            float switching = weapon.SwitchProgress;
            if (_shown != (int)weapon.Kind && switching < 0.5f)
            {
                Hold((int)weapon.Kind);
                ShowSilencer();
            }
            _open = Mathf.MoveTowards(_open, 0f, dt * 14f);
            Model.Cycle(Mathf.Max(weapon.Weapon.Magazine == 0 ? 1f : _open, 0f));
            Model.gameObject.SetActive(!ThroughScope);
            silencer.SetActive(weapon.Silenced && !ThroughScope && _shown == (int)weapon.Kind);
            _stride += player.PlanarSpeed * dt * 1.9f;

            float moving = Mathf.Clamp01(player.PlanarSpeed / 4f) * Mathf.Lerp(1f, 0.2f, _aim);
            var sway = new Vector3(Mathf.Sin(_stride) * 0.012f, -Mathf.Abs(Mathf.Cos(_stride)) * 0.01f, 0f) * moving;

            float wanted = 0f, weaponLength = Model.HipPosition.z + Model.Muzzle.z + 0.08f;
            if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, weaponLength,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                wanted = weaponLength - hit.distance;
            _retreat = Mathf.Lerp(_retreat, wanted, 1f - Mathf.Exp(-18f * dt));

            // Dips and tilts out of sight halfway through a reload, then returns.
            float reload = Mathf.Sin(weapon.Weapon.ReloadProgress * Mathf.PI);
            float sprint = player.IsSprinting ? 1f : 0f;
            float lowered = player.IsDown ? 0.5f : 0f;

            Vector3 target = Vector3.Lerp(Model.HipPosition, Model.AimPosition, Mathf.SmoothStep(0f, 1f, _aim)) + sway;
            target += new Vector3(0f, -0.16f * reload - 0.04f * sprint - lowered - 0.32f * Mathf.Sin(switching * Mathf.PI), -0.05f * _kick - _retreat);
            transform.localPosition = target;
            transform.localRotation = Quaternion.Slerp(transform.localRotation,
                Quaternion.Euler(-7f * _kick + 38f * reload + 30f * Mathf.Sin(switching * Mathf.PI) + 14f * sprint, -10f * sprint, 28f * reload),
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
