using NightHawkKiller.Core;
using NightHawkKiller.Gameplay;
using NightHawkKiller.World;
using UnityEngine;
using UnityEngine.UI;

namespace NightHawkKiller.UI
{
    /// <summary>Health, lives, ninjas left, and who has noticed the player and from where.</summary>
    [DefaultExecutionOrder(30)]
    public sealed class MazeHud : MonoBehaviour
    {
        private static readonly Color Noticed = new Color(0.96f, 0.86f, 0.55f);
        private static readonly Color Found = new Color(0.95f, 0.25f, 0.16f);
        private static readonly Color Hinted = new Color(0.55f, 0.85f, 1f);

        [SerializeField] private MazeGame game;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private WeaponController weapon;
        [SerializeField] private Transform view;
        [SerializeField] private Text objective;
        [SerializeField] private Text message;
        [SerializeField] private Text mazeId;
        [SerializeField] private Text healthText;
        [SerializeField] private Image healthFill;
        [SerializeField] private Image[] lives;
        [SerializeField] private Image vignette;
        [Tooltip("One per ninja, then one for damage and one for hints")]
        [SerializeField] private Image[] arcs;
        [SerializeField] private Text silentKill;
        [SerializeField] private Text healLabel;
        [SerializeField] private CanvasGroup healButton;
        [SerializeField] private Text notice;

        private bool _wasNear;
        private int _shownHealth = -1;
        private float _hurt;
        private Vector3 _hurtFrom;
        private float _hint;
        private Ninja _hinted;
        private float _silent;
        private float _noticeFor;
        private int _shownKits = -1;

        private void OnEnable()
        {
            game.Changed += Show;
            game.Squad.Hint += OnHint;
            health.Hurt += OnHurt;
            weapon.SilentKill += OnSilentKill;
            game.PickedUp += OnPickedUp;
            game.Healed += OnHealed;
            if (game.Plan != null) Show();
        }

        private void OnDisable()
        {
            game.Changed -= Show;
            game.Squad.Hint -= OnHint;
            health.Hurt -= OnHurt;
            weapon.SilentKill -= OnSilentKill;
            game.PickedUp -= OnPickedUp;
            game.Healed -= OnHealed;
            _noticeFor = 0f;
        }

        private void OnSilentKill() => _silent = 1.6f;
        private void OnHealed() => Notify("HEALTH BACK TO 100%");

        private void OnPickedUp(PickupField.Item item) => Notify(item.Kind switch
        {
            PickupKind.Weapon => weapon.DefinitionOf(item.Weapon).DisplayName.ToUpperInvariant() + " PICKED UP",
            PickupKind.Ammo => "AMMUNITION FOR EVERY WEAPON",
            _ => "MEDICAL KIT IN YOUR BAG: TAP HEAL WHEN YOU NEED IT"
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
                healthText.text = shown.ToString();
                healthFill.fillAmount = health.Health / PlayerHealth.Max;
                healthFill.color = shown <= 25 ? Found : new Color(0.96f, 0.93f, 0.86f);
            }

            _hurt = Mathf.MoveTowards(_hurt, 0f, dt * 0.9f);
            _hint = Mathf.MoveTowards(_hint, 0f, dt * 0.4f);
            _silent = Mathf.MoveTowards(_silent, 0f, dt);
            // A weapon lying ahead shows its name until something newer needs the line.
            _noticeFor -= dt;
            PickupField.Item near = game.Pickups.Nearest;
            if (_noticeFor <= 0f && near != null)
            {
                WeaponDefinition found = weapon.DefinitionOf(near.Weapon);
                notice.text = found.DisplayName.ToUpperInvariant() + "   " + found.MagazineSize + " + " + found.StartingReserve + " ROUNDS\nWALK OVER IT TO TAKE IT";
            }
            notice.color = new Color(1f, 0.86f, 0.5f, Mathf.Clamp01(_noticeFor > 0f ? _noticeFor * 2f : near != null ? 1f : 0f));
            if (game.Medkits != _shownKits)
            {
                _shownKits = game.Medkits;
                healLabel.text = "HEAL\n×" + _shownKits;
                healButton.alpha = _shownKits > 0 ? 1f : 0.35f;
            }
            silentKill.color = new Color(0.6f, 0.95f, 1f, Mathf.Clamp01(_silent * 2f));
            float danger = shown <= 25 ? 0.35f + 0.1f * Mathf.Sin(Time.time * 5f) : 0f;
            Color edge = health.IsProtected ? new Color(0.55f, 0.85f, 1f, 0.35f) : new Color(0.7f, 0.05f, 0.03f, Mathf.Max(danger, _hurt * 0.8f));
            vignette.color = edge;

            bool playing = game.Flow.IsPlaying;
            int count = game.Squad.Ninjas.Count;
            for (int i = 0; i < count; i++)
            {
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
                Arc(arcs[i], ninja.transform.position, color, alpha, size);
            }
            Arc(arcs[count], _hurtFrom, Found, _hurt, 1.25f);
            Arc(arcs[count + 1], _hinted != null ? _hinted.transform.position : Vector3.zero, Hinted, _hinted != null && _hinted.IsAlive ? _hint : 0f, 1.4f);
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
            objective.text = "NINJAS ELIMINATED " + flow.Defeated + "/" + MissionPlan.EnemyCount;
            message.text = flow.State == MissionState.ExitActive ? "EXIT OPEN: GO TO THE GREEN MARK ON THE MAP"
                : _wasNear && flow.State == MissionState.Hunting ? "EXIT SEALED: " + flow.Remaining + " LEFT" : "";
            for (int i = 0; i < lives.Length; i++) lives[i].color = new Color(0.95f, 0.25f, 0.16f, i < flow.Lives ? 1f : 0.18f);
            mazeId.text = "MISSION " + game.Level + " OF " + Campaign.Levels + "\n" + game.Plan.Difficulty.ToString().ToUpperInvariant() + "  ·  " + game.Scenery.Title.ToUpperInvariant();
        }
    }
}
