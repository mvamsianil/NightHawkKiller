using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>Poses the ninja's joints from what it is doing. Limbs hang down at rest; negative X swings them forward.</summary>
    public sealed class NinjaRig : MonoBehaviour
    {
        [SerializeField] private Transform pivot;
        [SerializeField] private Transform hips, spine, head;
        [SerializeField] private Transform armL, foreL, armR, foreR;
        [SerializeField] private Transform legL, shinL, legR, shinR;
        [SerializeField] private GameObject knife;
        [SerializeField] private Renderer skin;

        private float _hipHeight;
        private float _stride;
        private float _speed;
        private float _crouch;
        private float _guard;
        private float _flinch;
        private float _down;
        private float _clock;

        private void Awake() => _hipHeight = hips.localPosition.y;

        public void Dress(Material material, NinjaKind kind, float offset)
        {
            skin.sharedMaterial = material;
            knife.SetActive(kind != NinjaKind.Scout); // Scouts keep their hands free for throwing.
            knife.transform.localScale = Vector3.one * (kind == NinjaKind.Elite ? 1.5f : 1f);
            _down = _flinch = _speed = _guard = _crouch = 0f;
            _clock = offset;
            pivot.localScale = Vector3.one;
            pivot.localRotation = Quaternion.identity;
        }

        /// <summary>Stands at ease, for the menu.</summary>
        public void Stand(float dt)
        {
            _clock += dt;
            float breathe = Mathf.Sin(_clock * 1.6f), shift = Mathf.Sin(_clock * 0.5f);
            hips.localPosition = new Vector3(0.015f * shift, _hipHeight - 0.012f, 0f);
            hips.localRotation = Quaternion.Euler(0f, 4f * shift, 0f);
            spine.localRotation = Quaternion.Euler(1.5f * breathe, 0f, 0f);
            head.localRotation = Quaternion.Euler(-1.5f * breathe, 14f * Mathf.Sin(_clock * 0.37f), 0f);
            Bend(armL, 6f + 2f * breathe, 9f); Bend(armR, -14f + 2f * breathe, -9f);
            Bend(foreL, -14f); Bend(foreR, -38f);
            Bend(legL, -5f, 4f); Bend(legR, 3f, -4f);
            Bend(shinL, 7f); Bend(shinR, 2f);
        }

        public void Flinch() => _flinch = 1f;

        /// <summary>Falls, then dissolves. Returns true once nothing is left.</summary>
        public bool Collapse(float dt)
        {
            _down += dt;
            float fall = Mathf.Clamp01(_down / 0.45f);
            pivot.localRotation = Quaternion.Euler(-86f * fall * fall, 0f, 0f);
            pivot.localScale = Vector3.one * Mathf.Clamp01(1f - (_down - 0.55f) / 0.45f);
            Bend(armL, -60f * fall); Bend(armR, -40f * fall);
            Bend(legL, -25f * fall); Bend(shinL, 45f * fall);
            return _down >= 1f;
        }

        public void Pose(float dt, float speed, bool hiding, NinjaBrain brain)
        {
            float blend = 1f - Mathf.Exp(-12f * dt);
            _clock += dt;
            _speed = Mathf.Lerp(_speed, speed, blend);
            _stride += _speed * dt * 2.1f;
            _crouch = Mathf.Lerp(_crouch, hiding ? 1f : brain.State == NinjaState.Suspicious ? 0.35f : 0f, blend * 0.5f);
            _guard = Mathf.Lerp(_guard, brain.Engaged ? 1f : 0f, blend);
            _flinch = Mathf.MoveTowards(_flinch, 0f, dt * 5f);

            float run = Mathf.Clamp01(_speed / 4.5f), swing = Mathf.Sin(_stride) * Mathf.Lerp(0f, 48f, run);
            float breathe = Mathf.Sin(_clock * 1.8f) * 1.5f;

            hips.localPosition = new Vector3(0f, _hipHeight - 0.3f * _crouch - 0.05f * run + Mathf.Abs(Mathf.Cos(_stride)) * 0.05f * run, 0f);
            Bend(legL, -swing - 55f * _crouch);
            Bend(legR, swing - 55f * _crouch);
            Bend(shinL, Mathf.Max(0f, Mathf.Cos(_stride)) * 70f * run + 90f * _crouch);
            Bend(shinR, Mathf.Max(0f, -Mathf.Cos(_stride)) * 70f * run + 90f * _crouch);

            float lean = 16f * run + 24f * _crouch + 8f * _guard + breathe - 22f * _flinch, twist = 0f;
            // Running with the arms trailing, or a raised guard when it has found the player.
            float leftArm = Mathf.Lerp(swing * 0.7f + 30f * run, -50f, _guard * (1f - run * 0.5f));
            float rightArm = Mathf.Lerp(-swing * 0.7f + 30f * run, -35f, _guard * (1f - run * 0.5f));
            float leftElbow = Mathf.Lerp(-20f, -75f, _guard), rightElbow = Mathf.Lerp(-20f, -70f, _guard);

            if (brain.Phase != AttackPhase.None)
            {
                float t = Mathf.Clamp01(brain.PhaseProgress);
                bool low = brain.Attack.Kind == AttackKind.Dash;
                float raised = brain.Phase == AttackPhase.Windup ? Mathf.SmoothStep(0f, 1f, t * 1.6f) : 0f;
                float struck = brain.Phase == AttackPhase.Active ? 1f : brain.Phase == AttackPhase.Recover ? 1f - Mathf.SmoothStep(0f, 1f, t) : 0f;
                rightArm = Mathf.Lerp(rightArm, low ? 55f : -165f, raised);
                rightArm = Mathf.Lerp(rightArm, low ? -85f : -30f, struck);
                rightElbow = Mathf.Lerp(rightElbow, -30f, raised);
                rightElbow = Mathf.Lerp(rightElbow, -5f, struck);
                twist = 35f * raised - 40f * struck;
                lean += (low ? 30f : -8f) * raised + 28f * struck;
            }

            spine.localRotation = Quaternion.Euler(lean, twist, 0f);
            head.localRotation = Quaternion.Euler(-lean * 0.7f, -twist * 0.8f, 0f);
            Bend(armL, leftArm, 8f);
            Bend(armR, rightArm, -8f);
            Bend(foreL, leftElbow);
            Bend(foreR, rightElbow);
        }

        private static void Bend(Transform joint, float degrees, float spread = 0f) =>
            joint.localRotation = Quaternion.Euler(degrees, 0f, -spread);
    }
}
