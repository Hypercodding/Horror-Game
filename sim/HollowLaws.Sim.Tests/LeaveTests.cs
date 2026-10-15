using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.State;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>
    /// Owner 2026-10-15: "teammate left but I can still see her in the game roaming around", then the decision: "never an
    /// AI takes the place of a disconnected or left player; a left player must be marked inactive honestly; AI teammates
    /// only if the friends match is marked with AI teammates". Leaving is final and nobody takes the Warden over.
    /// </summary>
    public class LeaveTests
    {
        private static Match New(int humans, int bots, ulong seed = 11) =>
            new Match(TestContent.Get(), new MatchOptions { Seed = seed, Humans = humans, Bots = bots });

        [Fact]
        public void ALeavingPlayersWardenLeavesTheWorldAndDropsItsItems()
        {
            var m = New(3, 1);
            var p = m.Players[2];
            var comp = m.Components[0];
            comp.CarriedBy = p.Id;
            var room = m.RoomOf(p.Pos).Id;
            Assert.True(m.Apply(new MatchCommand(CommandKind.Leave, p.Id)));
            Assert.Equal(LifeState.Left, p.Life);
            Assert.False(p.Active);
            Assert.False(p.Present);
            Assert.False(p.IsBot);                           // never an AI in their place
            Assert.Null(comp.CarriedBy);
            Assert.Equal(room, comp.RoomId);                // dropped where they stood
            Assert.Equal("left", m.Events.Single(x => x.Kind == "left" && x.Actor == p.Id).Detail);
            Assert.False(m.Leave(p.Id, "left"));            // once
            Assert.Equal(0f, m.Brain.SightRate(p));          // she cannot see, hear or target what is not there
            var at = p.Pos;
            m.Run(SimTime.Seconds(30));
            Assert.Equal(at, p.Pos);                         // nobody drives it
            Assert.Equal(LifeState.Left, p.Life);
            Assert.Equal(1, m.Players.Count(x => x.IsBot)); // the AI the match started with, and no other
            Assert.Equal(MatchOutcome.Running, m.Outcome);  // the others play on
        }

        [Fact]
        public void SheStopsChasingAWardenThatLeftOrWentAway()
        {
            foreach (bool leave in new[] { true, false })
            {
                var m = New(2, 0, seed: 3);
                var p = m.Players[1];
                m.Entity.State = EntityState.Chase;
                m.Entity.TargetId = p.Id;
                m.Entity.Suspicion[p.Id] = 1.4f;
                if (leave) m.Leave(p.Id, "left"); else m.Background(p.Id, "disconnected");
                Assert.Null(m.Entity.TargetId);
                Assert.Equal(EntityState.Search, m.Entity.State);
                Assert.False(m.Entity.Suspicion.ContainsKey(p.Id));
                for (int t = 0; t < SimTime.Seconds(60); t++) { m.Step(); Assert.NotEqual(p.Id, m.Entity.TargetId); }
            }
        }

        [Fact]
        public void ADownedWardenThatLeavesCannotBeRevivedAndDoesNotBleedOut()
        {
            var m = New(2, 0, seed: 4);
            var a = m.Players[0]; var b = m.Players[1];
            a.Invulnerable = true;
            m.HitPlayer(b, "down");
            Assert.Equal(LifeState.Downed, b.Life);
            m.Leave(b.Id, "left");
            a.Pos = b.Pos;                                    // standing right over where they fell
            m.Run(SimTime.Seconds(40));
            Assert.Equal(LifeState.Left, b.Life);
            Assert.DoesNotContain(m.Events, e => (e.Kind == "revived" || e.Kind == "echo") && e.Actor == b.Id);
        }

        [Fact]
        public void AnAwayWardenCountsForNothingInTheLair()
        {
            var m = New(2, 0, seed: 12);
            var p = m.Players[1];
            m.AnchorFound = true;
            foreach (var l in m.Laws) m.MarkedLaws.Add(l.Def.Id);
            foreach (var c in m.Components) { c.Delivered = true; c.RoomId = m.LairRoomId; }
            m.Players[0].Pos = m.Map.Entry.Center;
            p.Pos = m.Map.Room(m.LairRoomId).Center;
            m.Background(p.Id);
            m.Run(SimTime.Seconds(5));
            Assert.False(m.BindingStarted);                  // an away Warden is not a channeler
            m.Return(p.Id);
            m.Run(SimTime.Seconds(1));
            Assert.True(m.BindingStarted);                   // back in play, it is
        }

        [Fact]
        public void ALateJoinerTakesAnAiSeatOrANewOneButNeverAPersons()
        {
            var m = New(2, 1, seed: 5);
            m.Background("p1");
            m.Leave("p2", "left");
            Assert.Equal("p3", m.ClaimSlot("p1"));            // the AI's seat, not the away person's
            Assert.Equal("p4", m.ClaimSlot("p2"));            // then a new seat, not the departed one's
            Assert.Equal(LifeState.Left, m.PlayerById("p2")!.Life);
            Assert.True(m.PlayerById("p1")!.Away);
        }

        [Fact]
        public void WhenEveryoneElseHasLeftTheLastWardenStillPlaysAndCanLose()
        {
            var m = New(2, 0, seed: 6);
            m.Leave("p2", "left");
            var a = m.Players[0];
            a.WakeUpsLeft = 0;
            m.HitPlayer(a, "down");
            m.Run(SimTime.Seconds(40));
            Assert.Equal(MatchOutcome.Wiped, m.Outcome);
        }

        [Fact]
        public void TheMatchWaitsForAnAwayWardenBeforeItEnds()
        {
            var m = New(2, 0, seed: 8);
            var a = m.Players[0];
            m.Background("p2");
            a.WakeUpsLeft = 0;
            m.HitPlayer(a, "down");
            m.Run(SimTime.Seconds(40));                       // a bled out; p2 may still come back
            Assert.Equal(LifeState.Echo, a.Life);
            Assert.Equal(MatchOutcome.Running, m.Outcome);
            m.Run(SimTime.Seconds(Match.AwayHoldSeconds));    // the hold runs out: p2 has left, the case is lost
            Assert.Equal(MatchOutcome.Wiped, m.Outcome);
        }

        [Fact]
        public void LeavingAndAwayAreDeterministicAndSurviveASnapshot()
        {
            var a = New(3, 1, seed: 21);
            a.Run(600);
            a.Leave("p2", "left");
            a.Background("p3", "disconnected");
            a.Run(300);
            var b = MatchSnapshot.Create(TestContent.Get(), MatchSnapshot.Take(a));
            Assert.Equal(LifeState.Left, b.PlayerById("p2")!.Life);
            Assert.True(b.PlayerById("p3")!.Away);
            int ea = a.Events.Count, eb = b.Events.Count;
            a.Run(SimTime.Seconds(Match.AwayHoldSeconds));
            b.Run(SimTime.Seconds(Match.AwayHoldSeconds));
            var evA = a.Events.Skip(ea).Select(e => $"{e.Tick}|{e.Kind}|{e.Actor}|{e.Detail}").ToList();
            var evB = b.Events.Skip(eb).Select(e => $"{e.Tick}|{e.Kind}|{e.Actor}|{e.Detail}").ToList();
            Assert.Equal(evA, evB);
            Assert.Contains(evA, e => e.Contains("|left|p3|hold_expired"));
        }

        [Fact]
        public void FriendsOnlyMatchesOfOneToFiveStartWithoutAiAndNeverGainAny()
        {
            for (int humans = 1; humans <= 5; humans++)
            {
                var m = New(humans, 0, seed: (ulong)(30 + humans));
                Assert.Equal(humans, m.Players.Count);
                foreach (var p in m.Players) p.Invulnerable = true;
                if (humans > 1) { m.Background("p1"); m.Leave("p2", "left"); }
                m.Run(SimTime.Seconds(Match.AwayHoldSeconds + 10));
                Assert.Equal(humans, m.Players.Count);
                Assert.All(m.Players, p => Assert.False(p.IsBot));
                Assert.All(m.Players, p => Assert.Equal(m.Map.Entry.Id, m.RoomOf(p.Pos).Id));   // no AI walked anyone
            }
        }
    }
}
