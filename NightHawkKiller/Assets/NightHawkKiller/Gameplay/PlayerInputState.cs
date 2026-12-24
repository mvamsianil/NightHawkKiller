using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>What the player wants to do this frame, whichever device it came from.</summary>
    public sealed class PlayerInputState : MonoBehaviour
    {
        public Vector2 Move { get; set; }
        public bool Sprint { get; set; }
        /// <summary>Camera turn in degrees: x is right, y is up.</summary>
        public Vector2 Look { get; set; }
        public bool FireHeld { get; set; }
        public bool FirePressed { get; set; }
        public bool AimPressed { get; set; }
        public bool ReloadPressed { get; set; }
        public bool CrouchPressed { get; set; }
        public bool SilencerPressed { get; set; }
        public bool PausePressed { get; set; }
        public bool JumpPressed { get; set; }
        public bool SwitchPressed { get; set; }
        public bool HealPressed { get; set; }
        public bool RestartPressed { get; set; }
        public bool ExitPressed { get; set; }

        public void Clear()
        {
            Move = Look = Vector2.zero;
            Sprint = FireHeld = FirePressed = AimPressed = ReloadPressed = CrouchPressed = SilencerPressed = PausePressed = false;
            JumpPressed = SwitchPressed = HealPressed = RestartPressed = ExitPressed = false;
        }
    }
}
