using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>Slows the camera near a visible target and adds a slight pull. Never works through walls.</summary>
    public sealed class AimAssist : MonoBehaviour
    {
        [SerializeField] private float coneDegrees = 4f;
        [SerializeField] private float maxDistance = 30f;
        [SerializeField, Range(0f, 1f)] private float slowdown = 0.45f;
        [SerializeField] private float pullDegreesPerSecond = 5f;

        public Vector2 Apply(Vector2 look, Transform view, float deltaTime)
        {
            if (!isActiveAndEnabled || look == Vector2.zero) return look;

            AimTarget best = null;
            float bestAngle = coneDegrees;
            Vector3 origin = view.position;
            for (int i = 0; i < AimTarget.All.Count; i++)
            {
                AimTarget candidate = AimTarget.All[i];
                if (!candidate.IsValid) continue;
                Vector3 to = candidate.Point - origin;
                if (to.sqrMagnitude > maxDistance * maxDistance) continue;
                float angle = Vector3.Angle(view.forward, to);
                if (angle >= bestAngle || !CanSee(origin, candidate)) continue;
                bestAngle = angle;
                best = candidate;
            }
            if (best == null) return look;

            float strength = 1f - bestAngle / coneDegrees;
            Vector3 local = view.InverseTransformPoint(best.Point);
            var offset = new Vector2(
                Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg,
                Mathf.Atan2(local.y, local.z) * Mathf.Rad2Deg);
            Vector2 pull = Vector2.ClampMagnitude(offset, pullDegreesPerSecond * strength * deltaTime);
            return look * (1f - slowdown * strength) + pull;
        }

        private static bool CanSee(Vector3 origin, AimTarget target)
        {
            if (!Physics.Linecast(origin, target.Point, out RaycastHit hit,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            return hit.transform.IsChildOf(target.transform);
        }
    }
}
