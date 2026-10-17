using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>
    /// Today (the afternoon, D-24) and the Deadline on the real Harrow Court map, not the fixture: the bots can still play
    /// each plan of the docs/tomorrow/sim.md table across the time jump and reach its outcome.
    /// </summary>
    public class HarrowTodayTests
    {
        private static StoryMatch OnHarrow(params string[] plan) =>
            new StoryMatch(StoryFixture.Content, new StoryOptions
            {
                Seed = 1, MapId = "map.harrow_court", Stage = Stage.Today, Bots = 2,
                BotPlan = plan.Select(p => "intervention." + p).ToList(),
            }, StoryFixture.AllClues());

        [Theory]
        [InlineData("outcome.unchanged")]
        [InlineData("outcome.saved_harker_free", "swap_milk")]
        [InlineData("outcome.dead_killer_named", "lock_hatch")]
        [InlineData("outcome.saved_named", "swap_milk", "lock_hatch")]
        [InlineData("outcome.saved_sheets", "keep_irene_talking", "take_sheets")]
        [InlineData("outcome.saved_arrested", "swap_milk", "lock_hatch", "tell_porter")]
        [InlineData("outcome.saved_harker_free", "keep_irene_talking")]
        [InlineData("outcome.wrong_man", "tell_porter")]
        [InlineData("outcome.dead_sheets_kept", "take_sheets")]
        [InlineData("outcome.two_bodies", "bring_martin_early")]
        [InlineData("outcome.killer_arrested_too_late", "lock_hatch", "tell_porter")]
        [InlineData("outcome.saved_sheets", "swap_milk", "take_sheets")]
        [InlineData("outcome.saved_named", "keep_irene_talking", "lock_hatch")]
        public void ThePlansStillWorkAcrossTheJump(string outcome, params string[] plan)
        {
            if (!StoryFixture.Content.Maps.ContainsKey("map.harrow_court")) return;
            var m = OnHarrow(plan);
            m.RunToEnd();
            Assert.True(StoryFixture.Has(m, "time_jump", "story", "18:00 23:10"));
            Assert.DoesNotContain(m.Events, e => e.Kind == "bot_gave_up");
            Assert.Equal(outcome, m.Outcome!.Id);
        }
    }
}
