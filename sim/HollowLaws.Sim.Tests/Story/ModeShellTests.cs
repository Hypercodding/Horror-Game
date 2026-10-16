using System.Linq;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.State;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>The mode shell's rules (P3): the drawer's file status and actions, the desk phone and paper, the case text
    /// loaded beside the case, and the replica restore the online stage uses.</summary>
    public class ModeShellTests
    {
        private static CaseDef Case => StoryFixture.Content.Scenarios[StoryFixture.CaseId];
        private static StoryTextDef? Text => StoryFixture.Content.StoryTexts.TryGetValue(StoryFixture.CaseId, out var t) ? t : null;

        [Fact]
        public void TheCaseTextLoadsBesideTheCaseAndIsNotACase()
        {
            Assert.NotNull(Text);
            Assert.Equal("scenario_text.case1_kitchen_2b", Text!.Id);
            Assert.DoesNotContain(StoryFixture.Content.Scenarios.Keys, k => k.StartsWith("scenario_text."));
            Assert.Contains(Text.Calls, c => c.Kind == "call");
        }

        [Fact]
        public void FileStatusAndActionsFollowTheStages()
        {
            Assert.Equal(FileStatus.Unopened, CaseFiles.Status(null));
            Assert.Equal(new[] { FileAction.Begin }, CaseFiles.Actions(null));
            var p = new CaseProgress(StoryFixture.CaseId) { Stage = CaseStage.TomorrowDone };
            Assert.Equal(FileStatus.TomorrowDone, CaseFiles.Status(p));
            Assert.Equal(FileAction.Continue, CaseFiles.Actions(p)[0]);
            Assert.Equal(Stage.Today, CaseFiles.Start(FileAction.Continue).Stage);
            p.Stage = CaseStage.TodayDone;
            p.Resume = new byte[] { 1 };
            Assert.Equal(FileAction.ContinueDeadline, CaseFiles.Actions(p)[0]);
            Assert.Equal(FileAction.Continue, CaseFiles.Actions(p, online: true)[0]);          // online: a stage starts fresh
            var s = CaseFiles.Start(FileAction.ContinueDeadline);
            Assert.True(s.Resume);
            p.Stage = CaseStage.Finished;
            Assert.Equal(new[] { FileAction.ReplayFromToday, FileAction.ReplayTomorrow }, CaseFiles.Actions(p));
            Assert.Equal(Stage.Tomorrow, CaseFiles.Start(FileAction.ReplayTomorrow).Stage);
        }

        [Fact]
        public void LaterCasesOpenOnlyAfterTheOneBefore()
        {
            var c2 = new CaseDef { Id = "scenario.two", CaseNumber = 2 };
            var all = new[] { Case, c2 };
            Assert.True(CaseFiles.Unlocked(Case, all, _ => null));
            Assert.False(CaseFiles.Unlocked(c2, all, _ => null));
            var done = new CaseProgress(StoryFixture.CaseId) { Stage = CaseStage.Finished };
            Assert.True(CaseFiles.Unlocked(c2, all, id => id == StoryFixture.CaseId ? done : null));
            Assert.Equal(new[] { Case.Id, "scenario.two" }, CaseFiles.InOrder(new[] { c2, Case }).Select(c => c.Id));
        }

        [Fact]
        public void TheOpeningCallRingsUntilHeardThenOnlyOutcomesRing()
        {
            var log = new DeskLog();
            var ring = CaseDesk.Ringing(Case, Text, null, log);
            Assert.True(ring.HasValue);
            Assert.Equal("call", ring!.Value.Call.Kind);
            Assert.True(CaseDesk.OpeningPending(Case, Text, null, log));
            foreach (var c in Text!.Calls.Where(c => c.Kind == "call")) log.MarkHeard(c.Id);
            Assert.Null(CaseDesk.Ringing(Case, Text, null, log));
            var p = new CaseProgress(StoryFixture.CaseId) { Stage = CaseStage.TomorrowDone };
            Assert.Null(CaseDesk.Ringing(Case, Text, p, log));                                  // nothing mid-case
            Assert.Null(CaseDesk.Paper(Case, Text, p));
        }

        [Fact]
        public void EveryOutcomeLeavesItsVoicemailAndItsPaper()
        {
            foreach (var o in Case.Outcomes)
            {
                var p = new CaseProgress(StoryFixture.CaseId) { Stage = CaseStage.Finished, OutcomeId = o.Id, Runs = 1 };
                p.Files.Add(o.Id);
                var log = new DeskLog();
                var ring = CaseDesk.Ringing(Case, Text, p, log);
                Assert.True(ring.HasValue, o.Id);
                Assert.Equal(o.Voicemail, ring!.Value.Call.Id);
                Assert.Equal(o.Id, ring.Value.Outcome);
                Assert.NotEmpty(ring.Value.Call.Lines);                                         // text, or the placeholder
                log.MarkHeard(ring.Value.Key);
                Assert.Null(CaseDesk.Ringing(Case, Text, p, log));
                var paper = CaseDesk.Paper(Case, Text, p)!;
                var written = Text?.Paper(o.Id);
                Assert.Equal(written != null ? written.Headline : o.Headline, paper.Headline);
                Assert.Equal(o.Photo, paper.Photo);
                Assert.Equal(o.Voicemail, CaseDesk.Messages(Case, Text, p, log)[0].Call.Id);
                p.Runs = 2;                                                                    // the same outcome on a replay: a new message
                Assert.True(CaseDesk.Ringing(Case, Text, p, log).HasValue);
            }
        }

        [Fact]
        public void TwoDifferentOutcomesHeadlineDiffers()
        {
            var a = CaseDesk.Paper(Case, Text, new CaseProgress(StoryFixture.CaseId) { Stage = CaseStage.Finished, OutcomeId = "outcome.two_bodies" })!;
            var b = CaseDesk.Paper(Case, Text, new CaseProgress(StoryFixture.CaseId) { Stage = CaseStage.Finished, OutcomeId = "outcome.wrong_man" })!;
            Assert.NotEqual(a.Headline, b.Headline);
        }

        [Fact]
        public void TheBetweenStagesCallRingsAfterTomorrowAndKnowsIfYouLooked()
        {
            var log = new DeskLog();
            foreach (var c in Text!.Calls.Where(c => c.Kind == "call" && c.When == "before_case")) log.MarkHeard(c.Id);
            var p = new CaseProgress(StoryFixture.CaseId) { Stage = CaseStage.TomorrowDone };
            var ring = CaseDesk.Ringing(Case, Text, p, log);
            Assert.True(ring.HasValue);
            Assert.Equal("after_tomorrow", ring!.Value.Call.When);
            Assert.Null(ring.Value.Call.IfClue);
            Assert.True(CaseDesk.OpeningPending(Case, Text, p, log));                          // CONTINUE waits for it
            p.Clues.Add("clue.under_bed");
            var looked = CaseDesk.Ringing(Case, Text, p, log)!.Value;
            Assert.Equal("clue.under_bed", looked.Call.IfClue);
            Assert.NotEqual(ring.Value.Call.Id, looked.Call.Id);
            log.MarkHeard(looked.Key);
            Assert.Null(CaseDesk.Ringing(Case, Text, p, log));
            p.Stage = CaseStage.TodayDone;                                                     // nothing else rings mid-case
            Assert.Null(CaseDesk.Ringing(Case, Text, p, log));
        }

        [Fact]
        public void TheWordsForTheHudLoad()
        {
            Assert.Contains(Case.Clues, c => c.Document != null && c.Document.Lines.Count > 0);
            Assert.Contains(Case.People.SelectMany(p => p.Dialogue).SelectMany(d => d.Choices), ch => !string.IsNullOrEmpty(ch.Reply));
            Assert.NotEmpty(Case.Cues);
            Assert.All(Case.Stages.Tomorrow.Echoes, e => Assert.NotNull(Case.Cue(e.Presentation)));
        }

        [Fact]
        public void MissingTextFallsBackToAPlaceholder()
        {
            var c = CaseDesk.CallText(null, "vm.nothing", "voicemail");
            Assert.Equal("vm.nothing", c.Id);
            Assert.Contains("vm.nothing", c.Lines[0].Text);
        }

        [Fact]
        public void TheDeskLogRoundTrips()
        {
            var log = new DeskLog();
            log.MarkHeard("call.case1.opening");
            log.MarkHeard(CaseDesk.VoicemailKey("vm.case1.silence", 3));
            var back = DeskLog.Load(log.Save());
            Assert.Equal(log.Heard, back.Heard);
            Assert.Empty(DeskLog.Load(null).Heard);
            Assert.Throws<StateException>(() => DeskLog.Load(new byte[] { 1, 2, 3, 4 }));
        }

        [Fact]
        public void AReplicaRestoredInPlaceMatchesTheHost()
        {
            var host = StoryFixture.Living(new[] { "intervention.swap_milk" });
            var replica = StoryFixture.Living(new[] { "intervention.swap_milk" });
            StoryFixture.RunUntil(host, "22:50");
            var snap = StorySnapshot.Take(host);
            StorySnapshot.Restore(replica, snap, 0, snap.Length);
            Assert.Equal(host.Tick, replica.Tick);
            Assert.Equal(snap, StorySnapshot.Take(replica));
            Assert.Equal(host.People.Select(p => p.Pos), replica.People.Select(p => p.Pos));

            var tomorrowHost = StoryFixture.Tomorrow();
            tomorrowHost.Run(200);
            var t = StorySnapshot.Take(tomorrowHost);
            Assert.Throws<StateException>(() => StorySnapshot.Restore(replica, t, 0, t.Length));   // another kind of session
            var tomorrowReplica = StoryFixture.Tomorrow();
            StorySnapshot.Restore(tomorrowReplica, t, 0, t.Length);
            Assert.Equal(t, StorySnapshot.Take(tomorrowReplica));
            Assert.Equal(Stage.Tomorrow, StorySnapshot.PeekOptions(t, 0, t.Length).Stage);
        }

        [Fact]
        public void TheCaseRunsOnTheRealHarrowCourtMap()
        {
            var content = ContentLoader.Load();
            var today = new StoryMatch(content, new StoryOptions { Stage = Stage.Today, Humans = 1, Bots = 0 }, StoryFixture.AllClues());
            Assert.Equal("map.harrow_court", today.Map.Def.Id);
            today.Run(400);
            var tomorrow = new StoryMatch(content, new StoryOptions { Stage = Stage.Tomorrow, Humans = 1, Bots = 0 });
            tomorrow.Run(200);
            Assert.Equal(200, tomorrow.Tick);
        }
    }
}
