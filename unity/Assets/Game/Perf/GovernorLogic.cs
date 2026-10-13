using System.Collections.Generic;

namespace HollowLaws.Game.Perf
{
    /// <summary>
    /// Quality governor decisions (research/07 section 7, research/27 Day 27), pure C# so it can be tested without a device.
    /// One rung per decision. Down the ladder under pressure, back up after a run of comfortable windows.
    /// Order down: render scale (3 steps) -> fog cards -> particle cap -> shadow resolution -> teammates' shadows -> 60 to 30 fps.
    /// Never below 30 fps, never the player's flashlight shadow or the monster's silhouette (those rungs do not exist).
    /// </summary>
    public sealed class GovernorLogic
    {
        public enum Rung
        {
            RenderScale1, RenderScale2, RenderScale3, FogCards, ParticleCap, ShadowResolution, TeammateShadows, FrameRate,
        }

        public static readonly Rung[] Ladder =
        {
            Rung.RenderScale1, Rung.RenderScale2, Rung.RenderScale3, Rung.FogCards, Rung.ParticleCap,
            Rung.ShadowResolution, Rung.TeammateShadows, Rung.FrameRate,
        };

        /// <summary>Number of rungs applied (0 = full quality for the tier).</summary>
        public int Level { get; private set; }
        public bool FrameRateStepAllowed { get; set; }

        public int CooldownWindows = 2;       // wait after any change before the next one
        public int RecoverAfterWindows = 6;   // 30 s of comfort before stepping back up
        public float PressureRatio = 1.10f;   // p95 above budget x this = pressure
        public float ComfortRatio = 0.75f;    // p95 below budget x this = comfortable
        public float HeadroomPressure = 0.90f;
        public float HeadroomComfort = 0.70f;

        private int _cooldown, _comfortStreak;

        public struct Window
        {
            public float P95Ms;
            public float BudgetMs;
            public float ThermalHeadroom;   // -1 unknown
            public int ThermalStatus;       // -1 unknown; 2 = moderate
            public bool PowerSave;
        }

        /// <summary>Feed one window; returns the rung applied (+) or removed (-), or null when nothing changes.</summary>
        public (Rung rung, bool down, string reason)? Decide(Window w)
        {
            if (_cooldown > 0) { _cooldown--; return null; }
            string reason = Pressure(w);
            if (reason != null)
            {
                _comfortStreak = 0;
                int max = FrameRateStepAllowed ? Ladder.Length : Ladder.Length - 1;
                if (Level >= max) return null;
                var rung = Ladder[Level++];
                _cooldown = CooldownWindows;
                return (rung, true, reason);
            }
            if (Comfortable(w)) _comfortStreak++; else _comfortStreak = 0;
            if (_comfortStreak >= RecoverAfterWindows && Level > 0)
            {
                _comfortStreak = 0;
                _cooldown = CooldownWindows;
                return (Ladder[--Level], false, $"comfortable for {RecoverAfterWindows * 5} s");
            }
            return null;
        }

        private string Pressure(Window w)
        {
            if (w.P95Ms > w.BudgetMs * PressureRatio) return $"p95 {w.P95Ms:0.0} ms > budget {w.BudgetMs:0.0} ms";
            // headroom alone is not trusted: the emulator (and some phones) report a constant value with no throttling.
            // It counts when the OS also reports at least light throttling, or when status is unavailable.
            if (w.ThermalHeadroom >= HeadroomPressure && (w.ThermalStatus >= 1 || w.ThermalStatus < 0))
                return $"thermal headroom {w.ThermalHeadroom:0.00}, status {w.ThermalStatus}";
            if (w.ThermalStatus >= 2) return $"thermal status {w.ThermalStatus}";
            if (w.PowerSave && Level < 3) return "power-save mode";
            return null;
        }

        private bool Comfortable(Window w) =>
            w.P95Ms < w.BudgetMs * ComfortRatio
            && (w.ThermalHeadroom < 0 || w.ThermalHeadroom < HeadroomComfort)
            && w.ThermalStatus < 2 && !w.PowerSave;

        /// <summary>Test/debug: jump straight to a level (no cooldown), clamped to the ladder.</summary>
        public void Force(int level)
        {
            int max = FrameRateStepAllowed ? Ladder.Length : Ladder.Length - 1;
            Level = level < 0 ? 0 : level > max ? max : level;
            _cooldown = 0;
            _comfortStreak = 0;
        }

        /// <summary>Rungs currently applied, in order.</summary>
        public IEnumerable<Rung> Applied()
        {
            for (int i = 0; i < Level; i++) yield return Ladder[i];
        }
    }
}
