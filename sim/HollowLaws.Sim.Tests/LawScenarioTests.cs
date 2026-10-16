using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Laws;
using HollowLaws.Sim.Testing;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>Every `tests:` scenario in data/laws/*.yaml becomes a test case automatically.</summary>
    public class LawScenarioTests
    {
        public static IEnumerable<object[]> Scenarios()
        {
            var c = TestContent.Get();
            foreach (var law in c.Laws.Values.OrderBy(l => l.Id))
                foreach (var t in law.Tests)
                    yield return new object[] { law.Id, t.Name };
        }

        [Theory]
        [MemberData(nameof(Scenarios))]
        public void LawScenario(string lawId, string scenario)
        {
            var c = TestContent.Get();
            var law = c.Laws[lawId];
            var sc = law.Tests.Single(t => t.Name == scenario);
            var result = ScenarioRunner.Run(c, law, sc);
            Assert.True(result.Passed, $"{lawId} / {scenario}: {result}\n" +
                string.Join("\n", result.Match.Events.TakeLast(15)));
        }

        [Fact]
        public void EveryLawHasAModuleAndTwoScenarios()
        {
            var c = TestContent.Get();
            Assert.Equal(15, c.Laws.Count);                  // 12 for Hollow Laws + the Echo's 3 (Tomorrow's Files)
            foreach (var law in c.Laws.Values)
            {
                Assert.Contains(law.Module, LawRegistry.Modules);
                Assert.True(law.Tests.Count >= 2, law.Id + " needs 2+ scenarios");
            }
        }
    }
}
