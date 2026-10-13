using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// Vibration patterns for the scares (research/30): a soft double pulse for her windup, a heavy hit for contact,
    /// breath-timed pulses during the stare, a long buzz for the scream. Android uses amplitude waveforms where the
    /// phone supports them; elsewhere a plain vibrate. Off when the player turned vibration off.
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled = true;

        public static void DoublePulse() => Play(new long[] { 0, 40, 90, 40 }, new[] { 0, 90, 0, 120 });
        public static void Heavy() => Play(new long[] { 0, 120 }, new[] { 0, 255 });
        public static void Tap() => Play(new long[] { 0, 30 }, new[] { 0, 160 });
        public static void Pulse() => Play(new long[] { 0, 60 }, new[] { 0, 70 });
        public static void Buzz(float seconds) => Play(new long[] { 0, (long)(seconds * 1000) }, new[] { 0, 255 });

        private static void Play(long[] timings, int[] amplitudes)
        {
            if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator == null) return;
                if (vibrator.Call<bool>("hasAmplitudeControl"))
                {
                    using var effect = new AndroidJavaClass("android.os.VibrationEffect");
                    using var wave = effect.CallStatic<AndroidJavaObject>("createWaveform", timings, amplitudes, -1);
                    vibrator.Call("vibrate", wave);
                }
                else Handheld.Vibrate();
            }
            catch (System.Exception) { Handheld.Vibrate(); }
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
