using System.Collections.Generic;
using System.Linq;
using HollowLaws.Game.Perf;
using NUnit.Framework;

namespace HollowLaws.Tests
{
    public class GovernorTests
    {
        private static GovernorLogic.Window Heavy => new GovernorLogic.Window { P95Ms = 60, BudgetMs = 33.3f, ThermalHeadroom = -1, ThermalStatus = -1 };
        private static GovernorLogic.Window Light => new GovernorLogic.Window { P95Ms = 15, BudgetMs = 33.3f, ThermalHeadroom = 0.3f, ThermalStatus = 0 };

        [Test]
        public void SustainedLoadStepsDownInTheResearchOrderWithCooldown()
        {
            var g = new GovernorLogic { FrameRateStepAllowed = true };
            var applied = new List<GovernorLogic.Rung>();
            int windows = 0;
            while (g.Level < GovernorLogic.Ladder.Length && windows < 100)
            {
                var d = g.Decide(Heavy);
                windows++;
                if (d != null) { Assert.IsTrue(d.Value.down); applied.Add(d.Value.rung); }
            }
            CollectionAssert.AreEqual(GovernorLogic.Ladder, applied, "render scale x3, fog, particles, shadow resolution, teammate shadows, frame rate");
            Assert.GreaterOrEqual(windows, 1 + (applied.Count - 1) * (g.CooldownWindows + 1), "one step, then a cooldown, per change");
        }

        [Test]
        public void NeverDropsTheFrameRateBelowThirty()
        {
            var g = new GovernorLogic { FrameRateStepAllowed = false }; // already at 30 fps
            for (int i = 0; i < 100; i++) g.Decide(Heavy);
            Assert.AreEqual(GovernorLogic.Ladder.Length - 1, g.Level);
            CollectionAssert.DoesNotContain(g.Applied().ToList(), GovernorLogic.Rung.FrameRate);
        }

        [Test]
        public void RecoversInReverseAfterThirtyComfortableSeconds()
        {
            var g = new GovernorLogic();
            for (int i = 0; i < 10; i++) g.Decide(Heavy);
            int level = g.Level;
            Assert.Greater(level, 1);
            int windows = 0;
            GovernorLogic.Rung? first = null;
            while (g.Level == level && windows < 50) { var d = g.Decide(Light); if (d != null) first = d.Value.rung; windows++; }
            Assert.AreEqual(level - 1, g.Level);
            Assert.AreEqual(GovernorLogic.Ladder[level - 1], first, "the last rung applied is the first undone");
            Assert.GreaterOrEqual(windows, g.RecoverAfterWindows);
        }

        [Test]
        public void HeatAndPowerSaveCountAsPressure()
        {
            var hot = new GovernorLogic();
            Assert.IsNotNull(hot.Decide(new GovernorLogic.Window { P95Ms = 20, BudgetMs = 33.3f, ThermalHeadroom = 0.95f, ThermalStatus = 1 }));
            // the emulator reports headroom 0.90 forever with status "none": that alone is not pressure
            var emulator = new GovernorLogic();
            for (int i = 0; i < 20; i++) Assert.IsNull(emulator.Decide(new GovernorLogic.Window { P95Ms = 20, BudgetMs = 33.3f, ThermalHeadroom = 0.90f, ThermalStatus = 0 }));
            var throttled = new GovernorLogic();
            Assert.IsNotNull(throttled.Decide(new GovernorLogic.Window { P95Ms = 20, BudgetMs = 33.3f, ThermalHeadroom = -1, ThermalStatus = 2 }));
            var saver = new GovernorLogic();
            Assert.IsNotNull(saver.Decide(new GovernorLogic.Window { P95Ms = 20, BudgetMs = 33.3f, ThermalHeadroom = -1, ThermalStatus = -1, PowerSave = true }));
            var fine = new GovernorLogic();
            Assert.IsNull(fine.Decide(Light));
        }
    }
}
