using System.Text.RegularExpressions;
using UnityEngine;

namespace HollowLaws.Game.Perf
{
    /// <summary>
    /// The quality tier a phone starts on, from its hardware (it used to be Low on every phone: half resolution, no
    /// shadows, which the owner saw as "not real"). Flagship GPUs with plenty of memory get Ultra, strong ones High,
    /// ordinary ones Mid, weak ones Low. The player's Settings choice wins; the quality governor still steps down within
    /// the tier if the phone cannot hold its frame rate.
    /// </summary>
    public static class DeviceTier
    {
        public const int Low = 0, Mid = 1, High = 2, Ultra = 3;
        public static string Reason { get; private set; } = "";

        public static int Pick()
        {
            int ram = SystemInfo.systemMemorySize;                    // MB
            string gpu = SystemInfo.graphicsDeviceName ?? "";
            int max = QualitySettings.names.Length - 1;
            int tier;
            if (Flagship(gpu) && ram >= 7000) tier = Ultra;
            else if (Strong(gpu) && ram >= 5500) tier = High;
            else if (ram >= 3500 && !Weak(gpu)) tier = Mid;
            else tier = Low;
            if (Application.isEditor || gpu.Contains("Emulator") || gpu.Contains("Apple M")) tier = Mathf.Max(tier, High);   // dev machines
            tier = Mathf.Clamp(tier, 0, max);
            Reason = $"{gpu}, {ram} MB -> {QualitySettings.names[tier]}";
            return tier;
        }

        /// <summary>Snapdragon 8 Gen 1 and later (Adreno 730+), Mali-G710/G715/G720/Immortalis, Xclipse 920+, Apple A15+.</summary>
        private static bool Flagship(string g)
        {
            var adreno = Regex.Match(g, @"Adreno.*?(\d{3})");
            if (adreno.Success && int.Parse(adreno.Groups[1].Value) >= 730) return true;
            if (Regex.IsMatch(g, @"Immortalis|Mali-G7[1-9]\d|Mali-G9\d\d|Xclipse 9[2-9]\d")) return true;
            var apple = Regex.Match(g, @"Apple A(\d+)");
            return apple.Success && int.Parse(apple.Groups[1].Value) >= 15;
        }

        /// <summary>Adreno 640+, Mali-G76/G77/G78/G610/G615, Xclipse, Apple A12+.</summary>
        private static bool Strong(string g)
        {
            var adreno = Regex.Match(g, @"Adreno.*?(\d{3})");
            if (adreno.Success && int.Parse(adreno.Groups[1].Value) >= 640) return true;
            if (Regex.IsMatch(g, @"Mali-G7[6-9]|Mali-G6[1-9]\d|Xclipse")) return true;
            var apple = Regex.Match(g, @"Apple A(\d+)");
            return apple.Success && int.Parse(apple.Groups[1].Value) >= 12;
        }

        /// <summary>Old or entry GPUs: Mali-G5x and earlier, Adreno 5xx and below, PowerVR GE.</summary>
        private static bool Weak(string g)
        {
            var adreno = Regex.Match(g, @"Adreno.*?(\d{3})");
            if (adreno.Success && int.Parse(adreno.Groups[1].Value) < 610) return true;
            return Regex.IsMatch(g, @"Mali-G5\d|Mali-T|PowerVR GE");
        }

        /// <summary>Frame rate per tier: Low and Mid 30, High and Ultra 60 (research/07).</summary>
        public static int FrameRate(int tier) => tier >= High ? 60 : 30;
    }
}
