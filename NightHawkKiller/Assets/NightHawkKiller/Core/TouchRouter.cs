using System;

namespace NightHawkKiller.Core
{
    public enum TouchControl { None = 0, Move, Look, Fire, Aim, Reload, Crouch, Silencer, Pause, Switch, Heal, Restart, Exit }

    /// <summary>
    /// Ties each finger to the control it started on until it lifts, so a sliding thumb can never
    /// press something else, and a second finger can never steal a control already in use.
    /// </summary>
    public sealed class TouchRouter
    {
        public const int NoFinger = int.MinValue;

        private readonly int[] _fingerByControl;

        public TouchRouter()
        {
            _fingerByControl = new int[Enum.GetValues(typeof(TouchControl)).Length];
            ReleaseAll();
        }

        public bool TryClaim(int finger, TouchControl control)
        {
            if (control == TouchControl.None || IsHeld(control) || OwnerOf(finger) != TouchControl.None)
                return false;
            _fingerByControl[(int)control] = finger;
            return true;
        }

        public TouchControl OwnerOf(int finger)
        {
            for (int i = 1; i < _fingerByControl.Length; i++)
                if (_fingerByControl[i] == finger) return (TouchControl)i;
            return TouchControl.None;
        }

        public bool IsHeld(TouchControl control) => _fingerByControl[(int)control] != NoFinger;

        public int FingerOn(TouchControl control) => _fingerByControl[(int)control];

        public TouchControl Release(int finger)
        {
            TouchControl control = OwnerOf(finger);
            if (control != TouchControl.None) _fingerByControl[(int)control] = NoFinger;
            return control;
        }

        public void ReleaseAll()
        {
            for (int i = 0; i < _fingerByControl.Length; i++) _fingerByControl[i] = NoFinger;
        }
    }
}
