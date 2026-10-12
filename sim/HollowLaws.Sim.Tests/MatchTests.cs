using System.Linq;
using HollowLaws.Sim.AI;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    public class MatchTests
    {
        [Fact]
        public void FullMatchRunsToAnOutcome()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 3 });
            m.Run(SimTime.Seconds(1100));
            Assert.NotEqual(MatchOutcome.Running, m.Outcome);
            Assert.Contains(m.Events, e => e.Kind == "clue_found");
            Assert.Contains(m.Events, e => e.Kind == "pacing");
        }

        [Fact]
        public void ChoosesAPlayableLawSetWithOneHiddenLaw()
        {
            for (ulong s = 1; s <= 20; s++)
            {
                var m = new Match(TestContent.Get(), new MatchOptions { Seed = s });
                Assert.Equal(3, m.Laws.Count);
                Assert.Single(m.Laws, l => l.IsHidden);
                Assert.True(Match.IsPlayableSet(m.Laws.Select(l => l.Def).ToList()));
            }
        }

        [Fact]
        public void EntityIsDormantDuringArrival()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 1 });
            m.Run(SimTime.Seconds(30));
            Assert.Equal(EntityState.Dormant, m.Entity.State);
            Assert.Equal(m.Entity.StartPos, m.Entity.Pos);
        }

        [Fact]
        public void DirectorNeverMovesTheEntity()
        {
            // Freeze the brain by binding the entity, then tick only the director: position must not change.
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 2 });
            m.Run(SimTime.Seconds(120));
            var before = m.Entity.Pos;
            for (int i = 0; i < SimTime.Seconds(60); i++) m.Director.Tick();
            Assert.Equal(before, m.Entity.Pos);
        }

        [Fact]
        public void DownedPlayersAreNotTargeted()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 4 });
            m.Run(SimTime.Seconds(60));
            var p = m.Players[0];
            p.Life = LifeState.Downed;
            var mem = m.Entity.MemoryOf(p.Id); mem.SeenNow = true; mem.LastSeenTick = m.Tick; mem.LastSeenPos = p.Pos;
            Assert.NotEqual(p.Id, m.Brain.ChooseTarget());
        }

        [Fact]
        public void RevivedPlayersGetProtection()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 4 });
            m.Run(SimTime.Seconds(60));
            var p = m.Players[0];
            p.ProtectedUntilTick = m.Tick + 100;
            foreach (var o in m.Players.Skip(1)) o.Life = LifeState.Echo;
            var mem = m.Entity.MemoryOf(p.Id); mem.SeenNow = true; mem.LastSeenTick = m.Tick; mem.LastSeenPos = p.Pos;
            Assert.Null(m.Brain.ChooseTarget());
        }

        [Fact]
        public void WrongMarkRaisesMenace()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 9 });
            var notInPlay = m.Body.LawPool.First(id => m.Laws.All(l => l.Def.Id != id));
            float before = m.Director.Menace;
            Assert.False(m.MarkLaw(notInPlay, "p1"));
            Assert.True(m.Director.Menace > before);
            Assert.Equal(1, m.WrongMarks);
        }

        [Fact]
        public void HiddenLawCannotBeMarkedBeforeReveal()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 11 });
            var hidden = m.Laws.Single(l => l.IsHidden);
            Assert.False(m.MarkLaw(hidden.Def.Id, "p1"));
        }
    }
}
