using System.Collections.Generic;
using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace NightHawkKiller.UI
{
    /// <summary>Turns fingers into player input: floating stick on the left, camera on the right, buttons on top.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class TouchControls : MonoBehaviour
    {
        private const float StickZone = 0.42f;
        private const float FallbackDpi = 320f;
        private const float DoubleTapSeconds = 0.32f;

        [SerializeField] private PlayerInputState input;
        [SerializeField] private PlayerController player;
        [SerializeField] private WeaponController weapon;
        [SerializeField] private RectTransform stickBase;
        [SerializeField] private RectTransform stickKnob;
        [SerializeField] private TouchButton[] buttons;
        [Header("Camera degrees per inch of thumb travel")]
        [SerializeField] private float hipSensitivity = 85f;
        [SerializeField] private float aimSensitivity = 45f;

        private readonly TouchRouter _router = new TouchRouter();
        private readonly Dictionary<int, Vector2> _positions = new Dictionary<int, Vector2>(10);
        private readonly HashSet<int> _present = new HashSet<int>();
        private readonly List<int> _lost = new List<int>(10);

        private Vector2 _stickOrigin;
        private Vector2 _stickHome;
        private Vector2 _pendingLook;
        private bool _pendingFire, _pendingAim, _pendingReload, _pendingCrouch, _pendingSilencer, _pendingPause;
        private bool _pendingJump, _pendingSwitch, _pendingHeal, _pendingRestart, _pendingExit;
        private float _crouchTappedAt = float.NegativeInfinity;

        /// <summary>1 is the original camera speed.</summary>
        public float Sensitivity { get; set; } = 1f;
        /// <summary>The same while aiming with zoom.</summary>
        public float AimSensitivity { get; set; } = 1f;
        public TouchRouter Router => _router;
        private float StickRadius => stickBase.rect.width * 0.5f * stickBase.lossyScale.x;

        private void OnEnable() => EnhancedTouchSupport.Enable();

        private void OnDisable()
        {
            ReleaseAll();
            input.Clear();
            EnhancedTouchSupport.Disable();
        }

        private void Start() => _stickHome = stickBase.anchoredPosition;

        private void OnApplicationFocus(bool focused) { if (!focused) ReleaseAll(); }
        private void OnApplicationPause(bool paused) { if (paused) ReleaseAll(); }

        private void Update()
        {
            if (Touchscreen.current != null) ReadTouches();
            WriteInput();
            UpdateVisuals();
        }

        public void BeginTouch(int finger, Vector2 position)
        {
            TouchControl control = ControlAt(position);
            if (!_router.TryClaim(finger, control)) return;
            _positions[finger] = position;

            switch (control)
            {
                case TouchControl.Move:
                    _stickOrigin = position;
                    stickBase.position = position;
                    break;
                case TouchControl.Fire: _pendingFire = true; break;
                case TouchControl.Aim: _pendingAim = true; break;
                case TouchControl.Reload: _pendingReload = true; break;
                case TouchControl.Crouch: TapCrouch(); break;
                case TouchControl.Switch: _pendingSwitch = true; break;
                case TouchControl.Heal: _pendingHeal = true; break;
                case TouchControl.Restart: _pendingRestart = true; break;
                case TouchControl.Exit: _pendingExit = true; break;
                case TouchControl.Silencer: _pendingSilencer = true; break;
                case TouchControl.Pause: _pendingPause = true; break;
            }
        }

        /// <summary>One tap crouches or stands at once; a second tap right after it jumps instead.</summary>
        private void TapCrouch()
        {
            bool second = Time.unscaledTime - _crouchTappedAt <= DoubleTapSeconds;
            _crouchTappedAt = second ? float.NegativeInfinity : Time.unscaledTime;
            if (second) _pendingJump = true;
            else _pendingCrouch = true;
        }

        public void MoveTouch(int finger, Vector2 position)
        {
            TouchControl control = _router.OwnerOf(finger);
            if (control == TouchControl.None) return;
            Vector2 delta = position - _positions[finger];
            _positions[finger] = position;
            if (TurnsCamera(control)) _pendingLook += delta;
        }

        public void EndTouch(int finger)
        {
            if (_router.Release(finger) == TouchControl.Move) stickBase.anchoredPosition = _stickHome;
            _positions.Remove(finger);
        }

        public void ReleaseAll()
        {
            if (_router.IsHeld(TouchControl.Move)) stickBase.anchoredPosition = _stickHome;
            _router.ReleaseAll();
            _positions.Clear();
            ClearPending();
        }

        private void ClearPending()
        {
            _pendingLook = Vector2.zero;
            _pendingFire = _pendingAim = _pendingReload = _pendingCrouch = _pendingSilencer = _pendingPause = false;
            _pendingJump = _pendingSwitch = _pendingHeal = _pendingRestart = _pendingExit = false;
        }

        private void ReadTouches()
        {
            _present.Clear();
            var touches = Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                Touch touch = touches[i];
                int id = touch.touchId;
                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        _present.Add(id);
                        BeginTouch(id, touch.screenPosition);
                        break;
                    case TouchPhase.Moved:
                    case TouchPhase.Stationary:
                        _present.Add(id);
                        MoveTouch(id, touch.screenPosition);
                        break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        MoveTouch(id, touch.screenPosition);
                        EndTouch(id);
                        break;
                }
            }

            // If the system drops a touch without telling us, let go rather than leave it stuck.
            _lost.Clear();
            foreach (int id in _positions.Keys)
                if (!_present.Contains(id)) _lost.Add(id);
            for (int i = 0; i < _lost.Count; i++) EndTouch(_lost[i]);
        }

        private TouchControl ControlAt(Vector2 position)
        {
            for (int i = 0; i < buttons.Length; i++)
                if (buttons[i].isActiveAndEnabled && buttons[i].Contains(position)) return buttons[i].Control;
            return position.x < Screen.width * StickZone ? TouchControl.Move : TouchControl.Look;
        }

        private bool TurnsCamera(TouchControl control)
        {
            if (control == TouchControl.Look) return true;
            for (int i = 0; i < buttons.Length; i++)
                if (buttons[i].Control == control) return buttons[i].TurnsCamera;
            return false;
        }

        private void WriteInput()
        {
            input.Clear();

            if (_router.IsHeld(TouchControl.Move))
            {
                Vector2 offset = _positions[_router.FingerOn(TouchControl.Move)] - _stickOrigin;
                StickMath.Evaluate(offset.x, offset.y, StickRadius, out float x, out float y, out bool sprint);
                input.Move = new Vector2(x, y);
                input.Sprint = sprint;
            }

            float dpi = Screen.dpi > 0f ? Screen.dpi : FallbackDpi;
            input.Look = _pendingLook / dpi
                * (player.IsAiming ? AimSensitivity * aimSensitivity * player.AimFov / 48f : Sensitivity * hipSensitivity); // The stronger the zoom, the finer the aim.
            input.JumpPressed = _pendingJump;
            input.SwitchPressed = _pendingSwitch;
            input.HealPressed = _pendingHeal;
            input.RestartPressed = _pendingRestart;
            input.ExitPressed = _pendingExit;
            input.FirePressed = _pendingFire;
            input.FireHeld = _router.IsHeld(TouchControl.Fire);
            input.AimPressed = _pendingAim;
            input.ReloadPressed = _pendingReload;
            input.CrouchPressed = _pendingCrouch;
            input.SilencerPressed = _pendingSilencer;
            input.PausePressed = _pendingPause;

            ClearPending();

#if UNITY_EDITOR
            ReadKeyboardAndMouse();
#endif
        }

        private void UpdateVisuals()
        {
            Vector2 knob = Vector2.zero;
            if (_router.IsHeld(TouchControl.Move))
            {
                Vector2 offset = _positions[_router.FingerOn(TouchControl.Move)] - _stickOrigin;
                knob = Vector2.ClampMagnitude(offset, StickRadius) / stickBase.lossyScale.x;
            }
            stickKnob.anchoredPosition = knob;

            for (int i = 0; i < buttons.Length; i++)
            {
                TouchButton button = buttons[i];
                bool active = (button.Control == TouchControl.Aim && player.IsAiming)
                    || (button.Control == TouchControl.Crouch && player.IsCrouching)
                    || (button.Control == TouchControl.Silencer && weapon.Silenced);
                button.Show(_router.IsHeld(button.Control), active);
            }
        }

#if UNITY_EDITOR
        private void ReadKeyboardAndMouse()
        {
            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                var move = new Vector2(
                    (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0),
                    (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
                if (move != Vector2.zero) input.Move = move;
                input.Sprint |= keys.leftShiftKey.isPressed;
                input.ReloadPressed |= keys.rKey.wasPressedThisFrame;
                input.CrouchPressed |= keys.cKey.wasPressedThisFrame;
                input.SilencerPressed |= keys.nKey.wasPressedThisFrame;
                input.JumpPressed |= keys.spaceKey.wasPressedThisFrame;
                input.SwitchPressed |= keys.qKey.wasPressedThisFrame;
                input.HealPressed |= keys.hKey.wasPressedThisFrame;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                input.Look += mouse.delta.ReadValue() * 0.12f;
                input.FirePressed |= mouse.leftButton.wasPressedThisFrame;
                input.FireHeld |= mouse.leftButton.isPressed;
            }
        }
#endif
    }
}
