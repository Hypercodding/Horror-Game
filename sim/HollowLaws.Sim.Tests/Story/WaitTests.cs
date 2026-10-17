using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>
    /// Letting the afternoon run on (StoryCommandKind.Wait): deterministic, the same as standing still, only in Today,
    /// only when nobody needs the Wardens, and with several people only when everyone in play asks.
    /// </summary>
    public class WaitTests
    {
        private static StoryMatch Humans(int n = 1) => StoryFixture.Living(bots: 0, humans: n);

        private static StoryCommand WaitCmd(string id, string? arg) => new StoryCommand(StoryCommandKind.Wait, id, arg);

        [Fact]
        public void SoloTheClockRunsOnInOneStep()
        {
            var m = Humans();
            m.Step();
            Assert.True(m.Apply(WaitCmd("p1", "+8")));
            Assert.True(StoryFixture.Has(m, "wait_start", "story", "15:00 15:08"));
            m.Step();                                                              // the whole wait, tick by tick, in one call
            Assert.Equal("15:08", m.Clock);
            Assert.Equal(m.Scenario.TickAt("15:08"), m.Tick);
            Assert.True(StoryFixture.Has(m, "wait_end", "story", "15:08 reached"));
            Assert.Equal(-1, m.WaitTargetTick);
        }

        [Fact]
        public void WaitingIsTheSameAsStandingStill()
        {
            var a = Humans();
            var b = Humans();
            a.Step(); b.Step();
            Assert.True(a.Wait("p1", "15:08"));
            a.Step();
            while (b.Tick < a.Tick) b.Step();                                       // nobody moves: no input at all
            Assert.Equal(a.Tick, b.Tick);
            Assert.Equal(b.Flags.OrderBy(f => f), a.Flags.OrderBy(f => f));
            for (int i = 0; i < a.People.Count; i++)
            {
                Assert.Equal(b.People[i].Pos, a.People[i].Pos);
                Assert.Equal(b.People[i].Trust, a.People[i].Trust);
            }
            Assert.Equal(b.PlayerById("p1")!.Pos, a.PlayerById("p1")!.Pos);
            string Story(StoryMatch m) => string.Join(",", m.Events.Where(e => !e.Kind.StartsWith("wait_")).Select(e => e.Tick + e.Kind + e.Actor));
            Assert.Equal(Story(b), Story(a));
        }

        [Fact]
        public void ItStopsWhenSomeoneNoticesYou()
        {
            var m = Humans();
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.lobby"), "15:40");    // the porter is on his round
            Assert.True(m.Wait("p1", "+30"));
            m.Step();
            var end = m.Events.Last(e => e.Kind == "wait_end");
            Assert.Contains("noticed person.", end.Detail);                          // the porter back, or Irene in from school
            Assert.True(m.Minute < StoryTime.Parse("16:10"));
            Assert.True(m.Minute >= StoryTime.Parse("15:45"));
        }

        [Fact]
        public void ItNeverRunsPastTheEndOfTodayAndAtMostHalfAnHour()
        {
            var m = Humans();
            Assert.Equal(StoryTime.Parse("15:30"), m.WaitMinute("+45"));
            Assert.Equal(StoryTime.Parse("15:30"), m.WaitMinute("16:30"));
            StoryFixture.RunUntil(m, "17:50");
            Assert.Equal(StoryTime.Parse("18:00"), m.WaitMinute("+30"));
            var p = m.PlayerById("p1")!;
            p.Pos = p.PrevPos = StoryFixture.Center(m, "room.g2_lounge");            // where nobody comes by
            Assert.True(m.Wait("p1", "+30"));
            m.Step();
            Assert.Equal(Stage.Deadline, m.Stage);                                   // waiting to 18:00 is waiting for the jump
            Assert.Equal("23:10", m.Clock);
            Assert.Single(m.Events, e => e.Kind == "wait_end");
            Assert.True(StoryFixture.Has(m, "wait_end", "story", "23:10 time_jump"));
            Assert.Equal("the Deadline does not wait", m.WhyNotWait("p1"));
        }

        [Fact]
        public void ItIsRefusedWhileSomeoneIsTalkingOrHunting()
        {
            var m = Humans();
            m.Step();
            Assert.False(m.Wait("p1", "15:00"));
            Assert.Equal("that time has come", m.LastRefusal);
            Assert.False(m.Wait("p1", "half past"));
            Assert.Equal("not a time", m.LastRefusal);
            m.Flags.Add("harker_searching");
            Assert.Equal("someone is looking for you", m.WhyNotWait("p1"));
            m.Flags.Remove("harker_searching");
            Assert.Null(m.WhyNotWait("p1"));
            m.Engagements.Add(new Engagement { Intervention = 0, PlayerId = "p1", Person = 0 });
            Assert.Equal("someone is in a conversation", m.WhyNotWait("p1"));
        }

        [Fact]
        public void BotsDoNotAsk()
        {
            var m = StoryFixture.Living(bots: 1, humans: 1);
            Assert.Equal("bots do not ask to wait", m.WhyNotWait("p2"));
            Assert.Equal(1, m.WaitAsksNeeded);                                      // a bot never holds the others up
        }

        [Fact]
        public void TogetherEveryoneInPlayMustAskAndTheEarliestTimeWins()
        {
            var m = Humans(3);
            m.Step();
            Assert.True(m.Wait("p1", "15:20"));
            Assert.Equal(-1, m.WaitTargetTick);
            Assert.Equal(1, m.WaitAsks);
            Assert.True(m.Wait("p2", "15:06"));
            Assert.Equal(-1, m.WaitTargetTick);
            Assert.True(m.Wait("p3", "15:30"));
            Assert.Equal(m.Scenario.TickAt("15:06"), m.WaitTargetTick);
            Assert.Equal(0, m.WaitAsks);
            m.Step();
            Assert.Equal("15:06", m.Clock);
        }

        [Fact]
        public void AnAskLapsesOrCanBeWithdrawn()
        {
            var m = Humans(2);
            m.Step();
            Assert.True(m.Wait("p1", "+10"));
            Assert.True(m.Apply(WaitCmd("p1", null)));                               // withdrawn
            Assert.Equal(0, m.WaitAsks);
            Assert.True(m.Wait("p1", "+10"));
            m.Run(SimTime.Seconds(StoryMatch.WaitAskSeconds) + 1);
            Assert.Equal(0, m.WaitAsks);
            Assert.True(StoryFixture.Has(m, "wait_ask", "p1", "lapsed"));
            Assert.True(m.Wait("p2", "+10"));
            Assert.Equal(-1, m.WaitTargetTick);                                      // p1's ask had lapsed
        }

        [Fact]
        public void AnAwayWardenHoldsTheClockAndALeftOneDoesNot()
        {
            var m = Humans(2);
            m.Step();
            m.Background("p2");
            Assert.Equal("a Warden is away", m.WhyNotWait("p1"));                    // their 120 s must not race by
            m.Leave("p2");
            Assert.Null(m.WhyNotWait("p1"));
            Assert.True(m.Wait("p1", "+5"));                                         // p1 is everyone in play now
            Assert.True(m.WaitTargetTick > 0);
        }

        [Fact]
        public void APendingWaitSurvivesASnapshot()
        {
            var m = Humans(2);
            m.Step();
            m.Wait("p1", "+10");
            var copy = StorySnapshot.Create(StoryFixture.Content, StorySnapshot.Take(m));
            Assert.Equal(1, copy.WaitAsks);
            copy.Wait("p2", "+5");
            m.Wait("p2", "+5");
            Assert.Equal(m.WaitTargetTick, copy.WaitTargetTick);
            m.Step(); copy.Step();
            Assert.Equal(m.Tick, copy.Tick);
            Assert.Equal(m.Clock, copy.Clock);
        }
    }
}
