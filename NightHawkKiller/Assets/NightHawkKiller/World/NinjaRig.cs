using NightHawkKiller.Core;
using UnityEngine;

namespace NightHawkKiller.World
{
    /// <summary>
    /// Moves the cartoon ninja: bouncy steps, hops of surprise, throws, and a happy spin and wave when tagged.
    /// Limbs hang down at rest; negative X swings them forward.
    /// </summary>
    public sealed class NinjaRig : MonoBehaviour
    {
        /// <summary>The rows of the picture with faces, from the top.</summary>
        private enum Mood { Happy, Surprised, Sneaky, Dizzy, Blink }

        private const float SpinSeconds = 0.45f, WaveSeconds = 1.02f, GoneSeconds = 1.25f;

        [SerializeField] private Transform pivot;
        [SerializeField] private Transform hips, spine, chest, neck, head;
        [SerializeField] private Transform armL, foreL, armR, foreR;
        [SerializeField] private Transform legL, shinL, footL, legR, shinR, footR;
        [SerializeField] private Transform tailL, tailR;
        [Tooltip("The two fingers of the peace sign")]
        [SerializeField] private Transform peaceR;
        [Tooltip("A speech bubble with a heart")]
        [SerializeField] private Transform bubble;
        [Tooltip("The colour ball in the right hand")]
        [SerializeField] private Renderer ball;
        [SerializeField] private SkinnedMeshRenderer skin;

        private static readonly int BaseMapArea = Shader.PropertyToID("_BaseMap_ST"), BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PaintColor = Shader.PropertyToID("_PaintColor"), PaintAmount = Shader.PropertyToID("_Paint");

        private MaterialPropertyBlock _block;
        private NinjaKind _kind;
        private Mood _mood;
        private Color _paintColor = Color.magenta;
        private float _paint, _paintWanted;
        private float _size;
        private float _hipHeight;
        private float _stride, _speed, _crouch, _guard, _flinch, _hop, _tagged, _clock;

        private void Awake() => _hipHeight = hips.localPosition.y;

        /// <summary>The colour of the ball it will throw next.</summary>
        public Color BallColor { get; private set; }

        public void Dress(Mesh body, NinjaKind kind, float offset)
        {
            skin.sharedMesh = body;
            _kind = kind;
            _size = kind == NinjaKind.Elite ? 1.16f : 1f;
            _tagged = _flinch = _speed = _guard = _crouch = _hop = _paint = _paintWanted = 0f;
            _clock = offset;
            pivot.localScale = Vector3.one * _size;
            pivot.localPosition = Vector3.zero;
            pivot.localRotation = Quaternion.identity;
            ball.gameObject.SetActive(false);
            Peace(0f);
            Show(Mood.Happy, true);
        }

        /// <summary>Who looks at it, if not the player. The heart turns towards them.</summary>
        public Camera Viewer { get; set; }

        /// <summary>The colour of the paint on it.</summary>
        public Color PaintOn => _paintColor;

        /// <summary>Paint on the clothes, from none at 0 to all over at 1.</summary>
        public void Splash(Color color, float amount)
        {
            _paintColor = color;
            _paintWanted = Mathf.Max(_paintWanted, amount);
            _flinch = 1f;
        }

        /// <summary>A hop with wide eyes, on seeing the player.</summary>
        public void Surprise() => _hop = 1f;

        /// <summary>Picks up a ball of the next colour.</summary>
        public void TakeBall(Color color)
        {
            BallColor = color;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, color);
            ball.SetPropertyBlock(block);
        }

        /// <summary>Stands and looks around happily, for the menu.</summary>
        public void Stand(float dt)
        {
            _clock += dt;
            float beat = Mathf.Sin(_clock * 2.4f), shift = Mathf.Sin(_clock * 0.9f);
            // Now and then a peace sign.
            float wave = Mathf.SmoothStep(0f, 1f, Mathf.Sin(_clock * 0.7f) * 3f - 1.6f);
            hips.localPosition = new Vector3(0.02f * shift, _hipHeight - 0.012f + 0.012f * beat, 0f);
            hips.localRotation = Quaternion.Euler(0f, 6f * shift, 3f * shift);
            Squash(0.018f * beat);
            Lean(2f * beat, 0f, 12f * Mathf.Sin(_clock * 0.55f), 7f * shift);
            Bend(armL, 6f * beat, 26f + 4f * beat);
            Bend(foreL, -24f);
            Bend(armR, 6f * beat * (1f - wave), -26f);
            Bend(foreR, -24f * (1f - wave));
            Peace(wave);
            Bend(legL, 0f, 6f); Bend(legR, 0f, -6f);
            Bend(shinL, 0f); Bend(shinR, 0f);
            Bend(footL, 0f, -6f); Bend(footR, 0f, 6f);
            Tails(0f);
            Show(Blinking ? Mood.Blink : Mood.Happy, false);
            Dry(dt);
        }

        /// <summary>Spins, covered in paint, then waves goodbye. Returns true once it is gone.</summary>
        public bool Farewell(float dt)
        {
            _tagged += dt;
            _clock += dt;
            _paintWanted = 1f;
            Dry(dt);
            ball.gameObject.SetActive(false);
            float spin = Mathf.Clamp01(_tagged / SpinSeconds), jump = Mathf.Sin(spin * Mathf.PI);
            pivot.localPosition = Vector3.up * (0.42f * jump);
            pivot.localRotation = Quaternion.Euler(0f, 720f * Mathf.SmoothStep(0f, 1f, spin), 0f);
            float land = Mathf.Clamp01((_tagged - SpinSeconds) / 0.18f);
            Squash(0.12f * jump - 0.16f * Mathf.Sin(land * Mathf.PI));

            float waving = Mathf.Clamp01((_tagged - SpinSeconds) / 0.14f);
            hips.localPosition = Vector3.up * _hipHeight;
            Lean(0f, 0f, 0f, 10f * waving * Mathf.Sin(_tagged * 16f));
            Bend(armL, 0f, Mathf.Lerp(95f, 30f, waving));
            Bend(armR, 0f, -95f);
            Bend(foreL, 0f); Bend(foreR, 0f);
            Peace(waving);
            Bend(legL, 0f, 14f * jump); Bend(legR, 0f, -14f * jump);
            Bend(shinL, 0f); Bend(shinR, 0f); Bend(footL, 0f); Bend(footR, 0f);
            Tails(1f - waving);
            Show(waving > 0f ? Mood.Blink : Mood.Dizzy, false);

            // Swells a little, then pops away.
            float leave = Mathf.Clamp01((_tagged - WaveSeconds) / (GoneSeconds - WaveSeconds));
            if (leave > 0f) pivot.localScale *= leave < 0.4f ? 1f + 0.35f * leave : Mathf.Max(0f, 1.14f * (1f - (leave - 0.4f) / 0.6f));
            return _tagged >= GoneSeconds;
        }

        public void Pose(float dt, float speed, bool hiding, NinjaBrain brain)
        {
            float blend = 1f - Mathf.Exp(-12f * dt);
            _clock += dt;
            _speed = Mathf.Lerp(_speed, speed, blend);
            _stride += _speed * dt * 2.9f; // Short legs take many steps.
            _crouch = Mathf.Lerp(_crouch, hiding ? 1f : brain.State == NinjaState.Suspicious ? 0.3f : 0f, blend * 0.5f);
            _guard = Mathf.Lerp(_guard, brain.Engaged ? 1f : 0f, blend);
            _flinch = Mathf.MoveTowards(_flinch, 0f, dt * 3.5f);
            _hop = Mathf.MoveTowards(_hop, 0f, dt * 2.4f);
            Dry(dt);

            float run = Mathf.Clamp01(_speed / 4.2f), step = Mathf.Abs(Mathf.Sin(_stride)), swing = Mathf.Sin(_stride) * 62f * run;
            float breathe = Mathf.Sin(_clock * 3f), jump = Mathf.Sin(_hop * Mathf.PI);

            // A bouncing ball more than a man: up on every step, flat on every landing.
            pivot.localPosition = Vector3.up * (0.09f * step * run + 0.34f * jump);
            Squash(0.02f * breathe * (1f - run) + (step - 0.5f) * 0.12f * run + 0.14f * jump - 0.16f * _flinch - 0.1f * _crouch);
            hips.localPosition = new Vector3(0f, _hipHeight - 0.13f * _crouch, 0f);
            hips.localRotation = Quaternion.Euler(0f, 0f, 7f * Mathf.Cos(_stride) * run);
            Bend(legL, -swing - 60f * _crouch, 5f);
            Bend(legR, swing - 60f * _crouch, -5f);
            Bend(shinL, Mathf.Max(0f, Mathf.Cos(_stride)) * 55f * run + 80f * _crouch);
            Bend(shinR, Mathf.Max(0f, -Mathf.Cos(_stride)) * 55f * run + 80f * _crouch);
            float flat = Mathf.Lerp(1f, 0.35f, run);
            Bend(footL, -flat * (Pitch(legL) + Pitch(shinL)));
            Bend(footR, -flat * (Pitch(legR) + Pitch(shinR)));

            float lean = 14f * run + 12f * _crouch - 18f * _flinch, twist = 0f;
            float leftArm = Mathf.Lerp(swing * 0.8f, -40f, _guard), rightArm = Mathf.Lerp(-swing * 0.8f, -30f, _guard);
            float leftOut = Mathf.Lerp(24f + 6f * breathe, 34f, _guard) + 60f * Mathf.Max(jump, _flinch), rightOut = leftOut;
            float leftElbow = Mathf.Lerp(-30f, -60f, _guard), rightElbow = leftElbow;

            bool throwing = brain.Phase != AttackPhase.None;
            if (throwing)
            {
                float t = Mathf.Clamp01(brain.PhaseProgress);
                float raised = brain.Phase == AttackPhase.Windup ? Mathf.SmoothStep(0f, 1f, t * 1.6f) : 0f;
                float thrown = brain.Phase == AttackPhase.Active ? 1f : brain.Phase == AttackPhase.Recover ? 1f - Mathf.SmoothStep(0f, 1f, t) : 0f;
                // Up beside the big head, and forward.
                rightArm = Mathf.Lerp(Mathf.Lerp(rightArm, -20f, raised), -85f, thrown);
                rightElbow = Mathf.Lerp(Mathf.Lerp(rightElbow, -20f, raised), 0f, thrown);
                rightOut = Mathf.Lerp(Mathf.Lerp(rightOut, 125f, raised), 8f, thrown);
                leftArm = Mathf.Lerp(leftArm, -80f, raised);
                twist = 28f * raised - 30f * thrown;
                lean += -14f * raised + 22f * thrown;
                // The ball grows while it winds up, so everyone can see what is coming.
                ball.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, raised);
            }
            ball.gameObject.SetActive(brain.Phase == AttackPhase.Windup);

            Lean(lean, twist, 0f, brain.State == NinjaState.Suspicious ? 16f : 5f * Mathf.Sin(_stride) * run);
            Bend(armL, leftArm, leftOut);
            Bend(armR, rightArm, -rightOut);
            Bend(foreL, leftElbow);
            Bend(foreR, rightElbow);
            Tails(run);

            Show(_flinch > 0.15f || _hop > 0.1f || brain.State == NinjaState.Suspicious ? Mood.Surprised
                : brain.Engaged || hiding ? Mood.Sneaky : Blinking ? Mood.Blink : Mood.Happy, false);
        }

        private bool Blinking => _clock * 0.37f % 1f < 0.045f;

        private void Squash(float stretch) =>
            pivot.localScale = new Vector3(1f - stretch * 0.5f, 1f + stretch, 1f - stretch * 0.5f) * _size;

        /// <summary>Spreads the bend over the back and neck. The face stays towards the target.</summary>
        private void Lean(float forward, float twist, float look, float tilt)
        {
            spine.localRotation = Quaternion.Euler(forward * 0.5f, twist * 0.45f, 0f);
            chest.localRotation = Quaternion.Euler(forward * 0.5f, twist * 0.55f, 0f);
            neck.localRotation = Quaternion.Euler(-forward * 0.35f, -twist * 0.4f + look * 0.4f, 0f);
            head.localRotation = Quaternion.Euler(-forward * 0.45f, -twist * 0.5f + look * 0.6f, tilt);
        }

        /// <summary>Raises the right hand beside the face with two fingers up, from not at all at 0. A heart pops up with it.</summary>
        private void Peace(float amount)
        {
            peaceR.localScale = Vector3.one * Mathf.Max(0.01f, amount);
            bool shown = amount > 0.5f;
            if (bubble.gameObject.activeSelf != shown) bubble.gameObject.SetActive(shown);
            if (amount <= 0f) return;
            float sway = 6f * Mathf.Sin(_clock * 7f);
            armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(0f, 0f, 62f) * Quaternion.Euler(-24f, 0f, 0f), amount);
            foreR.localRotation = Quaternion.Slerp(foreR.localRotation, Quaternion.Euler(0f, 0f, 98f + sway), amount);
            if (!shown) return;
            Camera eye = Viewer != null ? Viewer : Camera.main;
            if (eye == null) return;
            // Always beside the head as the player sees it.
            float grown = Mathf.Clamp01(amount * 2f - 1f);
            bubble.rotation = eye.transform.rotation;
            bubble.position = transform.position + (Vector3.up * (1.78f + 0.02f * Mathf.Sin(_clock * 4f)) + eye.transform.right * 0.52f) * _size;
            bubble.localScale = Vector3.one * (0.34f * _size * grown * (2.2f - 1.2f * grown));
        }

        /// <summary>The ends of the headband hang from the knot at the side, and stream behind at a run.</summary>
        private void Tails(float wind)
        {
            float flap = Mathf.Sin(_clock * (4f + 12f * wind)), back = 14f + 46f * wind + (4f + 9f * wind) * flap;
            tailL.localRotation = Quaternion.Euler(0f, 0f, -72f + 26f * wind - 5f * flap) * Quaternion.Euler(back, 0f, 0f);
            tailR.localRotation = Quaternion.Euler(0f, 0f, -26f - 4f * Mathf.Sin(_clock * 5f + 1f)) * Quaternion.Euler(back + 8f, 0f, 0f);
        }

        private void Dry(float dt)
        {
            if (Mathf.Approximately(_paint, _paintWanted)) return;
            _paint = Mathf.MoveTowards(_paint, _paintWanted, dt * 5f);
            Show(_mood, true);
        }

        private void Show(Mood mood, bool always)
        {
            if (mood == _mood && !always) return;
            _mood = mood;
            _block ??= new MaterialPropertyBlock();
            _block.Clear();
            _block.SetColor(PaintColor, _paintColor);
            _block.SetFloat(PaintAmount, _paint);
            skin.SetPropertyBlock(_block, 0);
            _block.SetFloat(PaintAmount, _paint * 0.55f); // The eyes stay visible under the paint.
            _block.SetVector(BaseMapArea, new Vector4(0.25f, 0.2f, 0.25f * (int)_kind, 0.8f - 0.2f * (int)mood));
            skin.SetPropertyBlock(_block, 1);
        }

        private static float Pitch(Transform joint) => Mathf.DeltaAngle(0f, joint.localEulerAngles.x);

        private static void Bend(Transform joint, float degrees, float spread = 0f) =>
            joint.localRotation = Quaternion.Euler(0f, 0f, -spread) * Quaternion.Euler(degrees, 0f, 0f);
    }
}
