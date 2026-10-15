using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.State;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>
    /// Up to five humans driven by input, and research/12 rule 6: a backgrounded player's character is driven by an AI
    /// and the slot is held 120 s; back in time, they take it over with what they carried; later, the slot is freed.
    /// </summary>
    public class TakeoverTests
    {
        private static Match New(int humans, int bots, ulong seed = 11) =>
            new Match(TestContent.Get(), new MatchOptions { Seed = seed, Humans = humans, Bots = bots });

        private static void Walk(Match m, Player p, float dx)
        {
            m.SetInput(p.Id, new PlayerInput { Pos = new Vec2(p.Pos.X + dx, p.Pos.Y, p.Pos.Floor), Facing = 0f });
        }

        [Fact]
        public void FiveHumansAreAllDrivenByTheirOwnInput()
        {
            var m = New(5, 0);
            Assert.Equal(5, m.Players.Count);
            Assert.All(m.Players, p => Assert.False(p.IsBot));
            var start = m.Players.Select(p => p.Pos).ToList();
            for (int t = 0; t < 20; t++)
            {
                foreach (var p in m.Players) Walk(m, p, p.Index % 2 == 0 ? 0.05f : -0.05f);
                m.Step();
            }
            for (int i = 0; i < 5; i++)
                Assert.InRange(System.Math.Abs(m.Players[i].Pos.X - start[i].X), 0.9f, 1.1f);
        }

        [Fact]
        public void BackgroundingHandsTheCharacterToAnAiAndIgnoresStaleInput()
        {
            var m = New(2, 2);
            var p = m.Players[0];
            p.Invulnerable = true;
            Assert.True(m.Apply(new MatchCommand(CommandKind.Background, p.Id)));
            Assert.True(p.Away);
            Assert.False(p.IsBot);                          // still a person's slot
            Assert.True(m.HasHuman);
            Assert.Contains(m.Events, e => e.Kind == "away" && e.Actor == p.Id);
            Assert.False(m.Background(p.Id));              // once is enough
            var start = p.Pos;
            for (int t = 0; t < SimTime.Seconds(60); t++)
            {
                Walk(m, p, 5f);                              // a stale client still sending: ignored
                m.Step();
                Assert.Equal(0f, p.VoiceLevel);             // the stand-in never talks for them
            }
            Assert.True(p.Away);
            Assert.NotEqual(start, p.Pos);                  // the AI walked the character
            Assert.True(System.Math.Abs(p.Pos.X - start.X) < 150f);
        }

        [Fact]
        public void ReturningWithinTheHoldGivesTheCharacterBackWithItsInventory()
        {
            var m = New(2, 2);
            var p = m.Players[1];
            p.Invulnerable = true;
            p.Inventory.Add("item.bell_clapper");
            p.SaltLeft = 2;
            m.Background(p.Id);
            m.Run(SimTime.Seconds(60));
            Assert.True(m.Apply(new MatchCommand(CommandKind.Return, p.Id)));
            Assert.False(p.Away);
            Assert.False(p.IsBot);
            Assert.Contains("item.bell_clapper", p.Inventory);
            Assert.Equal(2, p.SaltLeft);
            Assert.Contains(m.Events, e => e.Kind == "returned" && e.Actor == p.Id);
            var at = p.Pos;
            Walk(m, p, 0.1f);
            m.Step();
            Assert.Equal(at.X + 0.1f, p.Pos.X, 3);         // their input drives it again
        }

        [Fact]
        public void AfterTheHoldTheSlotIsFreedAndCanBeClaimedAgain()
        {
            var m = New(1, 3);
            var p = m.Players[0];
            p.Invulnerable = true;
            m.Background(p.Id);
            int due = p.AwayUntilTick;
            Assert.Equal(m.Tick + SimTime.Seconds(Match.AwayHoldSeconds), due);
            while (m.Tick < due) { m.Step(); Assert.True(p.Away); }
            m.Step();
            Assert.False(p.Away);
            Assert.True(p.IsBot);
            var freed = m.Events.Single(e => e.Kind == "slot_freed");
            Assert.Equal(due, freed.Tick);
            Assert.False(m.Return(p.Id));                  // too late to return...
            Assert.Equal(p.Id, m.ClaimSlot(p.Id));          // ...but they can come back in as a late joiner
            Assert.False(p.IsBot);
        }

        [Fact]
        public void LateHumansReplaceAiThenFillEmptySeatsThenAreRefused()
        {
            var m = New(2, 1);
            Assert.Equal("p3", m.ClaimSlot(null));          // the only AI slot
            Assert.Equal("p4", m.ClaimSlot(null));          // a new Warden at the entry
            Assert.Equal("p5", m.ClaimSlot("p9"));
            Assert.Null(m.ClaimSlot(null));                 // five people: full
            Assert.Equal(5, m.Players.Count);
            Assert.All(m.Players, p => Assert.False(p.IsBot));
            m.Run(20);                                      // and the match runs with them
        }

        [Fact]
        public void AwayStateSurvivesASnapshotAndRunsOnIdentically()
        {
            var a = New(2, 2, seed: 23);
            a.Run(800);
            a.Background("p2");
            a.Run(600);
            var b = MatchSnapshot.Create(TestContent.Get(), MatchSnapshot.Take(a));
            Assert.True(b.PlayerById("p2")!.Away);
            int ea = a.Events.Count, eb = b.Events.Count;
            a.Run(SimTime.Seconds(Match.AwayHoldSeconds));
            b.Run(SimTime.Seconds(Match.AwayHoldSeconds));
            var evA = a.Events.Skip(ea).Select(e => $"{e.Tick}|{e.Kind}|{e.Actor}|{e.Detail}").ToList();
            var evB = b.Events.Skip(eb).Select(e => $"{e.Tick}|{e.Kind}|{e.Actor}|{e.Detail}").ToList();
            Assert.Equal(evA, evB);
            Assert.Contains(evA, e => e.Contains("|slot_freed|p2|"));
        }

        [Fact]
        public void CommandsAsDataReachTheSameRules()
        {
            var m = New(1, 3);
            var p = m.Players[0];
            Assert.False(m.Apply(new MatchCommand(CommandKind.Hide, p.Id, "hide.nowhere")));
            Assert.False(m.Apply(new MatchCommand(CommandKind.Unhide, p.Id)));
            Assert.False(m.Apply(new MatchCommand(CommandKind.Inspect, p.Id, index: 999)));
            Assert.False(m.Apply(new MatchCommand(CommandKind.MarkLaw, "p9", "law.cannot_cross_salt")));   // no such player
            var law = m.Laws.First(l => !l.IsHidden).Def.Id;
            Assert.True(m.Apply(new MatchCommand(CommandKind.MarkLaw, p.Id, law)));
            Assert.Contains(law, m.MarkedLaws);
        }
    }
}
