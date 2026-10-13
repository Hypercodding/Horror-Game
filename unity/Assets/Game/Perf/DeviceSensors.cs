using UnityEngine;

namespace HollowLaws.Game.Perf
{
    /// <summary>
    /// Thermal and power state from the OS. Android: PowerManager.getThermalHeadroom (API 30+), getCurrentThermalStatus,
    /// isPowerSaveMode. Other platforms return "unknown" (-1 / false); iOS thermalState needs a native plugin (not done).
    /// Call at most every few seconds: these are JNI calls.
    /// </summary>
    public static class DeviceSensors
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _power;

        private static AndroidJavaObject Power()
        {
            if (_power != null) return _power;
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            _power = activity.Call<AndroidJavaObject>("getSystemService", "power");
            return _power;
        }

        public static float ThermalHeadroom()
        {
            try { return Power().Call<float>("getThermalHeadroom", 10); } catch { return -1f; }
        }

        public static int ThermalStatus()
        {
            try { return Power().Call<int>("getCurrentThermalStatus"); } catch { return -1; }
        }

        public static bool PowerSave()
        {
            try { return Power().Call<bool>("isPowerSaveMode"); } catch { return false; }
        }
#else
        public static float ThermalHeadroom() => -1f;
        public static int ThermalStatus() => -1;
        public static bool PowerSave() => false;
#endif
    }
}
