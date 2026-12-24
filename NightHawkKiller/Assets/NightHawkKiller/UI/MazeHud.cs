using NightHawkKiller.Core;
using NightHawkKiller.World;
using UnityEngine;
using UnityEngine.UI;

namespace NightHawkKiller.UI
{
    /// <summary>Elimination count, exit messages and the maze identifier.</summary>
    public sealed class MazeHud : MonoBehaviour
    {
        [SerializeField] private MazeGame game;
        [SerializeField] private Text objective;
        [SerializeField] private Text message;
        [SerializeField] private Text mazeId;

        private bool _wasNear;

        private void OnEnable()
        {
            game.Changed += Show;
            if (game.Plan != null) Show();
        }

        private void OnDisable() => game.Changed -= Show;

        private void Update()
        {
            if (game.NearExit == _wasNear) return;
            Show();
        }

        private void Show()
        {
            _wasNear = game.NearExit;
            int left = Mathf.Max(0, MissionPlan.EnemyCount - game.Eliminated);
            objective.text = "ELIMINATED " + Mathf.Min(game.Eliminated, MissionPlan.EnemyCount) + "/" + MissionPlan.EnemyCount;
            message.text = left == 0 ? "EXIT OPEN: FOLLOW THE GREEN LIGHT"
                : _wasNear ? "EXIT SEALED: " + left + " LEFT" : "";
            LayoutEntry entry = game.Plan.Entry;
            mazeId.text = game.Plan.Id + "\n" + entry.Family.ToString().ToUpperInvariant() + "  " + entry.Size + "×" + entry.Size;
        }
    }
}
