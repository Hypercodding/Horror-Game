using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>
    /// D-21 in Today and the Deadline: a Warden whose app went away, whose link dropped, or who left is out of play,
    /// honestly. Nobody sees, hears or catches them, they cannot talk or act, their conversation ends, what they carried
    /// drops where they stood, and nobody takes their place. The same rules as Hollow Laws (LeaveTests).
    /// </summary>
    public class StorySeatsTests
    {
        private static StoryMatch Humans(int n = 1) => StoryFixture.Living(bots: 0, humans: n);

        /// <summary>Hold every human still (inputs each tick) until a story time.</summary>
        private static void Idle(StoryMatch m, string hhmm)
        {
            int t = m.Scenario.TickAt(hhmm);
            while (!m.Finished && m.Tick < t)
            {
                foreach (var p in m.Players) m.SetInput(p.Id, new PlayerInput { Pos = p.Pos });
                m.Step();
            }
        }

        /// <summary>p1 takes the sheets in the darkroom while Harker is down on his first trip.</summary>
        private static StoryMatch WithTheSheets(int humans = 1)
        {
            var m = Humans(humans);
            Idle(m, "16:38");                                                     // in the lobby: Harker never saw them in his flat
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.3d_darkroom"), "16:40");
            Assert.False(m.HasFlag("harker_alerted"));
            Assert.True(m.Intervene("p1", "intervention.take_sheets"));
            return m;
        }

        [Fact]
        public void NobodySeesOrHearsAnAwayWarden()
        {
            var m = Humans();
            var ade = m.Person("person.ade_okafor");
            var p = m.PlayerById("p1")!;
            m.Step();
            Assert.True(m.CanPerceive(ade, p));                                   // in the lobby, in front of his desk
            Assert.True(m.Background("p1", "disconnected"));
            Assert.True(StoryFixture.Has(m, "away", "p1", "disconnected"));
            p.VoiceLevel = 1f;
            Assert.False(m.CanPerceive(ade, p));
            Assert.False(ade.Perceives(p.Index));
            Assert.False(m.Background("p1"));                                     // once
        }

        [Fact]
        public void AnAwayWardenCannotTalkActOrMove()
        {
            var m = Humans();
            m.Step();
            var at = m.PlayerById("p1")!.Pos;
            m.Background("p1");
            Assert.False(m.Talk("p1", "person.ade_okafor", "sign"));
            Assert.Equal("you are away", m.LastRefusal);
            Assert.Equal("you are away", m.WhyNot("p1", "intervention.tell_porter"));
            m.SetInput("p1", new PlayerInput { Pos = new Vec2(at.X + 1f, at.Y, at.Floor) });
            m.Step();
            Assert.Equal(at, m.PlayerById("p1")!.Pos);                            // nobody drives it
        }

        [Fact]
        public void WhatTheyCarriedDropsWhereTheyStoodAndATeammateCanPickItUp()
        {
            var m = WithTheSheets(humans: 2);
            var p1 = m.PlayerById("p1")!;
            Assert.True(m.Background("p1"));
            Assert.Empty(p1.Carrying);
            var d = Assert.Single(m.Dropped);
            Assert.Equal("story.contact_sheets", d.Item);
            Assert.Equal(p1.Pos, d.Pos);
            Assert.True(StoryFixture.Has(m, "dropped", "p1", "story.contact_sheets room.3d_darkroom"));
            Assert.True(m.HasFlag("sheets_taken"));                               // they are out of his line, on the floor
            var p2 = m.PlayerById("p2")!;
            Assert.False(m.PickUp("p2", "story.contact_sheets"));                 // p2 is down in the lobby
            p2.Pos = p2.PrevPos = new Vec2(d.Pos.X + 0.5f, d.Pos.Y, d.Pos.Floor);
            Assert.True(m.Apply(new StoryCommand(StoryCommandKind.PickUp, "p2", "story.contact_sheets")));
            Assert.Contains("story.contact_sheets", p2.Carrying);
            Assert.Empty(m.Dropped);
        }

        [Fact]
        public void HarkerTakesBackSheetsHeFindsOnTheFloor()
        {
            var m = WithTheSheets();
            m.Background("p1");                                                   // dropped in his own darkroom
            Idle(m, "17:59");
            Assert.True(m.Fired("event.harker_misses_sheets"));
            Assert.True(StoryFixture.Has(m, "recovered", "person.dennis_harker", "story.contact_sheets floor"));
            Assert.Empty(m.Dropped);
            Assert.False(m.HasFlag("sheets_taken"));                              // nobody has them now
            Assert.False(m.HasFlag("harker_searching"));
            Assert.False(m.HasFlag("carrier_caught"));                            // nobody was caught: nobody was there
            m.RunToEnd();
            Assert.Equal("outcome.unchanged", m.Outcome!.Id);
        }

        [Fact]
        public void SheetsLeftOnTheFloorAtTheEndAreNobodys()
        {
            var m = Humans();
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.g2_lounge"), "15:01");
            m.PlayerById("p1")!.Carrying.Add("story.contact_sheets");
            m.Flags.Add("sheets_taken");
            m.Background("p1");                                                   // somewhere he never looks
            m.RunToEnd();
            Assert.True(StoryFixture.Has(m, "recovered", "person.dennis_harker", "story.contact_sheets"));   // off the floor, or at the end
            Assert.NotEqual("outcome.dead_sheets_kept", m.Outcome!.Id);
        }

        [Fact]
        public void AnAwayWardenCannotBeCaught()
        {
            var m = Humans();
            var harker = m.Person("person.dennis_harker");
            Idle(m, "16:00");
            var p = m.PlayerById("p1")!;
            p.Carrying.Add("story.contact_sheets");
            m.Flags.Add("sheets_taken");
            m.Flags.Add("harker_searching");
            p.Pos = p.PrevPos = new Vec2(harker.Pos.X, harker.Pos.Y, harker.Pos.Floor);   // right beside him
            harker.HuntTarget = p.Id;
            m.Background("p1");
            Assert.Null(harker.HuntTarget);
            Idle(m, "16:05");
            Assert.False(StoryFixture.Has(m, "caught"));
            Assert.False(m.HasFlag("carrier_caught"));
        }

        [Fact]
        public void TheirConversationEnds()
        {
            var m = Humans();
            StoryFixture.RunUntil(m, "23:10");
            var irene = m.Person("person.irene_vale");
            irene.Trust = 2;
            StoryFixture.HoldAt(m, "p1", new Vec2(irene.Pos.X + 1f, irene.Pos.Y, irene.Pos.Floor), "23:11");
            Assert.True(m.Intervene("p1", "intervention.keep_irene_talking"));
            m.Background("p1");
            Assert.False(m.HasFlag("irene_engaged"));
            Assert.Null(irene.EngagedBy);
            Assert.True(StoryFixture.Has(m, "engage_end", "p1", "intervention.keep_irene_talking away"));
        }

        [Fact]
        public void BackWithinTheHoldTheyPlayOnUnseenForAMoment()
        {
            var m = Humans();
            m.Step();
            var ade = m.Person("person.ade_okafor");
            var p = m.PlayerById("p1")!;
            m.Background("p1");
            Idle(m, "15:02");
            Assert.True(m.Return("p1"));
            Assert.True(p.Active);
            Assert.True(StoryFixture.Has(m, "returned", "p1"));
            Assert.False(m.CanPerceive(ade, p));                                  // grace: their screen is still coming up
            m.Run(SimTime.Seconds(StoryMatch.ReturnGraceSeconds) + 1);
            Assert.True(m.CanPerceive(ade, p));
            Assert.NotEqual("you are away", m.WhyNot("p1", "intervention.tell_porter"));
        }

        [Fact]
        public void PastTheHoldTheyHaveLeftForGood()
        {
            var m = Humans();
            m.Background("p1");
            m.Run(SimTime.Seconds(StoryMatch.AwayHoldSeconds) + 1);
            var p = m.PlayerById("p1")!;
            Assert.True(p.Left);
            Assert.True(StoryFixture.Has(m, "left", "p1", "hold_expired"));
            Assert.False(m.Return("p1"));
            Assert.False(p.Active);
            Assert.Equal(1, m.Players.Count);                                     // nobody took the seat
        }

        [Fact]
        public void LeavingDropsWhatTheyCarriedToo()
        {
            var m = WithTheSheets();
            Assert.True(m.Leave("p1", "left"));
            Assert.Single(m.Dropped);
            Assert.True(m.PlayerById("p1")!.Left);
            Assert.False(m.Background("p1"));
        }

        [Fact]
        public void BotsNeverGoAway()
        {
            var m = StoryFixture.Living(bots: 1);
            Assert.False(m.Background("p1"));
            Assert.False(m.Leave("p1"));
        }

        [Fact]
        public void InTomorrowTheScenesMatchTakesThemOutOfPlay()
        {
            var m = StoryFixture.Tomorrow(bots: 0, humans: 2);
            m.Step();
            Assert.True(m.Background("p2"));
            Assert.True(m.Tomorrow!.PlayerById("p2")!.Away);
            Assert.True(m.Return("p2"));
            Assert.True(m.Leave("p2"));
            Assert.Equal(LifeState.Left, m.Tomorrow.PlayerById("p2")!.Life);
        }

        [Fact]
        public void AwayStateAndDroppedItemsSurviveASnapshot()
        {
            var m = WithTheSheets(humans: 2);
            m.Background("p1");
            var copy = StorySnapshot.Create(StoryFixture.Content, StorySnapshot.Take(m));
            Assert.True(copy.PlayerById("p1")!.Away);
            Assert.Equal(m.PlayerById("p1")!.AwayUntilTick, copy.PlayerById("p1")!.AwayUntilTick);
            Assert.Single(copy.Dropped);
            Idle(m, "17:00");
            Idle(copy, "17:00");
            Assert.Equal(m.Flags.OrderBy(f => f), copy.Flags.OrderBy(f => f));
            Assert.Equal(m.Person("person.dennis_harker").Pos, copy.Person("person.dennis_harker").Pos);
            Assert.Equal(m.Dropped.Count, copy.Dropped.Count);
        }
    }
}
