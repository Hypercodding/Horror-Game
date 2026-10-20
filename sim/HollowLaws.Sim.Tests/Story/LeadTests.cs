using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>
    /// Today's notebook (data/scenarios/case1_kitchen_2b_leads.yaml): every clue read in Tomorrow is a lead; the sim
    /// resolves the leads (done, failed when the window passes) and ranks them for the NEXT line.
    /// </summary>
    public class LeadTests
    {
        private static CaseProgress Only(params string[] clues)
        {
            var p = new CaseProgress(StoryFixture.CaseId) { Stage = CaseStage.TomorrowDone };
            foreach (var c in clues) p.Clues.Add(c);
            return p;
        }

        private static int Lead(StoryMatch m, string id) => m.Leads.LeadIndex(id);

        [Fact]
        public void EveryClueOfTheCaseIsALead()
        {
            var s = StoryFixture.Scenario;
            Assert.NotNull(s.Leads.Def);
            var covered = s.Leads.Leads.SelectMany(l => l.Clues).ToHashSet();
            foreach (var c in s.Def.Clues) Assert.Contains(c.Id, covered);
            Assert.Empty(LeadBook.Check(s.Def, s.Leads.Def!, StoryFixture.Content.Maps[s.Def.Map]));
        }

        [Fact]
        public void OnlyTheLeadsOfTheCluesYouReadAreKnown()
        {
            var m = StoryFixture.Living(bots: 1, progress: Only("clue.contact_sheet_scrap"));
            var ranked = new List<int>();
            m.RankLeads(ranked);
            Assert.Equal(new[] { "lead.sheets" }, ranked.Select(i => m.Leads.Leads[i].Id));
            Assert.Equal(LeadStatus.Unknown, m.LeadState(Lead(m, "lead.milk")));
            Assert.Equal(LeadStatus.Waiting, m.LeadState(Lead(m, "lead.sheets")));
        }

        [Fact]
        public void TheNextLineNamesTheMostUrgentLeadWithPlaceAndTime()
        {
            var m = StoryFixture.Living(bots: 0, humans: 1);
            m.Step();
            // 15:00: Irene is not in yet and the darkroom is not empty yet; the hatch can be done now, before tonight
            Assert.Equal("lead.hatch", m.Leads.Leads[m.MostUrgentLead()].Id);
            Assert.Equal("Lock the dumbwaiter hatch — 2B kitchen, or the shaft door on the stair, before 23:20 tonight", m.LeadNextLine(m.MostUrgentLead()));
            // twenty minutes before she comes in from school, catching her in the lobby is the thing
            StoryFixture.RunUntil(m, "15:31");
            Assert.Equal("lead.irene", m.Leads.Leads[m.MostUrgentLead()].Id);
            Assert.Equal("Win Irene's trust — the lobby, when she's in from school, 15:50 to 16:10", m.LeadNextLine(m.MostUrgentLead()));
            StoryFixture.RunUntil(m, "15:55");
            Assert.EndsWith("before 16:10", m.LeadNextLine(m.MostUrgentLead()));
            // after 16:10 she is upstairs: the same step, in her flat, before tonight; Harker's first trip is the urgent one now
            StoryFixture.RunUntil(m, "16:31");
            Assert.Equal("lead.sheets", m.Leads.Leads[m.MostUrgentLead()].Id);
            Assert.Equal("Take Harker's contact sheets — 3D darkroom, top floor, before 16:55", m.LeadNextLine(m.MostUrgentLead()));
        }

        [Fact]
        public void AMissedWindowFailsTheLeadAndSaysSo()
        {
            var m = StoryFixture.Living(bots: 0, humans: 1);
            int sheets = Lead(m, "lead.sheets");
            StoryFixture.RunUntil(m, "16:56");
            Assert.Equal(LeadStatus.Between, m.LeadState(sheets));         // his second trip is still to come
            StoryFixture.RunUntil(m, "17:30");
            Assert.True(StoryFixture.Has(m, "lead", "lead.sheets", "open 0"));
            StoryFixture.RunUntil(m, "17:51");
            Assert.Equal(LeadStatus.Failed, m.LeadState(sheets));
            var failed = m.Events.Single(e => e.Kind == "lead" && e.Actor == "lead.sheets" && e.Detail == "failed 0");
            Assert.Equal(m.Scenario.TickAt("17:50"), failed.Tick);
            var ranked = new List<int>();
            m.RankLeads(ranked);
            Assert.DoesNotContain(sheets, ranked);
        }

        [Fact]
        public void ALeadIsDoneWhenTheSimSaysSo()
        {
            var m = StoryFixture.Living(new[] { "intervention.lock_hatch" }, bots: 1);
            StoryFixture.RunUntil(m, "18:00");
            Assert.True(m.HasFlag("hatch_locked"));
            Assert.Equal(LeadStatus.Done, m.LeadState(Lead(m, "lead.hatch")));
            Assert.True(StoryFixture.Has(m, "lead", "lead.hatch", "done 0"));
        }

        [Fact]
        public void IreneNeedsBothSteps()
        {
            var m = StoryFixture.Living(new[] { "intervention.keep_irene_talking" }, bots: 1);
            m.RunToEnd();
            int irene = Lead(m, "lead.irene");
            Assert.Equal(LeadStatus.Done, m.LeadState(irene));
            var done = m.Events.Where(e => e.Kind == "lead" && e.Actor == "lead.irene").Select(e => e.Detail).ToList();
            Assert.Contains("done 0", done);
            Assert.Contains("done 1", done);
            Assert.True(m.Events.First(e => e.Kind == "lead" && e.Detail == "done 0" && e.Actor == "lead.irene").Tick
                        < m.Events.First(e => e.Kind == "lead" && e.Detail == "done 1" && e.Actor == "lead.irene").Tick);
        }

        [Fact]
        public void LeadWindowsNeverPromiseMoreThanTheSimAllows()
        {
            var s = StoryFixture.Scenario;
            foreach (var st in s.Leads.Steps)
            {
                if (st.Def.Intervention == null) continue;
                var iv = s.Intervention(st.Def.Intervention);
                foreach (var w in st.Windows)
                {
                    Assert.True(w.ByMinute <= StoryTime.Parse(iv.To), st.Def.Text);
                    Assert.True(w.FromMinute >= StoryTime.Parse(iv.From), st.Def.Text);
                }
            }
        }

        [Fact]
        public void WhenWords()
        {
            var s = StoryFixture.Scenario;
            LeadWindow W(string from, string by) => new LeadWindow { FromMinute = StoryTime.Parse(from), ByMinute = StoryTime.Parse(by), FromTick = s.TickAt(from), ByTick = s.TickAt(by) };
            Assert.Equal("16:30 to 16:55", LeadText.When(W("16:30", "16:55"), 0, Stage.Today, s));
            Assert.Equal("before 16:55", LeadText.When(W("16:30", "16:55"), s.TickAt("16:40"), Stage.Today, s));
            Assert.Equal("from 16:35 until 23:15 tonight", LeadText.When(W("16:35", "23:15"), 0, Stage.Today, s));
            Assert.Equal("from 23:10 tonight until 23:15", LeadText.When(W("23:10", "23:15"), 0, Stage.Today, s));
            Assert.Equal("before 23:20", LeadText.When(W("15:00", "23:20"), s.TickAt("23:12"), Stage.Deadline, s));
        }

        [Fact]
        public void LeadsSurviveASnapshot()
        {
            var m = StoryFixture.Living(new[] { "intervention.lock_hatch" }, bots: 1, humans: 1);
            StoryFixture.RunUntil(m, "17:51");
            var copy = StorySnapshot.Create(StoryFixture.Content, StorySnapshot.Take(m));
            for (int i = 0; i < m.Leads.Leads.Count; i++) Assert.Equal(m.LeadState(i), copy.LeadState(i));
            for (int i = 0; i < m.Leads.Steps.Count; i++) Assert.Equal(m.StepStatus(i), copy.StepStatus(i));
        }
    }
}
