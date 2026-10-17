using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>
    /// research/31 §4.3: every intervention path leads to its documented outcome, the best needs two compatible
    /// actions, and each intervention is only possible where and when the data says.
    /// </summary>
    public class InterventionTests
    {
        public static readonly string[] All =
            { "swap_milk", "lock_hatch", "keep_irene_talking", "tell_porter", "take_sheets", "bring_martin_early" };

        [Theory]
        [InlineData("", "outcome.unchanged")]
        [InlineData("swap_milk", "outcome.saved_harker_free")]
        [InlineData("lock_hatch", "outcome.dead_killer_named")]
        [InlineData("keep_irene_talking", "outcome.saved_harker_free")]
        [InlineData("tell_porter", "outcome.wrong_man")]
        [InlineData("take_sheets", "outcome.dead_sheets_kept")]
        [InlineData("bring_martin_early", "outcome.two_bodies")]
        [InlineData("swap_milk,lock_hatch", "outcome.saved_named")]
        [InlineData("keep_irene_talking,take_sheets", "outcome.saved_sheets")]
        [InlineData("swap_milk,take_sheets", "outcome.saved_sheets")]
        [InlineData("keep_irene_talking,lock_hatch", "outcome.saved_named")]
        [InlineData("lock_hatch,tell_porter", "outcome.killer_arrested_too_late")]
        [InlineData("swap_milk,lock_hatch,tell_porter", "outcome.saved_arrested")]
        [InlineData("swap_milk,bring_martin_early", "outcome.two_bodies")]
        public void EachPathLeadsToItsOutcome(string plan, string outcome)
        {
            var ids = plan.Length == 0 ? new string[0] : plan.Split(',').Select(x => "intervention." + x).ToArray();
            var m = StoryFixture.Living(ids);
            m.RunToEnd();
            foreach (var id in ids) Assert.Contains(m.Done, d => d.Id == id);        // the bots managed every step
            Assert.Equal(outcome, m.Outcome!.Id);
        }

        [Fact]
        public void NoSingleInterventionIsEnough()
        {
            foreach (var one in All)
            {
                var o = StoryFixture.Scenario.Outcome(StoryFixture.OutcomeOf(one));
                Assert.False(o.Best, one + " alone gave the best outcome " + o.Id);
            }
        }

        [Fact]
        public void EveryPairEndsInADocumentedOutcome()
        {
            var ids = new HashSet<string>(StoryFixture.Scenario.Def.Outcomes.Select(o => o.Id));
            var best = new List<string>();
            for (int i = 0; i < All.Length; i++)
                for (int j = i + 1; j < All.Length; j++)
                {
                    var o = StoryFixture.OutcomeOf(All[i], All[j]);
                    Assert.Contains(o, ids);
                    if (StoryFixture.Scenario.Outcome(o).Best) best.Add(All[i] + "+" + All[j]);
                }
            Assert.Contains("swap_milk+lock_hatch", best);                           // the design's two examples
            Assert.Contains("keep_irene_talking+take_sheets", best);
        }

        private static StoryMatch Human(CaseProgress? progress = null) =>
            StoryFixture.Living(bots: 0, humans: 1, progress: progress);

        [Fact]
        public void TooEarlyIsRefused()
        {
            var m = Human();
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.laundry"), "15:05");
            Assert.False(m.Intervene("p1", "intervention.swap_milk"));
            Assert.Equal("too early", m.LastRefusal);
        }

        [Fact]
        public void WithoutTheClueYouDoNotKnowToDoIt()
        {
            var m = Human(new CaseProgress(StoryFixture.CaseId));
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.2_stair"), "15:05");
            Assert.False(m.Intervene("p1", "intervention.lock_hatch"));
            Assert.StartsWith("you don't know enough", m.LastRefusal);
        }

        [Fact]
        public void TheWrongRoomIsRefusedAndTheRightOneWorksOnce()
        {
            var m = Human();
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.2_corridor"), "15:05");
            Assert.False(m.Intervene("p1", "intervention.lock_hatch"));
            Assert.Equal("not here", m.LastRefusal);
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.2_stair"), "15:06");
            Assert.True(m.Apply(new StoryCommand(StoryCommandKind.Intervene, "p1", "intervention.lock_hatch")));
            Assert.True(m.HasFlag("hatch_locked"));
            Assert.False(m.Intervene("p1", "intervention.lock_hatch"));
        }

        [Fact]
        public void YouCannotSwapTheMilkUnderHarkersNose()
        {
            var m = Human();
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.laundry"), "17:45");
            Assert.True(m.HasFlag("milk_poisoned"));
            Assert.False(m.Intervene("p1", "intervention.swap_milk"));
            Assert.Equal("Dennis Harker is right here", m.LastRefusal);
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.laundry"), "17:59");
            Assert.True(m.Intervene("p1", "intervention.swap_milk"));
        }

        [Fact]
        public void KeepingIreneTalkingNeedsHerTrust()
        {
            var m = Human();
            StoryFixture.RunUntil(m, "23:10");
            var irene = m.Person("person.irene_vale");
            StoryFixture.HoldAt(m, "p1", new Vec2(irene.Pos.X + 1f, irene.Pos.Y, irene.Pos.Floor), "23:11");
            Assert.False(m.Intervene("p1", "intervention.keep_irene_talking"));
            Assert.Equal("Irene Vale doesn't trust you enough", m.LastRefusal);
            irene.Trust = 2;
            Assert.True(m.Intervene("p1", "intervention.keep_irene_talking"));
            Assert.True(m.HasFlag("irene_engaged"));
        }

        [Fact]
        public void AConversationEndsWhenYouWalkAway()
        {
            var m = Human();
            StoryFixture.RunUntil(m, "23:10");
            var irene = m.Person("person.irene_vale");
            irene.Trust = 2;
            StoryFixture.HoldAt(m, "p1", new Vec2(irene.Pos.X + 1f, irene.Pos.Y, irene.Pos.Floor), "23:11");
            Assert.True(m.Intervene("p1", "intervention.keep_irene_talking"));
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.2_corridor"), "23:13");
            Assert.False(m.HasFlag("irene_engaged"));
            Assert.True(StoryFixture.Has(m, "engage_end", "p1", "intervention.keep_irene_talking walked away"));
            m.RunToEnd();
            Assert.True(m.Fired("event.tea_drunk"));                                 // she made her tea after all
        }

        [Fact]
        public void IreneSeesYouLockingHerHatchAndTrustsYouLess()
        {
            var m = Human();
            StoryFixture.RunUntil(m, "23:10");                                       // the jump puts her in her kitchen
            var irene = m.Person("person.irene_vale");
            Assert.Equal("room.2b_kitchen", m.RoomIdOf(irene.Pos));
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.2b_kitchen"), "23:11");
            Assert.Equal(-1, irene.Trust);                                           // noticed in her kitchen
            Assert.True(m.Intervene("p1", "intervention.lock_hatch"));
            Assert.Equal(-2, irene.Trust);                                           // and seen doing it
        }

        [Fact]
        public void TakingTheSheetsPutsThemInYourHands()
        {
            var m = Human();
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.3d_darkroom"), "17:36");      // Harker is down in the laundry
            Assert.True(m.Intervene("p1", "intervention.take_sheets"));
            Assert.True(m.PlayerById("p1")!.Carries("story.contact_sheets"));
            Assert.True(m.HasFlag("sheets_taken"));
        }
    }
}
