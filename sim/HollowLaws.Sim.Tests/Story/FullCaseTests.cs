using System.Linq;
using HollowLaws.Sim.Story;
using Xunit;
using Xunit.Abstractions;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>P1's "done when": case 1 plays headless end to end with bots, Tomorrow -> Today -> Deadline -> outcome.</summary>
    public class FullCaseTests
    {
        private readonly ITestOutputHelper _out;
        public FullCaseTests(ITestOutputHelper output) { _out = output; }

        private static (StoryMatch tomorrow, StoryMatch living) PlayCase(int bots, ulong seed, params string[] plan)
        {
            var t = StoryFixture.Tomorrow(bots: bots, seed: seed);
            t.RunToEnd();
            var saved = CaseProgress.Load(t.Progress.Save());                    // the stage-end save, through bytes
            var l = StoryFixture.Living(plan.Select(p => "intervention." + p), bots: bots, seed: seed, progress: saved);
            l.RunToEnd();
            return (t, l);
        }

        [Fact]
        public void Case1PlaysHeadlessEndToEndWithBots()
        {
            var (t, l) = PlayCase(2, 7, "swap_milk", "lock_hatch");
            Assert.True(StoryFixture.Has(t, "stage_end", "tomorrow", "left"));
            Assert.Equal("outcome.saved_named", l.Outcome!.Id);
            Assert.True(l.Outcome.Best);
            Assert.Equal(CaseStage.Finished, l.Progress.Stage);
            Assert.Equal(1, l.Progress.Runs);
            Assert.Contains("outcome.saved_named", l.Progress.Files);
            Assert.Equal(new[] { "intervention.lock_hatch", "intervention.swap_milk" }, l.Progress.Interventions);
            _out.WriteLine($"tomorrow: {t.Progress.Clues.Count} clues in {t.Tick / 20} s; outcome {l.Outcome.Id}: {l.Outcome.Headline}");
        }

        [Fact]
        public void TheWholeCaseIsDeterministic()
        {
            var (t1, l1) = PlayCase(2, 11, "keep_irene_talking", "take_sheets");
            var (t2, l2) = PlayCase(2, 11, "keep_irene_talking", "take_sheets");
            Assert.Equal(t1.Fingerprint(), t2.Fingerprint());
            Assert.Equal(l1.Fingerprint(), l2.Fingerprint());
            Assert.Equal(l1.Progress.Save(), l2.Progress.Save());
            Assert.Equal("outcome.saved_sheets", l1.Outcome!.Id);
        }

        [Fact]
        public void ASoloBotCanPlayTheWholeCase()
        {
            var (t, l) = PlayCase(1, 3, "lock_hatch", "swap_milk");
            Assert.True(t.Progress.Clues.Count > 0);
            Assert.Equal("outcome.saved_named", l.Outcome!.Id);
        }

        [Fact]
        public void ReplayingFromTodayAddsAFileToTheDrawer()
        {
            var (_, first) = PlayCase(2, 5);
            Assert.Equal("outcome.unchanged", first.Outcome!.Id);
            var replay = StoryFixture.Living(new[] { "intervention.swap_milk", "intervention.lock_hatch", "intervention.tell_porter" }, bots: 3, progress: first.Progress);
            replay.RunToEnd();
            Assert.Equal("outcome.saved_arrested", replay.Outcome!.Id);
            Assert.Equal(2, replay.Progress.Runs);
            Assert.Equal(new[] { "outcome.saved_arrested", "outcome.unchanged" }, replay.Progress.Files);
        }

        [Fact]
        public void WithoutTomorrowsCluesTheBotsCannotChangeTheNight()
        {
            var l = StoryFixture.Living(new[] { "intervention.swap_milk", "intervention.lock_hatch" }, progress: new CaseProgress(StoryFixture.CaseId));
            l.RunToEnd();
            Assert.Empty(l.Done);
            Assert.Equal("outcome.unchanged", l.Outcome!.Id);
            Assert.True(StoryFixture.Has(l, "bot_gave_up"));
        }
    }
}
