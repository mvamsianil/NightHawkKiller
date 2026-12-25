using UnityEngine;

namespace NightHawkKiller.Gameplay
{
    /// <summary>Short buzzes from the phone's vibration motor.</summary>
    public static class Haptics
    {
        public static bool Enabled { get; set; } = true;
        /// <summary>How many buzzes were asked for, so tests can tell.</summary>
        public static int Count { get; private set; }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _vibrator;
        private static AndroidJavaClass _effects;
        private static bool _looked;
#endif

        /// <summary>Strength goes from 1 to 255. Phones that know only one strength use that.</summary>
        public static void Buzz(int milliseconds, int strength)
        {
            if (!Enabled) return;
            Count++;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (!_looked) Find();
                if (_vibrator == null) return;
                using (var effect = _effects.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, strength))
                    _vibrator.Call("vibrate", effect);
            }
            catch (AndroidJavaException problem)
            {
                Debug.LogWarning("[Haptics] " + problem.Message);
                _vibrator = null;
                Handheld.Vibrate(); // Unity asks Android for the vibration permission only because this call is here.
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void Find()
        {
            _looked = true;
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;
                _effects = new AndroidJavaClass("android.os.VibrationEffect");
                _vibrator = vibrator;
            }
        }
#endif
    }
}
