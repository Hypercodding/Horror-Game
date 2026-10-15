using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Rules;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>Owner 2026-10-15: "it's very hard to get what I have to do". The guide walks a case in order and never
    /// tells the team what it has not found out.</summary>
    public class CaseGuideTests
    {
        private static Match New(ulong seed = 7) =>
            new Match(TestContent.Get(), new MatchOptions { Seed = seed, Humans = 2, Bots = 0 });

        [Fact]
        public void ACaseIsGuidedStepByStepFromSearchToTheWayOut()
        {
            var m = New();
            var me = m.Players[0].Id;
            var s = CaseGuide.Next(m, me);
            Assert.Equal(CaseStepKind.Search, s.Kind);
            Assert.Equal(0, s.A);
            Assert.True(s.B > 0);

            // a clue for a visible Law: test it / mark it (named by the evidence, not by the answer)
            var visible = m.Laws.First(l => !l.IsHidden);
            var clue = m.Clues.First(c => c.LawId == visible.Def.Id && !c.NeedsWitness && c.AvailableFromStart);
            clue.Found = true;
            m.BoardConfidence[visible.Def.Id] = clue.Clue.Strength;
            s = CaseGuide.Next(m, me);
            Assert.Equal(CaseStepKind.MarkOrTest, s.Kind);
            Assert.Equal(visible.Def.Id, s.Id);

            foreach (var l in m.Laws.Where(l => !l.IsHidden)) m.MarkLaw(l.Def.Id, me);
            s = CaseGuide.Next(m, me);
            Assert.Equal(CaseStepKind.FindLair, s.Kind);    // the hidden Law waits for its sign; meanwhile, the lair
            Assert.Null(s.Room);                             // never where it is before someone finds it

            m.AnchorFound = true;
            s = CaseGuide.Next(m, me);
            Assert.Equal(CaseStepKind.BringItems, s.Kind);
            Assert.Equal(0, s.A);
            Assert.Equal(m.Components.Count, s.B);
            Assert.Equal(m.LairRoomId, s.Room);
            Assert.Null(s.Who);

            m.Components[0].CarriedBy = "p2";               // the crew's progress counts: who carries what
            s = CaseGuide.Next(m, me);
            Assert.Equal("p2", s.Who);
            Assert.Equal(m.Components[0].ItemId, s.Id);
            m.Components[^1].CarriedBy = me;                // and yours comes first
            s = CaseGuide.Next(m, me);
            Assert.Equal(me, s.Who);

            foreach (var c in m.Components) { c.CarriedBy = null; c.Delivered = true; }
            s = CaseGuide.Next(m, me);
            Assert.Equal(CaseStepKind.WaitForHiddenLaw, s.Kind);
        }

        [Fact]
        public void TheGuideNeverNamesTheHiddenLawBeforeTheTeamHasEvidence()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var m = New(seed);
                var hidden = m.Laws.FirstOrDefault(l => l.IsHidden);
                if (hidden == null) continue;
                for (int t = 0; t < SimTime.Seconds(120); t++)
                {
                    m.Step();
                    var s = CaseGuide.Next(m, "p1");
                    if (s.Id == hidden.Def.Id) Assert.True(m.BoardConfidence.TryGetValue(hidden.Def.Id, out var c) && c > 0f);
                }
            }
        }

        [Fact]
        public void PersonalStatesComeFirst()
        {
            var m = New();
            var p = m.Players[0];
            m.HitPlayer(p, "down");
            Assert.Equal(CaseStepKind.Downed, CaseGuide.Next(m, p.Id).Kind);
            Assert.Equal(CaseStepKind.Search, CaseGuide.Next(m, "p2").Kind);
            m.Entity.Bound = true;
            Assert.Equal(CaseStepKind.GetOut, CaseGuide.Next(m, "p2").Kind);
            Assert.Equal(m.Map.Escape.Id, CaseGuide.Next(m, "p2").Room);
        }
    }
}
