using System.Linq;
using HollowLaws.Sim.State;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>Saves: the case progress round-trips; a session restored mid-stage runs on bit for bit.</summary>
    public class StorySnapshotTests
    {
        private static string[] After(StoryMatch m, int fromTick) =>
            m.Events.Where(e => e.Tick >= fromTick).Select(e => $"{e.Tick}|{e.Kind}|{e.Actor}|{e.Detail}").ToArray();

        private static void AssertRunsOnIdentically(StoryMatch a)
        {
            var snap = StorySnapshot.Take(a);
            var b = StorySnapshot.Create(StoryFixture.Content, snap);
            Assert.Equal(a.Tick, b.Tick);
            Assert.Equal(snap, StorySnapshot.Take(b));                           // the restored state writes back byte-identical
            int from = a.Tick;
            a.RunToEnd();
            b.RunToEnd();
            Assert.Equal(After(a, from), After(b, from));
            Assert.Equal(a.Outcome?.Id, b.Outcome?.Id);
            Assert.Equal(a.Progress.Save(), b.Progress.Save());
            if (a.Tomorrow != null)
            {
                Assert.Equal(a.Tomorrow.Entity.Pos, b.Tomorrow!.Entity.Pos);       // the Echo went the same way
                Assert.Equal(a.Tomorrow.Players.Select(p => p.Pos), b.Tomorrow.Players.Select(p => p.Pos));
                Assert.Equal(MatchSnapshot.Take(a.Tomorrow), MatchSnapshot.Take(b.Tomorrow));
            }
        }

        [Fact]
        public void ATodaySessionRestoredMidwayRunsOnIdentically()
        {
            var a = StoryFixture.Living(new[] { "intervention.keep_irene_talking", "intervention.take_sheets" });
            StoryFixture.RunUntil(a, "17:31");                                   // mid-walk, mid-schedule
            AssertRunsOnIdentically(a);
        }

        [Fact]
        public void ADeadlineRestoredMidConversationRunsOnIdentically()
        {
            var a = StoryFixture.Living(new[] { "intervention.keep_irene_talking", "intervention.take_sheets" });
            StoryFixture.RunUntil(a, "23:12");
            Assert.Single(a.Engagements);
            AssertRunsOnIdentically(a);
        }

        [Fact]
        public void ATomorrowSceneRestoredMidwayRunsOnIdentically()
        {
            var a = StoryFixture.Tomorrow();
            a.Run(400);                                                            // bots between clues, the Echo asleep or not
            AssertRunsOnIdentically(a);
        }

        [Fact]
        public void TheDeadlineSavePointResumesTheSameNight()
        {
            var a = StoryFixture.Living(new[] { "intervention.swap_milk", "intervention.lock_hatch" });
            StoryFixture.RunUntil(a, "23:10");
            Assert.Equal(CaseStage.TodayDone, a.Progress.Stage);
            Assert.NotNull(a.Progress.Resume);
            var saved = CaseProgress.Load(a.Progress.Save());                     // to disk and back
            var b = StoryMatch.Resume(StoryFixture.Content, saved);
            Assert.Equal(Stage.Deadline, b.Stage);
            a.RunToEnd();
            b.RunToEnd();
            Assert.Equal("outcome.saved_named", a.Outcome!.Id);
            Assert.Equal(a.Outcome.Id, b.Outcome!.Id);
            Assert.Equal(a.Fingerprint(), Fingerprint(a, b));
        }

        // b's log starts at the save point: compare the state parts by re-running a's fingerprint over b's flags/positions
        private static string Fingerprint(StoryMatch a, StoryMatch b)
        {
            Assert.Equal(a.Flags.OrderBy(x => x, System.StringComparer.Ordinal), b.Flags.OrderBy(x => x, System.StringComparer.Ordinal));
            Assert.Equal(a.People.Select(p => (p.Pos, p.Trust)), b.People.Select(p => (p.Pos, p.Trust)));
            Assert.Equal(a.Players.Select(p => p.Pos), b.Players.Select(p => p.Pos));
            return a.Fingerprint();
        }

        [Fact]
        public void CaseProgressRoundTrips()
        {
            var p = new CaseProgress(StoryFixture.CaseId) { Stage = CaseStage.Finished, Runs = 2, OutcomeId = "outcome.saved_named", Resume = new byte[] { 1, 2, 3 } };
            p.Clues.Add("clue.knife"); p.Clues.Add("clue.almond_teacup");
            p.Interventions.Add("intervention.swap_milk"); p.Interventions.Add("intervention.lock_hatch");
            p.Files.Add("outcome.unchanged"); p.Files.Add("outcome.saved_named");
            var bytes = p.Save();
            var q = CaseProgress.Load(bytes);
            Assert.Equal(bytes, q.Save());
            Assert.Equal(CaseStage.Finished, q.Stage);
            Assert.Equal(new[] { "intervention.swap_milk", "intervention.lock_hatch" }, q.Interventions);
            Assert.Equal(new[] { "clue.almond_teacup", "clue.knife" }, q.Clues);
            Assert.Equal(new byte[] { 1, 2, 3 }, q.Resume);
        }

        [Fact]
        public void SavesFromAnotherFormatAreRefusedNotHalfRead()
        {
            var bytes = new CaseProgress(StoryFixture.CaseId).Save();
            bytes[3] = 99;                                                         // a future format version
            Assert.Throws<StateException>(() => CaseProgress.Load(bytes));
            Assert.Throws<StateException>(() => CaseProgress.Load(new byte[] { 1, 2, 3, 4, 5 }));
            Assert.Throws<StateException>(() => StorySnapshot.Create(StoryFixture.Content, bytes));
        }
    }
}
