using System.Linq;
using HollowLaws.EditorTools;
using NUnit.Framework;

namespace HollowLaws.Tests
{
    /// <summary>Day 29: every scene keeps the research/07 light budgets at every tier (same check as scripts/check_budgets.sh).</summary>
    public class LightBudgetCheckTests
    {
        [Test]
        public void EverySceneIsWithinTheLightBudgetAtEveryTier()
        {
            var rows = LightBudgetCheck.CheckAll();
            Assert.IsNotEmpty(rows, "no scenes found");
            var over = rows.Where(r => r.Over).Select(r => $"{r.Scene} {LightBudgetCheck.TierNames[r.Tier]}: realtime {r.Realtime}, shadowed {r.Shadowed}").ToList();
            Assert.IsEmpty(over, string.Join("\n", over));
        }

        [Test]
        public void TheLowTierRendersNoShadows()
        {
            foreach (var r in LightBudgetCheck.CheckAll().Where(r => r.Tier == 0))
                Assert.AreEqual(0, r.Shadowed, r.Scene);
        }
    }
}
