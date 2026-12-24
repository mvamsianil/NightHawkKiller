using NightHawkKiller.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NightHawkKiller.UI
{
    /// <summary>A round on-screen button. TouchControls decides when it is pressed.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class TouchButton : MonoBehaviour
    {
        [SerializeField] private TouchControl control;
        [SerializeField] private Image image;
        [SerializeField] private bool turnsCamera;

        private RectTransform _rect;
        private Color _idle;

        public TouchControl Control => control;
        /// <summary>Whether dragging from this button also turns the camera.</summary>
        public bool TurnsCamera => turnsCamera;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _idle = image.color;
        }

        public Vector2 ScreenCenter => _rect.TransformPoint(_rect.rect.center);

        public bool Contains(Vector2 screenPoint)
        {
            float radius = _rect.rect.width * 0.5f * _rect.lossyScale.x;
            return (screenPoint - ScreenCenter).sqrMagnitude <= radius * radius;
        }

        public void Show(bool pressed, bool active)
        {
            Color color = _idle;
            if (active) color = new Color(0.85f, 0.25f, 0.18f, _idle.a);
            if (pressed) color.a = Mathf.Min(1f, _idle.a + 0.35f);
            image.color = color;
        }
    }
}
