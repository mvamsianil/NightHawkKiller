using UnityEngine;

namespace NightHawkKiller.UI
{
    /// <summary>Keeps its contents clear of camera holes and system bars, on either landscape side.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class ScreenSafeArea : MonoBehaviour
    {
        private Rect _applied;
        private Vector2Int _screen;

        private void OnEnable() => Apply();

        private void Update()
        {
            if (_applied != Screen.safeArea || _screen.x != Screen.width || _screen.y != Screen.height) Apply();
        }

        private void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            _applied = Screen.safeArea;
            _screen = new Vector2Int(Screen.width, Screen.height);
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(_applied.xMin / _screen.x, _applied.yMin / _screen.y);
            rect.anchorMax = new Vector2(_applied.xMax / _screen.x, _applied.yMax / _screen.y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
