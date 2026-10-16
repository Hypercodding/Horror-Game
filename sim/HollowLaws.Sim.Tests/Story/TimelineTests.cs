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
                "event.nurse_leaves", "event.pryces_argue_1", "event.piano", "event.pryces_argue_2", "event.lobby_phone",
                "event.baby_cries", "event.milk_poisoned", "event.pryces_argue_3", "event.tea_drunk", "event.irene_poisoned",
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
            Assert.Equal(m.Scenario.TickAt("22:00"), Tick("event.piano"));
            Assert.Equal(m.Scenario.TickAt("23:15"), Tick("event.tea_drunk"));
            Assert.Equal(m.Scenario.TickAt("23:20"), Tick("event.collapse"));
            Assert.Equal(m.Scenario.TickAt("23:31"), Tick("event.martin_arrives"));
        }

        [Fact]
        public void APoisoningWaitsForHarkerInTheLaundry()
        {
            var m = StoryFixture.Living(bots: 1);
            StoryFixture.RunUntil(m, "22:30");
            m.Person("person.dennis_harker").OverrideRoom = "room.3d_darkroom";      // he never goes down tonight
            StoryFixture.RunUntil(m, "23:00");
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
        public void TheDeadlineBeginsAt2310()
        {
            var m = StoryFixture.Living(bots: 1);
            StoryFixture.RunUntil(m, "23:09");
            Assert.Equal(Stage.Today, m.Stage);
            StoryFixture.RunUntil(m, "23:10");
            Assert.Equal(Stage.Deadline, m.Stage);
            Assert.Equal("23:10", m.Clock);
            Assert.True(StoryFixture.Has(m, "stage", "story", "deadline"));
        }
    }
}
