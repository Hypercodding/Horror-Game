using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>
    /// The Wardens at the time jump (18:00 -> 23:10, D-24): nobody stands five hours in someone's kitchen. Every Warden is
    /// put on the stair landing of their floor, nobody reacts to them for it, a chase ends, and the phone has a moment
    /// to follow before its inputs count again.
    /// </summary>
    public class TimeJumpTests
    {
        private static StoryMatch Human(int humans = 1) => StoryFixture.Living(bots: 0, humans: humans);

        /// <summary>Hold a Warden at a point until the last tick of the afternoon.</summary>
        private static void HoldToTheLastAfternoonTick(StoryMatch m, string id, Vec2 at)
        {
            var p = m.PlayerById(id)!;
            p.Pos = p.PrevPos = at;
            while (m.Tick < m.Scenario.TodayTicks - 1)
            {
                m.SetInput(id, new PlayerInput { Pos = at });
                m.Step();
            }
        }

        [Fact]
        public void WardensArePutOnTheLandingOfTheirFloor()
        {
            var m = Human(2);
            var kitchen = StoryFixture.Center(m, "room.2b_kitchen");
            var laundry = StoryFixture.Center(m, "room.laundry");
            m.PlayerById("p2")!.Pos = m.PlayerById("p2")!.PrevPos = laundry;
            HoldToTheLastAfternoonTick(m, "p1", kitchen);
            m.SetInput("p2", new PlayerInput { Pos = laundry });
            m.Step();                                                              // 17:59 -> 23:10
            Assert.Equal(Stage.Deadline, m.Stage);
            Assert.Equal("room.2_stair", m.RoomIdOf(m.PlayerById("p1")!.Pos));     // the case floor's landing
            Assert.Equal("room.b_stair", m.RoomIdOf(m.PlayerById("p2")!.Pos));     // the basement's
            Assert.True(StoryFixture.Has(m, "placed", "p1", "room.2_stair"));
            Assert.True(StoryFixture.Has(m, "placed", "p2", "room.b_stair"));
            Assert.NotEqual(m.PlayerById("p1")!.Pos, m.PlayerById("p2")!.Pos);
            Assert.False(m.Map.Blocked(m.PlayerById("p1")!.Pos));
            // "placed" comes before the jump's own event, so a phone can teleport its Warden as the night comes up
            var placed = m.Events.FindIndex(e => e.Kind == "placed");
            Assert.True(placed < m.Events.FindIndex(e => e.Kind == "time_jump"));
        }

        [Fact]
        public void NobodyReactsToAWardenAtTheJump()
        {
            var m = Human();
            HoldToTheLastAfternoonTick(m, "p1", StoryFixture.Center(m, "room.2b_kitchen"));
            var irene = m.Person("person.irene_vale");
            int trust = irene.Trust;
            int mark = m.Events.Count;
            m.Step();
            // Irene is in her kitchen at 23:10 and the Warden is not: no notice, no trust lost, nobody saw anything
            Assert.Equal("room.2b_kitchen", m.RoomIdOf(irene.Pos));
            Assert.DoesNotContain(m.Events.Skip(mark), e => e.Kind == "noticed" || e.Kind == "trust");
            Assert.Equal(trust, irene.Trust);
            // and standing still on the landing for a while after it, still nothing from her
            StoryFixture.HoldAt(m, "p1", m.PlayerById("p1")!.Pos, "23:12");
            Assert.DoesNotContain(m.Events.Skip(mark), e => e.Kind == "noticed" && e.Actor == "person.irene_vale");
        }

        [Fact]
        public void AChaseEndsAtTheJump()
        {
            var m = Human();
            var harker = m.Person("person.dennis_harker");
            var p = m.PlayerById("p1")!;
            while (m.Tick < m.Scenario.TodayTicks - 1) { m.SetInput("p1", new PlayerInput { Pos = p.Pos }); m.Step(); }
            p.Carrying.Add("story.contact_sheets");
            m.Flags.Add("sheets_taken");
            m.Flags.Add("harker_searching");
            harker.Pos = StoryFixture.Center(m, "room.2_corridor");               // out on his search, on your trail
            harker.HuntTarget = "p1";
            m.Step();
            Assert.True(StoryFixture.Has(m, "hunt_end", "person.dennis_harker", "time_jump"));
            Assert.Null(harker.HuntTarget);
            Assert.Equal("room.3d_darkroom", m.RoomIdOf(harker.Pos));              // back where the night has him
            Assert.True(m.HasFlag("harker_searching"));                            // still looking (the outcomes depend on it)
            Assert.False(StoryFixture.Has(m, "caught"));
        }

        [Fact]
        public void APhoneHasASecondToFollowItsWardenAfterTheJump()
        {
            var m = Human();
            var stood = StoryFixture.Center(m, "room.2b_kitchen");
            HoldToTheLastAfternoonTick(m, "p1", stood);
            m.Step();
            var landing = m.PlayerById("p1")!.Pos;
            for (int i = 0; i < StoryMatch.JumpInputHoldTicks - 1; i++)
            {
                m.SetInput("p1", new PlayerInput { Pos = stood });                 // a phone still sending the old place
                m.Step();
            }
            Assert.Equal(landing, m.PlayerById("p1")!.Pos);
            StoryFixture.HoldAt(m, "p1", landing, "23:11");                       // then it follows, and moves it again
            m.SetInput("p1", new PlayerInput { Pos = new Vec2(landing.X, landing.Y - 0.5f, landing.Floor) });
            m.Step();
            Assert.NotEqual(landing, m.PlayerById("p1")!.Pos);
        }

        [Fact]
        public void TheJumpStillSavesAndResumesWithEveryonePlaced()
        {
            var m = Human();
            HoldToTheLastAfternoonTick(m, "p1", StoryFixture.Center(m, "room.2b_kitchen"));
            m.Step();
            var saved = m.Progress.Resume!;
            var r = StorySnapshot.Create(StoryFixture.Content, saved);
            Assert.Equal(m.PlayerById("p1")!.Pos, r.PlayerById("p1")!.Pos);
            Assert.Equal(m.PlayerById("p1")!.HoldInputUntilTick, r.PlayerById("p1")!.HoldInputUntilTick);
        }
    }
}
