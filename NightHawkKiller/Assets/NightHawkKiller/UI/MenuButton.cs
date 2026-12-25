using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightHawkKiller.UI
{
    public enum MenuAction
    {
        Play, StartOver, Levels, Level, Settings, Section, VolumeDown, VolumeUp, Mute, Vibration, SlowerLook, FasterLook,
        AimAssist, Graphics, Feedback, Back, Continue, Retry, Skip, SaveAndQuit, ExitConfirmed, Confirm
    }

    /// <summary>A menu button. MenuController decides what each action does.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class MenuButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float Pressed = 0.965f;

        [SerializeField] private MenuAction action;
        [Tooltip("Which one, for actions with several buttons: the level, the settings section or the graphics level")]
        [SerializeField] private int level;
        [SerializeField] private Text label;
        [SerializeField] private Image face;
        [SerializeField] private Image mark;
        [SerializeField] private Text note;

        public MenuAction Action => action;
        public int Level { get => level; set => level = value; }
        public Text Label => label;
        public Image Face => face;
        /// <summary>A small picture on the button. Empty on most.</summary>
        public Image Mark => mark;
        /// <summary>A second, smaller line of words. Empty on most.</summary>
        public Text Note => note;
        public Button Button => GetComponent<Button>();

        private void OnDisable() => transform.localScale = Vector3.one;

        public void OnPointerDown(PointerEventData touch) { if (Button.interactable) transform.localScale = Vector3.one * Pressed; }
        public void OnPointerUp(PointerEventData touch) => transform.localScale = Vector3.one;
        public void OnPointerExit(PointerEventData touch) => transform.localScale = Vector3.one;
    }
}
