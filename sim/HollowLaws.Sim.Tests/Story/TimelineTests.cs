using System.Linq;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>The authored truth fires on time, in order, only when its flags and its actor allow.</summary>
    public class TimelineTests
    {
        private static string[] TimelineOf(StoryMatch m) =>
            m.Events.Where(e => e.Kind == "timeline").Select(e => e.Actor!).ToArray();

        [Fact]
        public void TheUnchangedNightFollowsTheAuthoredTruth()
        {
            var m = StoryFixture.Living(bots: 1);
            m.RunToEnd();
            Assert.Equal(new[]
            {
                "event.lift_down", "event.nurse_leaves", "event.pryces_argue_1", "event.door_upstairs", "event.irene_home",
                "event.school_out", "event.irene_radio", "event.piano", "event.rook_sees_harker",
                "event.milk_poisoned", "event.cistern", "event.pryces_argue_2", "event.lobby_phone", "event.lift_up", "event.baby_cries",
                "event.hoover_3a", "event.harker_checks_milk", "event.pryces_argue_3", "event.home_from_work",
                "event.tea_drunk", "event.irene_poisoned",
                "event.collapse", "event.harker_via_dumbwaiter", "event.irene_killed", "event.photos_taken",
                "event.martin_arrives", "event.martin_finds_body",
            }, TimelineOf(m));
            Assert.Equal("outcome.unchanged", m.Outcome!.Id);
        }

        [Fact]
        public void EventsFireAtTheirStoryTime()
        {
            var m = StoryFixture.Living(bots: 1);
            m.RunToEnd();
            int Tick(string id) => m.Events.First(e => e.Kind == "timeline" && e.Actor == id).Tick;
            Assert.Equal(m.Scenario.TickAt("16:30"), Tick("event.piano"));
            Assert.Equal(m.Scenario.TickAt("23:15"), Tick("event.tea_drunk"));
            Assert.Equal(m.Scenario.TickAt("23:20"), Tick("event.collapse"));
            Assert.Equal(m.Scenario.TickAt("23:31"), Tick("event.martin_arrives"));
        }

        [Fact]
        public void APoisoningWaitsForHarkerInTheLaundry()
        {
            var m = StoryFixture.Living(bots: 1);
            StoryFixture.RunUntil(m, "16:00");
            m.Person("person.dennis_harker").OverrideRoom = "room.3d_darkroom";      // he never goes down today
            StoryFixture.RunUntil(m, "18:00");
            Assert.False(m.HasFlag("milk_poisoned"));
            Assert.False(m.Fired("event.milk_poisoned"));
        }

        [Fact]
        public void FlagsSetByOneEventAreSeenByTheNextInTheSameTick()
        {
            var m = StoryFixture.Living(bots: 1);
            m.RunToEnd();
            var drunk = m.Events.First(e => e.Actor == "event.tea_drunk");
            var poisoned = m.Events.First(e => e.Actor == "event.irene_poisoned");
            Assert.Equal(drunk.Tick, poisoned.Tick);
        }

        [Fact]
        public void ALockedHatchSendsHarkerByTheStairsPastMrsRook()
        {
            var m = StoryFixture.Living(bots: 1);
            m.Flags.Add("hatch_locked");
            m.RunToEnd();
            Assert.False(m.Fired("event.harker_via_dumbwaiter"));
            Assert.True(m.Fired("event.harker_via_stairs"));
            Assert.True(StoryFixture.Has(m, "witnessed", "person.dorothy_rook", "event.harker_via_stairs"));
            Assert.Equal("outcome.dead_killer_named", m.Outcome!.Id);
        }

        [Fact]
        public void MartinIsOffsiteUntilHeComesHome()
        {
            var m = StoryFixture.Living(bots: 1);
            var martin = m.Person("person.martin_vale");
            StoryFixture.RunUntil(m, "23:30");
            Assert.True(martin.Offsite);
            StoryFixture.RunUntil(m, "23:33");
            Assert.False(martin.Offsite);
            Assert.Equal(3, martin.Pos.Floor);                                    // on the case floor, heading for the kitchen
        }

        [Fact]
        public void TodayEndsAt1800AndTheDeadlineBeginsAt2310()
        {
            var m = StoryFixture.Living(bots: 1);
            StoryFixture.RunUntil(m, "17:59");
            Assert.Equal(Stage.Today, m.Stage);
            Assert.Equal("17:59", m.Clock);
            Assert.Equal("afternoon", m.Light);
            Assert.False(StoryFixture.Has(m, "time_jump"));
            StoryFixture.RunUntil(m, "23:10");
            Assert.Equal(Stage.Deadline, m.Stage);
            Assert.Equal("23:10", m.Clock);
            Assert.Equal("night", m.Light);
            Assert.True(StoryFixture.Has(m, "time_jump", "story", "18:00 23:10"));
            Assert.True(StoryFixture.Has(m, "stage", "story", "deadline"));
            var jump = m.Events.First(e => e.Kind == "time_jump");
            Assert.Equal(m.Scenario.TodayTicks, jump.Tick);
            Assert.True(m.Events.IndexOf(jump) < m.Events.FindIndex(e => e.Kind == "stage" && e.Detail == "deadline"));
        }

        /// <summary>At the jump each person is where the night has them at 23:10: Irene in her kitchen, Harker in his
        /// darkroom, the porter most of the way round his eleven o'clock round (on 3), Martin still at the docks.</summary>
        [Fact]
        public void TheJumpPutsEveryoneWhereTheNightHasThem()
        {
            var m = StoryFixture.Living(bots: 0, humans: 1);
            while (m.Tick < m.Scenario.TodayTicks - 1) m.Step();                    // the last tick of the afternoon
            Assert.Equal("17:59", m.Clock);
            Assert.Equal("room.2b_living", m.RoomIdOf(m.Person("person.irene_vale").Pos));
            Assert.Equal("room.lobby", m.RoomIdOf(m.Person("person.ade_okafor").Pos));
            var p1 = m.PlayerById("p1")!.Pos;
            m.Step();                                                              // 17:59 -> 23:10
            Assert.Equal(m.Scenario.TodayTicks, m.Tick);
            Assert.Equal("23:10", m.Clock);
            Assert.Equal("room.2b_kitchen", m.RoomIdOf(m.Person("person.irene_vale").Pos));
            Assert.Equal("room.3d_darkroom", m.RoomIdOf(m.Person("person.dennis_harker").Pos));
            Assert.Equal("room.3_corridor", m.RoomIdOf(m.Person("person.ade_okafor").Pos));
            Assert.True(m.Person("person.martin_vale").Offsite);
            Assert.NotEqual(p1, m.PlayerById("p1")!.Pos);                        // the Warden is put on the landing
            Assert.Equal("room.lobby", m.RoomIdOf(m.PlayerById("p1")!.Pos));        // on the ground floor: the lobby
        }

        /// <summary>What was done in the afternoon still holds at night: a pint swapped before six saves her at 23:15.</summary>
        [Fact]
        public void AnAfternoonSwapStillSavesHerAtNight()
        {
            var m = StoryFixture.Living(new[] { "intervention.swap_milk" }, bots: 1);
            StoryFixture.RunUntil(m, "18:00");
            Assert.Equal(Stage.Deadline, m.Stage);
            Assert.True(m.HasFlag("milk_swapped"));                               // done in Today
            Assert.True(m.Done.Single().Tick < m.Scenario.TodayTicks);
            m.RunToEnd();
            Assert.True(m.Fired("event.tea_drunk"));
            Assert.False(m.Fired("event.irene_poisoned"));
            Assert.Equal("outcome.saved_harker_free", m.Outcome!.Id);
        }
    }
}
