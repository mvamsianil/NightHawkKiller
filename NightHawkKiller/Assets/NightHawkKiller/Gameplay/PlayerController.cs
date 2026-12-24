using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputState))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private AimAssist aimAssist;
        [Header("Speeds, m/s")]
        [SerializeField] private float crouchSpeed = 2.2f;
        [SerializeField] private float walkSpeed = 4f;
        [SerializeField] private float sprintSpeed = 5.5f;
        [SerializeField] private float aimSpeedMultiplier = 0.65f;
        [SerializeField] private float acceleration = 35f;
        [Header("Body, m")]
        [SerializeField] private float standHeight = 1.8f;
        [SerializeField] private float crouchHeight = 1.1f;
        [SerializeField] private float eyeInset = 0.15f;
        [Header("View, degrees")]
        [SerializeField] private float hipFov = 65f;
        [SerializeField] private float maxPitch = 80f;
        [Tooltip("Too low to climb onto cover or to look over a wall.")]
        [SerializeField] private float jumpHeight = 0.6f;

        private const float Gravity = -20f;
        private const float GroundStick = -2f;

        private CharacterController _body;
        private PlayerInputState _input;
        private Vector3 _planar;
        private float _vertical;
        private float _yaw;
        private float _pitch;
        private Vector2 _recoil;

        private float _fall;

        /// <summary>While set, the player cannot move, look or shoot.</summary>
        public bool Frozen { get; set; }
        /// <summary>While set, the view sinks and tips over.</summary>
        public bool IsDown { get; set; }
        /// <summary>Field of view while aiming. The weapon in hand sets it.</summary>
        public float AimFov { get; set; } = 42f;
        public bool IsAiming { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public float PlanarSpeed { get; private set; }
        public bool IsGrounded => _body.isGrounded;
        public float Yaw => _yaw;
        public float Pitch => _pitch;

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputState>();
            _yaw = transform.eulerAngles.y;
            SetHeight(standHeight);
            view.fieldOfView = hipFov;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _fall = Mathf.MoveTowards(_fall, IsDown ? 1f : 0f, dt * (IsDown ? 1.6f : 10f));
            if (Frozen)
            {
                // Only movement: menu buttons travel through the same input and must keep working.
                _input.Move = _input.Look = Vector2.zero;
                _input.Sprint = _input.AimPressed = _input.CrouchPressed = _input.JumpPressed = false;
                IsAiming = false;
            }
            if (_input.AimPressed) IsAiming = !IsAiming;
            if (_input.CrouchPressed) ToggleCrouch();
            if (_input.JumpPressed) Jump();

            UpdateMovement(dt);
            UpdateView(dt);
        }

        public void AddRecoil(float pitchDegrees, float yawDegrees) =>
            _recoil += new Vector2(yawDegrees, pitchDegrees);

        public void StopAiming() => IsAiming = false;

        public void Teleport(Vector3 position, float yawDegrees)
        {
            _body.enabled = false;
            transform.position = position;
            _body.enabled = true;
            _yaw = yawDegrees;
            _pitch = 0f;
            _planar = Vector3.zero;
            _vertical = 0f;
            _recoil = Vector2.zero;
            ApplyRotation();
        }

        private void UpdateMovement(float dt)
        {
            Vector2 move = Vector2.ClampMagnitude(_input.Move, 1f);
            bool wantsSprint = _input.Sprint && move.y > 0f;
            if (wantsSprint)
            {
                // Sprinting always wins: it stands the player up and lowers the sights.
                if (IsCrouching && HasHeadroom()) IsCrouching = false;
                if (!IsCrouching) IsAiming = false;
            }
            IsSprinting = wantsSprint && !IsCrouching;

            float speed = IsCrouching ? crouchSpeed : IsSprinting ? sprintSpeed : walkSpeed;
            if (IsAiming) speed *= aimSpeedMultiplier;

            Vector3 target = Quaternion.Euler(0f, _yaw, 0f) * new Vector3(move.x, 0f, move.y) * speed;
            _planar = Vector3.MoveTowards(_planar, target, acceleration * dt);
            _vertical = _body.isGrounded && _vertical < 0f ? GroundStick : _vertical + Gravity * dt;

            Vector3 before = transform.position;
            _body.Move((_planar + Vector3.up * _vertical) * dt);
            Vector3 moved = transform.position - before;
            moved.y = 0f;
            PlanarSpeed = moved.magnitude / dt;

            SetHeight(Mathf.MoveTowards(_body.height, IsCrouching ? crouchHeight : standHeight, 5f * dt));
        }

        private void UpdateView(float dt)
        {
            Vector2 look = aimAssist != null ? aimAssist.Apply(_input.Look, view.transform, dt) : _input.Look;
            _yaw = Mathf.Repeat(_yaw + look.x, 360f);
            _pitch = Mathf.Clamp(_pitch - look.y, -maxPitch, maxPitch);
            _recoil = Vector2.Lerp(_recoil, Vector2.zero, 1f - Mathf.Exp(-9f * dt));
            ApplyRotation();
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, IsAiming ? AimFov : hipFov, 1f - Mathf.Exp(-14f * dt));
        }

        private void ApplyRotation()
        {
            transform.rotation = Quaternion.Euler(0f, _yaw + _recoil.x, 0f);
            view.transform.localRotation =
                Quaternion.Euler(Mathf.Clamp(_pitch - _recoil.y, -maxPitch, maxPitch) - 18f * _fall, 0f, 50f * _fall * _fall);
        }

        private void ToggleCrouch()
        {
            if (!IsCrouching) IsCrouching = true;
            else if (HasHeadroom()) IsCrouching = false;
        }

        /// <summary>Always leaves the player standing, whatever the tap before it did.</summary>
        private void Jump()
        {
            if (!_body.isGrounded || (IsCrouching || _body.height < standHeight) && !HasHeadroom()) return;
            IsCrouching = false;
            _vertical = Mathf.Sqrt(-2f * Gravity * jumpHeight);
        }

        private bool HasHeadroom()
        {
            float radius = _body.radius * 0.95f;
            Vector3 start = transform.position + Vector3.up * (_body.height - radius);
            return !Physics.SphereCast(start, radius, Vector3.up, out _, standHeight - _body.height,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void SetHeight(float height)
        {
            _body.height = height;
            _body.center = Vector3.up * (height * 0.5f);
            view.transform.localPosition = Vector3.up * Mathf.Lerp(height - eyeInset, 0.3f, _fall * _fall);
        }
    }
}
