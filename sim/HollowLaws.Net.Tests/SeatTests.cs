using System;
using System.Linq;
using HollowLaws.Net.Loopback;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using Xunit;
using Xunit.Abstractions;

namespace HollowLaws.Net.Tests
{
    /// <summary>
    /// Seats over the network (owner 2026-10-15): a deliberate leave reaches everyone at once and the Warden leaves the
    /// world; a dropped connection is "away" (out of play, seat held 120 s), then "left"; AI fills empty seats only when
    /// the host turned it on, and only at the start; a finished case takes the room back to its lobby for the next one.
    /// </summary>
    public class SeatTests
    {
        private const string Build = "test+n3s2";
        private readonly ITestOutputHelper _out;
        public SeatTests(ITestOutputHelper output) { _out = output; }

        private static LinkProfile Link(float ms, float jitter = 0, float loss = 0) => new LinkProfile(ms, jitter, loss);

        private static LoopbackRig Room(int phones, bool aiFill, ulong seed = 42, float ms = 60f)
        {
            var rig = new LoopbackRig(NetTestContent.Get(), Build, seed);
            var host = rig.AddPhone(link: Link(ms, 10));
            host.Driver.Settings.AiFill = aiFill;
            host.Driver.CreateRoom("eu");
            rig.Run(2f, until: () => host.Driver.Phase == NetPhase.Lobby);
            for (int i = 1; i < phones; i++) rig.AddPhone(link: Link(ms, 10)).Driver.JoinRoom(host.Session.Room);
            rig.Run(5f, until: () => host.Driver.Lobby.Count == phones && host.Driver.AllReady);
            Assert.True(host.Driver.AllReady);
            rig.Run(0.5f);                                                          // the last lobby message lands
            Assert.All(rig.Phones, p => Assert.Equal(aiFill, p.Driver.AiFill));       // guests see the host's switch
            host.Driver.StartMatch();
            rig.Run(5f, until: () => rig.Phones.All(p => p.Driver.Phase == NetPhase.Playing && p.Driver.LocalPlayerId != null));
            Assert.All(rig.Phones, p => Assert.NotNull(p.Driver.LocalPlayerId));
            return rig;
        }

        [Theory]
        [InlineData(2, false, 2, 0)]
        [InlineData(3, false, 3, 0)]
        [InlineData(4, false, 4, 0)]
        [InlineData(2, true, 2, 2)]
        [InlineData(3, true, 3, 1)]
        public void AiFillsEmptySeatsOnlyWhenTheHostTurnedItOn(int phones, bool aiFill, int humans, int bots)
        {
            var rig = Room(phones, aiFill);
            rig.Run(20f);
            foreach (var p in rig.Phones)
            {
                var m = p.Driver.Match!;
                Assert.Equal(humans, m.Players.Count(x => !x.IsBot));
                Assert.Equal(bots, m.Players.Count(x => x.IsBot));
            }
        }

        [Fact]
        public void AGuestWhoLeavesIsGoneForEveryoneAtOnceAndNeverReplaced()
        {
            var rig = Room(3, aiFill: false);
            rig.Run(10f);
            var master = rig.Master()!;
            var leaver = rig.Phones.First(p => p != master);
            string id = leaver.Driver.LocalPlayerId!;
            master.Driver.Match!.Components[0].CarriedBy = id;
            leaver.Driver.LeaveGracefully();
            Assert.True(leaver.Driver.Leaving);
            double t0 = rig.Cloud.Now;
            var others = rig.Phones.Where(p => p != leaver).ToList();
            rig.Run(3f, until: () => others.All(p => p.Driver.Match!.PlayerById(id)!.Life == LifeState.Left));
            double seen = rig.Cloud.Now - t0;
            _out.WriteLine($"everyone saw the leave after {seen:0.00} s");
            Assert.InRange(seen, 0, 1.0);
            rig.Run(2f);
            Assert.Equal(NetPhase.Idle, leaver.Driver.Phase);                      // the connection closed after the Bye
            Assert.True(leaver.Session.IsDead || !leaver.Session.Room.IsValid || leaver.Driver.Phase == NetPhase.Idle);
            foreach (var p in others)
            {
                var m = p.Driver.Match!;
                var w = m.PlayerById(id)!;
                Assert.Equal(LifeState.Left, w.Life);
                Assert.False(w.IsBot);
                Assert.Single(m.Events, e => e.Kind == "left" && e.Actor == id);   // one toast, not one per packet
                Assert.DoesNotContain(m.Events, e => e.Kind == "away" && e.Actor == id);   // a leave, not a dropped link
                Assert.Null(m.Components[0].CarriedBy);
                Assert.Equal(0, m.Players.Count(x => x.IsBot));
            }
            var at = master.Driver.Match!.PlayerById(id)!.Pos;
            rig.Run(20f);
            Assert.Equal(at, master.Driver.Match!.PlayerById(id)!.Pos);           // nobody walks it around

            // they cannot come back into this case
            var again = rig.AddPhone(name: leaver.Session.Name, token: leaver.Driver.Settings.Who.PlayerToken);
            again.Driver.JoinRoom(master.Session.Room);
            rig.Run(5f, until: () => again.Driver.Phase == NetPhase.Failed);
            Assert.Equal(NetPhase.Failed, again.Driver.Phase);
            Assert.Equal(JoinFailure.LeftThisCase, again.Driver.LastJoin.Failure);
        }

        [Fact]
        public void TheHostWhoLeavesHandsTheRoomOverAndIsGoneForEveryone()
        {
            var rig = Room(3, aiFill: false);
            rig.Run(10f);
            var host = rig.Master()!;
            string id = host.Driver.LocalPlayerId!;
            host.Driver.LeaveGracefully();
            rig.Run(3f);
            var heir = rig.Master(except: host);
            Assert.NotNull(heir);
            foreach (var p in rig.Phones.Where(p => p != host))
            {
                Assert.Equal(LifeState.Left, p.Driver.Match!.PlayerById(id)!.Life);
                Assert.Single(p.Driver.Match.Events, e => e.Kind == "left" && e.Actor == id);
                Assert.InRange(p.Driver.LastRecoverySeconds, -1.0, 1.0);
            }
            int tick = heir!.Driver.Match!.Tick;
            rig.Run(10f);
            Assert.True(heir.Driver.Match!.Tick > tick + SimTime.Seconds(9));      // the case goes on
        }

        [Fact]
        public void ADroppedConnectionIsAwayThenLeftWhenTheHoldRunsOut()
        {
            var rig = Room(3, aiFill: true);
            rig.Run(10f);
            var master = rig.Master()!;
            var lost = rig.Phones.First(p => p != master);
            string id = lost.Driver.LocalPlayerId!;
            int bots = master.Driver.Match!.Players.Count(p => p.IsBot);
            rig.Cloud.Kill(lost.Session);                                           // no Bye: the app died or the link dropped
            rig.Run(4f, until: () => master.Driver.Match!.PlayerById(id)!.Away);
            Assert.True(master.Driver.Match!.PlayerById(id)!.Away, "a seat that sends nothing for 3 s is away");
            rig.Run(15f, until: () => master.Driver.Match!.Events.Exists(e => e.Kind == "away" && e.Actor == id && e.Detail == "disconnected"));
            var m = master.Driver.Match!;
            Assert.True(m.PlayerById(id)!.Away);
            Assert.Contains(m.Events, e => e.Kind == "away" && e.Actor == id && e.Detail == "disconnected");
            var at = m.PlayerById(id)!.Pos;
            rig.Run(Match.AwayHoldSeconds + 2f);
            Assert.Equal(LifeState.Left, m.PlayerById(id)!.Life);
            Assert.Contains(m.Events, e => e.Kind == "left" && e.Actor == id && e.Detail == "hold_expired");
            Assert.Equal(at, m.PlayerById(id)!.Pos);
            Assert.Equal(bots, m.Players.Count(p => p.IsBot));                    // AI fill on, and still no AI in their place
            var other = rig.Phones.First(p => p != master && p != lost);
            Assert.Equal(LifeState.Left, other.Driver.Match!.PlayerById(id)!.Life);
        }

        [Fact]
        public void AShortPauseIsNotAwayAndALongerOneIsUntilTheInputsReturn()
        {
            // lead QA 2026-10-16: a permission dialog or the notification shade pauses the app; that is not "away"
            var rig = Room(2, aiFill: false);
            rig.Run(5f);
            var master = rig.Master()!;
            var guest = rig.Phones.First(p => p != master);
            string id = guest.Driver.LocalPlayerId!;
            var m = master.Driver.Match!;
            guest.Frozen = true;                                   // the app is paused: it neither polls nor sends
            rig.Run(2.0f);
            guest.Frozen = false;
            rig.Run(3f);
            Assert.False(m.PlayerById(id)!.Away);
            Assert.DoesNotContain(m.Events, e => e.Kind == "away" && e.Actor == id);

            guest.Frozen = true;                                   // a longer pause: out of play...
            rig.Run(5f);
            Assert.True(m.PlayerById(id)!.Away);
            Assert.Contains(m.Events, e => e.Kind == "away" && e.Actor == id && e.Detail == "away");
            guest.Frozen = false;                                  // ...and back in play when its inputs come back
            rig.Run(3f, until: () => !m.PlayerById(id)!.Away);
            Assert.False(m.PlayerById(id)!.Away);
            Assert.Contains(m.Events, e => e.Kind == "returned" && e.Actor == id);
            var at = m.PlayerById(id)!.Pos;
            rig.Run(5f);
            Assert.NotEqual(at, m.PlayerById(id)!.Pos);           // and it plays on
        }

        [Fact]
        public void AGuestWhoNeverMovesForTwoMinutesIsNeverAway()
        {
            // lead QA 2026-10-16: an idle guest (standing, hiding, reading, waiting) was marked away. Away means silence
            // from the phone, never stillness; and the guest's map loading (no inputs yet) never counts.
            var rig = new LoopbackRig(NetTestContent.Get(), Build, 11);
            var host = rig.AddPhone(link: Link(60, 10));
            host.Driver.CreateRoom("eu");
            rig.Run(2f, until: () => host.Driver.Phase == NetPhase.Lobby);
            var guest = rig.AddPhone(link: Link(150, 40, 0.05f), scripted: false);
            guest.Driver.JoinRoom(host.Session.Room);
            rig.Run(5f, until: () => host.Driver.Lobby.Count == 2 && host.Driver.AllReady);
            host.Driver.StartMatch();
            rig.Run(5f, until: () => guest.Driver.Match != null && guest.Driver.LocalPlayerId != null);
            var m = host.Driver.Match!;
            string id = guest.Driver.LocalPlayerId!;
            m.PlayerById(id)!.Invulnerable = true;
            rig.Run(18f);                                          // the guest loads its map for 18 s: no inputs at all
            Assert.False(m.PlayerById(id)!.Away, "loading the map is not away");
            var at = guest.Driver.Match!.PlayerById(id)!.Pos;
            for (float t = 0; t < 120f; t += 1f / 30f)             // then stands still, its view never turning
            {
                guest.Driver.SubmitLocalInput(new PlayerInput { Pos = at, Facing = 0.3f });
                rig.Update(1f / 30f);
                Assert.False(m.PlayerById(id)!.Away, $"an idle guest was marked away at {t:0.0} s");
            }
            Assert.DoesNotContain(m.Events, e => e.Kind == "away" && e.Actor == id);
            guest.Frozen = true;                                   // but a silent phone is
            rig.Run(4f);
            Assert.True(m.PlayerById(id)!.Away);
        }

        [Fact]
        public void AGuestCannotTurnAiFillOnAndTheSwitchReachesEveryone()
        {
            var rig = new LoopbackRig(NetTestContent.Get(), Build, 3);
            var host = rig.AddPhone();
            host.Driver.CreateRoom("eu");
            rig.Run(2f, until: () => host.Driver.Phase == NetPhase.Lobby);
            Assert.False(host.Driver.AiFill);                                       // friends rooms start without AI
            var guest = rig.AddPhone();
            guest.Driver.JoinRoom(host.Session.Room);
            rig.Run(3f, until: () => host.Driver.Lobby.Count == 2);
            guest.Driver.SetAiFill(true);
            rig.Run(1f);
            Assert.False(host.Driver.AiFill);
            Assert.False(guest.Driver.AiFill);
            Assert.Equal(0, host.Driver.AiSeatsAtStart(2));
            host.Driver.SetAiFill(true);
            rig.Run(1f);
            Assert.True(guest.Driver.AiFill);
            Assert.Equal(2, guest.Driver.AiSeatsAtStart(2));
        }

        [Fact]
        public void AFinishedCaseGoesBackToTheLobbyAndTheNextCasePlays()
        {
            var rig = Room(3, aiFill: false);
            rig.Run(5f);
            var master = rig.Master()!;
            var m = master.Driver.Match!;
            foreach (var p in m.Players) { p.Life = LifeState.Echo; }                 // everyone lost: the case is over
            rig.Run(2f);
            Assert.All(rig.Phones, p => Assert.NotEqual(MatchOutcome.Running, p.Driver.Match!.Outcome));
            rig.Run(6f, until: () => rig.Phones.All(p => p.Driver.Phase == NetPhase.Lobby));
            Assert.All(rig.Phones, p => Assert.Equal(NetPhase.Lobby, p.Driver.Phase));
            Assert.Equal(3, master.Driver.Lobby.Count);
            Assert.All(rig.Phones, p => Assert.NotNull(p.Driver.Match));               // the end screens can still read it
            rig.Run(3f, until: () => master.Driver.AllReady);                          // the fake phones tap READY again
            Assert.True(master.Driver.AllReady);
            master.Driver.StartMatch();
            rig.Run(5f, until: () => rig.Phones.All(p => p.Driver.Phase == NetPhase.Playing && p.Driver.Match != m && p.Driver.Match!.Outcome == MatchOutcome.Running));
            var second = master.Driver.Match!;
            Assert.NotSame(m, second);
            rig.Run(20f);
            foreach (var p in rig.Phones.Where(p => p != master))
            {
                Assert.Equal(MatchOutcome.Running, p.Driver.Match!.Outcome);
                Assert.True(second.Tick - p.Driver.Match.Tick < SimTime.Seconds(1), "a guest is not following the second case");
                Assert.Equal(second.Options.Seed, p.Driver.Match.Options.Seed);
            }
        }
    }
}
