using System;

namespace NightHawkKiller.Core
{
    /// <summary>Turns a thumb offset into movement: dead zone, smooth ramp, and sprint at full forward push.</summary>
    public static class StickMath
    {
        public const float DeadZone = 0.12f;
        public const float SprintThreshold = 0.95f;
        private const float SprintForward = 0.6f;

        public static void Evaluate(float offsetX, float offsetY, float radius,
            out float x, out float y, out bool sprint)
        {
            x = y = 0f;
            sprint = false;
            if (radius <= 0f) return;

            float nx = offsetX / radius, ny = offsetY / radius;
            float raw = (float)Math.Sqrt(nx * nx + ny * ny);
            if (raw <= DeadZone) return;

            float magnitude = Math.Min((raw - DeadZone) / (SprintThreshold - DeadZone), 1f);
            x = nx / raw * magnitude;
            y = ny / raw * magnitude;
            sprint = raw >= SprintThreshold && ny / raw >= SprintForward;
        }
    }
}
