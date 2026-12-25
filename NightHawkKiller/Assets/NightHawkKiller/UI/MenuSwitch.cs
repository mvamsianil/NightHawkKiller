using UnityEngine;
using UnityEngine.UI;

namespace NightHawkKiller.UI
{
    /// <summary>Shows whether something is on: by position and by word, not by colour alone.</summary>
    public sealed class MenuSwitch : MonoBehaviour
    {
        [SerializeField] private Image track;
        [SerializeField] private RectTransform knob;
        [SerializeField] private Text word;
        [SerializeField] private Color on, off;
        [SerializeField] private float travel;

        public void Show(bool value)
        {
            track.color = value ? on : off;
            knob.anchoredPosition = new Vector2(value ? travel : -travel, 0f);
            word.text = value ? "ON" : "OFF";
        }
    }
}
