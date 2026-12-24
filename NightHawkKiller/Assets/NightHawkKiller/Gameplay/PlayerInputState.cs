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
        public bool NextMazePressed { get; set; }
        public bool RestartPressed { get; set; }

        public void Clear()
        {
            Move = Look = Vector2.zero;
            Sprint = FireHeld = FirePressed = AimPressed = ReloadPressed = CrouchPressed = NextMazePressed = RestartPressed = false;
        }
    }
}
