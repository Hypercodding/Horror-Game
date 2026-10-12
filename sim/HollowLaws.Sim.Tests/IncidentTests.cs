using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>Sudden incidents (research/29): rare, never repeated, spaced, never right after a wind-up, always a consequence.</summary>
    public class IncidentTests
    {
        [Fact]
        public void IncidentsFollowTheirRulesAcrossManyMatches()
        {
            var rules = TestContent.Get().Directors.Values.First().Incidents;
            int total = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var m = new Match(TestContent.Get(), new MatchOptions { Seed = seed });
                m.Run(SimTime.Seconds(1100));
                var inc = m.Events.Where(e => e.Kind == "incident").ToList();
                total += inc.Count;
                Assert.True(inc.Count <= rules.MaxPerMatch, $"seed {seed}: {inc.Count} incidents");
                var ids = inc.Select(e => e.Detail!.Split(' ')[0]).ToList();
                Assert.Equal(ids.Count, ids.Distinct().Count()); // never repeated
                for (int i = 0; i < inc.Count; i++)
                {
                    Assert.True(inc[i].Tick >= SimTime.Seconds(rules.FirstAfterS));
                    if (i > 0) Assert.True(inc[i].Tick - inc[i - 1].Tick >= SimTime.Seconds(rules.MinGapS), $"seed {seed}: incidents too close");
                    int lastWindup = m.Events.Where(e => e.Kind == "attack_windup" && e.Tick <= inc[i].Tick).Select(e => e.Tick).DefaultIfEmpty(-100000).Max();
                    Assert.True(inc[i].Tick - lastWindup >= SimTime.Seconds(rules.QuietAfterWindupS), $"seed {seed}: incident during a wind-up");
                }
            }
            Assert.True(total > 0, "no incident fired in 12 matches");
        }

        [Fact]
        public void EveryIncidentHasARealConsequence()
        {
            foreach (var inc in TestContent.Get().Directors.Values.SelectMany(d => d.Incidents.Deck))
                Assert.Contains(inc.Consequence, new[] { "draws_her", "light_off", "radio_burst" });
        }

        [Fact]
        public void SheOnlyComesIfSheCouldHearIt()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 2 });
            m.Run(SimTime.Seconds(60));
            m.Entity.State = EntityState.Patrol;
            var far = m.Map.Rooms.OrderByDescending(r => Vec2.Distance(r.Center, m.Entity.Pos)).First();
            var near = m.RoomOf(m.Entity.Pos);
            Assert.False(m.Brain.HearWorldSound(far.Center, 0.05f, "a faint far sound"));
            Assert.True(m.Brain.HearWorldSound(near.Center, 1f, "a crash in her own room"));
            Assert.Equal(EntityState.Investigate, m.Entity.State);
        }
    }
}
