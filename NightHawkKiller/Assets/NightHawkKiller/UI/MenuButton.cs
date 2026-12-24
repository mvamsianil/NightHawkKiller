using UnityEngine;
using UnityEngine.UI;

namespace NightHawkKiller.UI
{
    public enum MenuAction
    {
        Play, StartOver, Levels, Level, Settings, VolumeDown, VolumeUp, Mute, SlowerLook, FasterLook, AimAssist, Back,
        Continue, Retry, Skip, SaveAndQuit, Exit, ExitConfirmed, Developer, Privacy, Confirm
    }

    /// <summary>A menu button. MenuController decides what each action does.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class MenuButton : MonoBehaviour
    {
        [SerializeField] private MenuAction action;
        [SerializeField] private int level;
        [SerializeField] private Text label;
        [SerializeField] private Image face;

        public MenuAction Action => action;
        public int Level => level;
        public Text Label => label;
        public Image Face => face;
        public Button Button => GetComponent<Button>();
    }
}
