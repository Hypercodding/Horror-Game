using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>The people of Today: schedules, awareness (sight, hearing, the peephole, the porter's rounds), trust and dialogue.</summary>
    public class PeopleTests
    {
        private static StoryMatch Human() => StoryFixture.Living(bots: 0, humans: 1);

        [Fact]
        public void PeopleFollowTheirSchedules()
        {
            var m = Human();
            Assert.True(m.Person("person.irene_vale").Offsite);                    // at school
            StoryFixture.RunUntil(m, "16:00");
            Assert.Equal("room.lobby", m.RoomIdOf(m.Person("person.irene_vale").Pos));
            Assert.True(StoryFixture.Has(m, "arrived", "person.irene_vale", "room.lobby"));
            StoryFixture.RunUntil(m, "16:45");
            Assert.Equal("room.laundry", m.RoomIdOf(m.Person("person.dennis_harker").Pos));
            StoryFixture.RunUntil(m, "17:45");
            Assert.Equal("room.laundry", m.RoomIdOf(m.Person("person.dennis_harker").Pos));
            StoryFixture.RunUntil(m, "23:11");
            Assert.Equal("room.2b_kitchen", m.RoomIdOf(m.Person("person.irene_vale").Pos));
            Assert.Equal("room.3d_darkroom", m.RoomIdOf(m.Person("person.dennis_harker").Pos));
        }

        [Fact]
        public void ThePorterWalksHisRounds()
        {
            var m = Human();
            var ade = m.Person("person.ade_okafor");
            var seen = new System.Collections.Generic.HashSet<string>();
            while (m.Tick < m.Scenario.TickAt("15:45")) { m.Step(); seen.Add(m.RoomIdOf(ade.Pos)); }
            foreach (var r in new[] { "room.1_corridor", "room.2_corridor", "room.3_corridor", "room.b_passage", "room.laundry" })
                Assert.Contains(r, seen);
            StoryFixture.RunUntil(m, "15:55");
            Assert.Equal("room.lobby", m.RoomIdOf(ade.Pos));
        }

        [Fact]
        public void ThePorterSeesYouOnHisRounds()
        {
            var m = Human();
            StoryFixture.HoldAt(m, "p1", new Vec2(20f, 7.5f, 3), "15:46");
            var e = m.Events.FirstOrDefault(x => x.Kind == "noticed" && x.Actor == "person.ade_okafor");
            Assert.NotNull(e);
            Assert.Equal("p1 room.2_corridor", e!.Detail);
            Assert.InRange(e.Tick, m.Scenario.TickAt("15:10"), m.Scenario.TickAt("15:45"));
            Assert.True(m.HasFlag("porter_saw_players"));
            Assert.Equal(0, m.Person("person.ade_okafor").Trust);                  // a visitor in a corridor is no crime
        }

        [Fact]
        public void ThePorterDoesNotSeeYouBeforeHisRounds()
        {
            var m = Human();
            StoryFixture.HoldAt(m, "p1", new Vec2(20f, 7.5f, 4), "15:09");
            Assert.DoesNotContain(m.Events, x => x.Kind == "noticed" && x.Actor == "person.ade_okafor");
        }

        [Fact]
        public void MrsRookWatchesHerCorridorThroughThePeephole()
        {
            var m = Human();
            var rook = m.Person("person.dorothy_rook");
            var at = new Vec2(24f, 7.5f, 2);                                      // far down the corridor, out of plain sight
            Assert.True(Vec2.Distance(rook.Pos, at) > rook.Def.Awareness.SightM);
            StoryFixture.HoldAt(m, "p1", at, "15:02");
            Assert.True(StoryFixture.Has(m, "noticed", "person.dorothy_rook", "p1 room.1_corridor"));
            Assert.True(m.HasFlag("rook_saw_players"));
        }

        [Fact]
        public void CrouchingShortensHowFarPeopleSee()
        {
            var m = Human();
            StoryFixture.RunUntil(m, "16:20");                                   // home from school
            var irene = m.Person("person.irene_vale");
            var p = m.PlayerById("p1")!;
            irene.Pos = new Vec2(22.2f, 8.7f, 3);
            p.Pos = new Vec2(22.2f, 14.6f, 3);                                    // 5.9 m away in her living room
            Assert.True(m.CanPerceive(irene, p));
            p.Crouching = true;
            Assert.False(m.CanPerceive(irene, p));
        }

        [Fact]
        public void PeopleHearThroughWallsButDoNotSeeThroughDoors()
        {
            var m = Human();
            StoryFixture.RunUntil(m, "16:20");
            var irene = m.Person("person.irene_vale");
            var p = m.PlayerById("p1")!;
            irene.Pos = new Vec2(22.5f, 9.5f, 3);                                 // in her living room
            p.Pos = new Vec2(22.5f, 7.0f, 3);                                     // the corridor, behind the front door
            Assert.False(m.CanPerceive(irene, p));
            p.VoiceLevel = 0.6f;
            Assert.True(m.CanPerceive(irene, p));
        }

        [Fact]
        public void BeingFoundInHerFlatCostsIrenesTrustOnce()
        {
            var m = Human();
            StoryFixture.RunUntil(m, "16:20");                                   // home from school, marking in her living room
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.2b_living"), "16:25");
            var irene = m.Person("person.irene_vale");
            Assert.Equal(-1, irene.Trust);
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.2_corridor"), "16:27");
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.2b_living"), "16:30");
            Assert.Equal(-1, irene.Trust);                                          // "once": she already knows you're odd
        }

        [Fact]
        public void HerTrustWaivesTheIntrusion()
        {
            var m = Human();
            m.Person("person.irene_vale").Trust = 2;
            StoryFixture.RunUntil(m, "16:20");
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.2b_living"), "16:25");
            Assert.Equal(2, m.Person("person.irene_vale").Trust);
        }

        [Fact]
        public void TrustStaysBetweenMinusTwoAndThree()
        {
            var m = Human();
            var a = m.Person("person.ade_okafor");
            m.ChangeTrust(a, 10, "test");
            Assert.Equal(3, a.Trust);
            m.ChangeTrust(a, -10, "test");
            Assert.Equal(-2, a.Trust);
        }

        private static StoryMatch BesideIreneInTheLobby()
        {
            var m = Human();
            StoryFixture.RunUntil(m, "15:52");                                   // in from school, at the porter's desk
            var irene = m.Person("person.irene_vale");
            StoryFixture.HoldAt(m, "p1", new Vec2(irene.Pos.X + 1f, irene.Pos.Y, irene.Pos.Floor), "15:53");
            return m;
        }

        [Fact]
        public void AChoiceMovesTrustAndSetsItsFlags()
        {
            var m = BesideIreneInTheLobby();
            Assert.True(m.Apply(new StoryCommand(StoryCommandKind.Talk, "p1", "person.irene_vale", "photos")));
            Assert.Equal(1, m.Person("person.irene_vale").Trust);
            Assert.True(m.HasFlag("irene_warned"));
            Assert.True(StoryFixture.Has(m, "dialogue", "person.irene_vale", "dlg.irene.post:photos p1"));
        }

        [Fact]
        public void LinesUnlockWithTrustAndAreSaidOnce()
        {
            var m = BesideIreneInTheLobby();
            var irene = m.Person("person.irene_vale");
            Assert.Equal("dlg.irene.post", m.CurrentLine(irene)!.Id);
            Assert.True(m.Talk("p1", irene.Id, "council"));
            Assert.Equal("dlg.irene.again", m.CurrentLine(irene)!.Id);            // needs trust 1
            Assert.True(m.Talk("p1", irene.Id, "honest"));
            Assert.Null(m.CurrentLine(irene));                                     // the kitchen line waits for 23:05
            Assert.False(m.Talk("p1", irene.Id, "honest"));
            Assert.Equal("nothing to say", m.LastRefusal);
        }

        [Fact]
        public void AWrongWordClosesTheConversation()
        {
            var m = BesideIreneInTheLobby();
            var irene = m.Person("person.irene_vale");
            Assert.True(m.Talk("p1", irene.Id, "martin"));
            Assert.Equal(-1, irene.Trust);
            Assert.Null(m.CurrentLine(irene));                                     // "again" needs trust 1
        }

        [Fact]
        public void YouMustBeCloseToTalk()
        {
            var m = Human();
            StoryFixture.RunUntil(m, "16:10");
            Assert.False(m.Talk("p1", "person.dorothy_rook", "polite"));
            Assert.Equal("not in talking range", m.LastRefusal);
        }

        [Fact]
        public void HarkerHuntsWhoeverHasHisSheetsAndCatchesThem()
        {
            var m = Human();
            StoryFixture.HoldAt(m, "p1", StoryFixture.Center(m, "room.3d_darkroom"), "16:40");      // Harker is down in the laundry
            Assert.True(m.Intervene("p1", "intervention.take_sheets"));
            StoryFixture.HoldAt(m, "p1", new Vec2(18f, 7.5f, 4), "17:59");      // dawdling in his corridor
            Assert.True(m.Fired("event.harker_misses_sheets"));
            Assert.True(StoryFixture.Has(m, "hunting", "person.dennis_harker", "p1"));
            Assert.True(StoryFixture.Has(m, "caught", "person.dennis_harker", "p1"));
            Assert.True(m.HasFlag("carrier_caught"));
            Assert.False(m.PlayerById("p1")!.Carries("story.contact_sheets"));
            m.RunToEnd();
            Assert.False(m.Outcome!.Best);
        }
    }
}
