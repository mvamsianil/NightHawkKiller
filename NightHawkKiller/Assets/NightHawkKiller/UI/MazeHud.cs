using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.World;
using UnityEngine;
using UnityEngine.UI;

namespace NightHawkKiller.UI
{
    /// <summary>How clean the player is, ninjas left, and who has noticed the player and from where.</summary>
    [DefaultExecutionOrder(30)]
    public sealed class MazeHud : MonoBehaviour
    {
        private static readonly Color Noticed = new Color(1f, 0.85f, 0.25f);
        private static readonly Color Found = new Color(1f, 0.35f, 0.6f);
        private static readonly Color Hinted = new Color(0.55f, 0.85f, 1f);

        [SerializeField] private MazeGame game;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private WeaponController weapon;
        [SerializeField] private Transform view;
        [SerializeField] private Text objective;
        [SerializeField] private Text message;
        [SerializeField] private Text mazeId;
        [SerializeField] private Text cleanText;
        [SerializeField] private Image cleanFill;
        [SerializeField] private Image vignette;
        [Tooltip("One for damage, one for hints, then one for each ninja")]
        [SerializeField] private Image[] arcs;
        [SerializeField] private Text sneakyPop;
        [SerializeField] private Text healLabel;
        [SerializeField] private CanvasGroup healButton;
        [SerializeField] private Text notice;

        private bool _wasNear;
        private int _shownHealth = -1;
        private float _hurt;
        private Vector3 _hurtFrom;
        private float _hint;
        private Ninja _hinted;
        private float _sneaky;
        private float _noticeFor;
        private int _shownKits = -1;

        private void OnEnable()
        {
            game.Changed += Show;
            game.Squad.Hint += OnHint;
            health.Hurt += OnHurt;
            weapon.SneakyPop += OnSneakyPop;
            game.PickedUp += OnPickedUp;
            game.Healed += OnHealed;
            if (game.Plan != null) Show();
        }

        private void OnDisable()
        {
            game.Changed -= Show;
            game.Squad.Hint -= OnHint;
            health.Hurt -= OnHurt;
            weapon.SneakyPop -= OnSneakyPop;
            game.PickedUp -= OnPickedUp;
            game.Healed -= OnHealed;
            _noticeFor = 0f;
        }

        private void OnSneakyPop() => _sneaky = 1.6f;
        private void OnHealed() => Notify("ALL CLEAN!");

        private void OnPickedUp(PickupField.Item item) => Notify(item.Kind switch
        {
            PickupKind.Weapon => weapon.DefinitionOf(item.Weapon).DisplayName.ToUpperInvariant() + "!",
            PickupKind.Ammo => "COLOR BALLS FOR EVERY TOY!",
            _ => "A TOWEL! TAP IT TO WIPE OFF PAINT"
        });

        private void Notify(string text)
        {
            notice.text = text;
            _noticeFor = 3f;
        }

        private void OnHint(Ninja ninja) { _hinted = ninja; _hint = 1f; }
        private void OnHurt(Vector3 from) { _hurtFrom = from; _hurt = 1f; }

        private void Update()
        {
            if (game.Plan == null || game.Maze == null) return;
            float dt = Time.deltaTime;
            if (game.NearExit != _wasNear) Show();

            int shown = Mathf.CeilToInt(health.Health);
            if (shown != _shownHealth)
            {
                _shownHealth = shown;
                cleanFill.fillAmount = health.Health / PlayerHealth.Max;
                cleanFill.color = shown > 50 ? Palette.Green : shown > 25 ? Palette.Orange : Palette.Pink;
                cleanText.text = shown >= PlayerHealth.Max ? "ALL CLEAN" : "CLEAN " + shown + "%";
            }

            _hurt = Mathf.MoveTowards(_hurt, 0f, dt * 0.9f);
            _hint = Mathf.MoveTowards(_hint, 0f, dt * 0.4f);
            _sneaky = Mathf.MoveTowards(_sneaky, 0f, dt);
            // A weapon lying ahead shows its name until something newer needs the line.
            _noticeFor -= dt;
            PickupField.Item near = game.Pickups.Nearest;
            if (_noticeFor <= 0f && near != null)
            {
                WeaponDefinition found = weapon.DefinitionOf(near.Weapon);
                notice.text = found.DisplayName.ToUpperInvariant() + "   " + found.Balls + " BALLS\nWALK OVER IT TO TAKE IT";
            }
            notice.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_noticeFor > 0f ? _noticeFor * 2f : near != null ? 1f : 0f));
            if (game.Medkits != _shownKits)
            {
                _shownKits = game.Medkits;
                healLabel.text = "TOWEL\n×" + _shownKits;
                healButton.alpha = _shownKits > 0 ? 1f : 0.35f;
            }
            sneakyPop.color = new Color(1f, 0.85f, 0.25f, Mathf.Clamp01(_sneaky * 2f));
            // Paint runs in from the edges, in the colour of the ball, and fades.
            Color edge = health.HitColor;
            edge.a = Mathf.Max(shown <= 25 && !health.IsProtected ? 0.6f : 0f, _hurt * 0.9f);
            vignette.color = edge;

            bool playing = game.Flow.IsPlaying;
            for (int i = 0; i < arcs.Length - 2; i++)
            {
                if (i >= game.Squad.Ninjas.Count)
                {
                    arcs[i + 2].enabled = false; // This mission has fewer ninjas than the hardest.
                    continue;
                }
                Ninja ninja = game.Squad.Ninjas[i];
                float alpha = 0f;
                Color color = Noticed;
                if (playing && ninja.IsAlive)
                {
                    NinjaBrain brain = ninja.Brain;
                    if (brain.Engaged)
                    {
                        color = Found;
                        alpha = brain.Phase == AttackPhase.Windup ? 0.6f + 0.4f * Mathf.Sin(Time.time * 30f) : ninja.SeesPlayer ? 0.75f : 0.35f;
                    }
                    else if (ninja.SeesPlayer && brain.Awareness > 0.03f) alpha = 0.25f + 0.6f * brain.Awareness;
                }
                float size = ninja.IsAlive && ninja.Brain.Phase == AttackPhase.Windup ? 1.12f : 1f;
                Arc(arcs[i + 2], ninja.transform.position, color, alpha, size);
            }
            Arc(arcs[0], _hurtFrom, Found, _hurt, 1.25f);
            Arc(arcs[1], _hinted != null ? _hinted.transform.position : Vector3.zero, Hinted, _hinted != null && _hinted.IsAlive ? _hint : 0f, 1.4f);
        }

        /// <summary>Points from the crosshair towards something in the world: up is straight ahead.</summary>
        private void Arc(Image arc, Vector3 at, Color color, float alpha, float size)
        {
            arc.enabled = alpha > 0.01f;
            if (!arc.enabled) return;
            Vector3 to = at - view.position;
            float angle = Vector3.SignedAngle(new Vector3(view.forward.x, 0f, view.forward.z), new Vector3(to.x, 0f, to.z), Vector3.up);
            arc.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angle);
            arc.rectTransform.localScale = Vector3.one * size;
            color.a = alpha;
            arc.color = color;
        }

        private void Show()
        {
            _wasNear = game.NearExit;
            MissionFlow flow = game.Flow;
            objective.text = "NINJAS TAGGED " + flow.Defeated + "/" + flow.Total;
            message.text = flow.State == MissionState.ExitActive ? "THE RAINBOW IS AWAKE! RUN TO THE PURPLE RING"
                : _wasNear && flow.State == MissionState.Hunting ? "THE RAINBOW SLEEPS: " + flow.Remaining + " NINJAS TO GO" : "";
            mazeId.text = "MISSION " + game.Level + "\n" + game.Plan.Difficulty.ToString().ToUpperInvariant() + "  ·  " + game.Scenery.Title.ToUpperInvariant();
        }
    }
}
