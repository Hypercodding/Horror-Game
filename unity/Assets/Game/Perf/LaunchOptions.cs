using System;
using System.Globalization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HollowLaws.Game.Perf
{
    /// <summary>
    /// Launch arguments for test runs (Android: adb shell am start ... -e unity "-perf -benchmark -tier 1"):
    ///   -perf        record performance (PerfRecorder)
    ///   -overlay     show the perf/governor overlay (it updates text, so leave it off when measuring allocations)
    ///   -benchmark   open the DarkCorridor benchmark (looping flythrough) instead of the playable map (Maps/Boot.cs)
    ///   -tier N      force quality level N (0 Low, 1 Mid, 2 High) and keep the governor off
    ///   -sandbox     open the grey-box touch corridor instead of the playable map
    ///   -selftest    per-second player state in logcat (WardenInput)
    ///   -nogovernor  keep quality fixed (the governor runs in normal play)
    ///   -stress N    add N ms of CPU work every frame (to prove the governor steps down)
    ///   -online create | join CODE | quick   go straight into a real Photon room from the office (two-phone tests)
    ///   -online-ready      this phone readies itself in the lobby
    ///   -online-start N    the host starts the match once N phones are in and ready
    ///   -loopback    (dev builds) online play on an in-process fake cloud with fake phones
    /// </summary>
    public static class LaunchOptions
    {
        public static bool Has(string flag) => Array.IndexOf(Environment.GetCommandLineArgs(), flag) >= 0;

        /// <summary>The argument after a flag ("-online join EU-K7Q9F" -> Value("-online") = "join"), or null.</summary>
        public static string Value(string flag, int skip = 0)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, flag);
            return i >= 0 && i + 1 + skip < args.Length ? args[i + 1 + skip] : null;
        }

        public static int? Int(string flag)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, flag);
            return i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : (int?)null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Apply()
        {
            var tier = Int("-tier");
            if (tier.HasValue) QualitySettings.SetQualityLevel(Mathf.Clamp(tier.Value, 0, QualitySettings.names.Length - 1), true);
            else
            {
                // the player's Settings choice, else the hardware's tier (phones used to all start on Low)
                int chosen = HollowLaws.Game.Player.GameSettings.Load().graphicsTier;
                int start = chosen >= 0 ? Mathf.Clamp(chosen, 0, QualitySettings.names.Length - 1) : DeviceTier.Pick();
                QualitySettings.SetQualityLevel(start, true);
                Application.targetFrameRate = DeviceTier.FrameRate(start);
                Debug.Log($"[Quality] start on {QualitySettings.names[start]} ({(chosen >= 0 ? "chosen in Settings" : DeviceTier.Reason)})");
            }
            if (Has("-perf")) PerfRecorder.Start("launch argument -perf");
            if (Has("-overlay")) PerfOverlay.Show();
            if (!tier.HasValue && !Has("-nogovernor")) QualityGovernor.Start();
            var stress = Int("-stress");
            if (stress.HasValue && stress.Value > 0)
            {
                var go = new GameObject("StressLoad");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<StressLoad>().milliseconds = stress.Value;
                if (PerfRecorder.Instance != null) PerfRecorder.Instance.AddEvent("stress", stress.Value + " ms per frame");
            }
        }
    }
}
