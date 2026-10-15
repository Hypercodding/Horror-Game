using System;
using System.Collections.Generic;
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
    /// Whole matches over the loopback cloud: 3-5 phones, the master running the match and the others replicating it.
    /// Consistency is checked tick by tick: whenever a phone's replica is at tick T, its entity, Wardens, doors and
    /// progress must equal the master's at T (positions to the digest's centimetre).
    /// </summary>
    public class NetMatchTests
    {
        private const string Build = "test+n1s1";
        private readonly ITestOutputHelper _out;
        public NetMatchTests(ITestOutputHelper output) { _out = output; }

        private sealed class Rec
        {
            public Vec2 Entity;
            public EntityState State;
            public Vec2[] Players = Array.Empty<Vec2>();
            public string Doors = "";
            public ulong Clues;
            public int Marks;
        }

        private sealed class Checker
        {
            public readonly Dictionary<int, Rec> History = new Dictionary<int, Rec>();
            public int Compared, Mismatches;
            public string FirstMismatch = "";

            public static string Doors(Match m) =>
                string.Join(",", m.World.SaltLines.OrderBy(x => x)) + "|" + string.Join(",", m.World.LockedDoors.OrderBy(x => x)) + "|" +
                string.Join(",", m.World.CandlesLit.OrderBy(x => x)) + "|" + string.Join(",", m.World.ValvesOn.OrderBy(x => x)) + "|" +
                string.Join(",", m.World.LightsOff.OrderBy(x => x)) + "|" + string.Join(",", m.World.BlockedForPlayers.Keys.OrderBy(x => x));

            public void RecordMaster(Match m)
            {
                ulong clues = 0;
                for (int i = 0; i < m.Clues.Count; i++) if (m.Clues[i].Found) clues |= 1UL << i;
                History[m.Tick] = new Rec
                {
                    Entity = m.Entity.Pos, State = m.Entity.State, Players = m.Players.Select(p => p.Pos).ToArray(),
                    Doors = Doors(m), Clues = clues, Marks = m.MarkedLaws.Count,
                };
            }

            public void Check(string who, Match replica)
            {
                if (!History.TryGetValue(replica.Tick, out var r)) return;
                Compared++;
                ulong clues = 0;
                for (int i = 0; i < replica.Clues.Count; i++) if (replica.Clues[i].Found) clues |= 1UL << i;
                string? bad = null;
                if (Vec2.Distance(r.Entity, replica.Entity.Pos) > 0.011f) bad = $"entity {r.Entity} vs {replica.Entity.Pos}";
                else if (r.State != replica.Entity.State) bad = $"state {r.State} vs {replica.Entity.State}";
                else if (r.Doors != Doors(replica)) bad = $"doors {r.Doors} vs {Doors(replica)}";
                else if (r.Clues != clues) bad = "clues";
                else if (r.Marks != replica.MarkedLaws.Count) bad = "marks";
                else
                    for (int i = 0; i < r.Players.Length && i < replica.Players.Count; i++)
                        if (Vec2.Distance(r.Players[i], replica.Players[i].Pos) > 0.011f) bad = $"p{i + 1} {r.Players[i]} vs {replica.Players[i].Pos}";
                if (bad == null) return;
                if (Mismatches++ == 0) FirstMismatch = $"{who} tick {replica.Tick}: {bad}";
            }
        }

        private static LinkProfile Link(float ms, float jitter = 0, float loss = 0) => new LinkProfile(ms, jitter, loss);

        /// <summary>A room with <paramref name="phones"/> phones (the first creates it), everyone ready, the match started.</summary>
        private LoopbackRig Start(int phones, Func<int, LinkProfile> link, ulong seed = 42, int teamSize = 4, bool aiFill = true)
        {
            var rig = new LoopbackRig(NetTestContent.Get(), Build, seed);
            var host = rig.AddPhone(link: link(0));
            host.Driver.Settings.TeamSize = teamSize;
            host.Driver.Settings.AiFill = aiFill;
            host.Driver.CreateRoom("eu");
            rig.Run(2f, until: () => host.Driver.Phase == NetPhase.Lobby);
            Assert.Equal(NetPhase.Lobby, host.Driver.Phase);
            var code = host.Session.Room;
            for (int i = 1; i < phones; i++) rig.AddPhone(link: link(i)).Driver.JoinRoom(code);
            rig.Run(5f, until: () => host.Driver.Lobby.Count == phones && host.Driver.AllReady);
            Assert.Equal(phones, host.Driver.Lobby.Count);
            Assert.True(host.Driver.AllReady);
            host.Driver.StartMatch();
            rig.Run(5f, until: () => rig.Phones.All(p => p.Driver.Phase == NetPhase.Playing && p.Driver.Match != null && p.Driver.LocalPlayerId != null));
            Assert.All(rig.Phones, p => Assert.NotNull(p.Driver.LocalPlayerId));
            Assert.Equal(rig.Phones.Count, rig.Phones.Select(p => p.Driver.LocalPlayerId).Distinct().Count());
            return rig;
        }

        private static void RunChecked(LoopbackRig rig, Checker c, float seconds, Func<bool>? until = null)
        {
            const float frame = 1f / 60f;
            for (float t = 0; t < seconds; t += frame)
            {
                rig.Update(frame);
                var master = rig.Master();
                if (master?.Driver.Match != null) c.RecordMaster(master.Driver.Match);
                foreach (var p in rig.Phones)
                    if (!p.Session.IsDead && !p.Driver.Acting && p.Driver.Match != null) c.Check(p.Session.Name, p.Driver.Match);
                if (until != null && until()) return;
            }
        }

        private static List<string> Events(Match m, int upToTick) =>
            m.Events.Where(e => e.Tick <= upToTick).Select(e => $"{e.Tick}|{e.Kind}|{e.Actor}").ToList();

        [Theory]
        [InlineData(3, 30f, 0f, 0f)]
        [InlineData(4, 60f, 10f, 0f)]
        [InlineData(5, 150f, 20f, 0.05f)]
        public void PhonesStayConsistentWithTheMaster(int phones, float latencyMs, float jitterMs, float loss)
        {
            var rig = Start(phones, i => Link(latencyMs, jitterMs, loss));
            var c = new Checker();
            RunChecked(rig, c, 90f);
            var master = rig.Master()!.Driver.Match!;
            _out.WriteLine($"{phones} phones, {latencyMs} ms, {loss:P0} loss: tick {master.Tick}, {c.Compared} comparisons, {c.Mismatches} mismatches {c.FirstMismatch}");
            _out.WriteLine($"entity {master.Entity.State}, events {master.Events.Count}, keyframe {rig.Master()!.Driver.LastKeyframeBytes} B, digest {rig.Master()!.Driver.LastDigestBytes} B");
            Assert.True(master.Tick >= SimTime.Seconds(85));
            Assert.True(c.Compared > phones * 1000, $"only {c.Compared} comparisons");
            Assert.Equal(0, c.Mismatches);
            foreach (var p in rig.Phones.Where(p => !p.Driver.Acting))
            {
                var replica = p.Driver.Match!;
                int upTo = replica.Events.Count == 0 ? -1 : replica.Events[^1].Tick;
                Assert.Equal(Events(master, upTo), Events(replica, upTo));     // every event, once, in order
                Assert.True(master.Tick - replica.Tick < SimTime.Seconds(1), "replica fell behind");
            }
            // the humans really played: inputs moved them, and the master's view of them is their own
            Assert.True(master.Players.Count(p => !p.IsBot) == phones);
        }

        [Theory]
        [InlineData(60f, 10f, 0f)]
        [InlineData(150f, 20f, 0.05f)]
        public void MasterKilledMidChaseANewMasterContinuesWithinThreeSeconds(float latencyMs, float jitterMs, float loss)
        {
            var rig = Start(4, i => Link(latencyMs, jitterMs, loss));
            var c = new Checker();
            var first = rig.Master()!;
            RunChecked(rig, c, 240f, until: () => first.Driver.Match!.Entity.State == EntityState.Chase && first.Driver.Match.Tick > SimTime.Seconds(20));
            var before = first.Driver.Match!;
            _out.WriteLine($"killing the master at tick {before.Tick}, entity {before.Entity.State} at {before.Entity.Pos}");
            Assert.Equal(EntityState.Chase, before.Entity.State);
            int tickAtKill = before.Tick;
            int cluesAtKill = before.Clues.Count(x => x.Found), marksAtKill = before.MarkedLaws.Count;
            var oldMasterPlayer = first.Driver.LocalPlayerId!;
            rig.Cloud.Kill(first.Session);

            // the handover: phones may briefly show the old master's last tick and the new one's; then it must agree again
            var survivors = rig.Phones.Where(p => p != first).ToList();
            RunChecked(rig, c, 5f, until: () => rig.Master() != null && survivors.All(p => p.Driver.Acting || p.Driver.LastRecoverySeconds >= 0));
            var heir = rig.Master();
            Assert.NotNull(heir);
            Assert.NotSame(first, heir);
            var m = heir!.Driver.Match!;
            _out.WriteLine($"new master {heir.Session.Name} at tick {m.Tick}, entity {m.Entity.State}; handover window had {c.Mismatches} mismatches");
            // no visible reset: she is still after them, and nothing found or marked is forgotten
            Assert.NotEqual(EntityState.Dormant, m.Entity.State);
            Assert.True(m.Tick >= tickAtKill - 2, $"time went back from {tickAtKill} to {m.Tick}");
            Assert.True(m.Clues.Count(x => x.Found) >= cluesAtKill);
            Assert.True(m.MarkedLaws.Count >= marksAtKill);

            c.History.Clear(); c.Mismatches = 0; c.Compared = 0;
            RunChecked(rig, c, 30f);
            Assert.True(m.Tick > tickAtKill + SimTime.Seconds(28), $"the match did not go on (tick {m.Tick})");
            Assert.True(m.PlayerById(oldMasterPlayer)!.Away || m.PlayerById(oldMasterPlayer)!.IsBot, "the old master's Warden should be held by the AI");
            foreach (var p in survivors)
            {
                _out.WriteLine($"{p.Session.Name}: recovery {p.Driver.LastRecoverySeconds:0.000} s, epoch {p.Driver.MasterEpoch}");
                if (p == heir) continue;
                Assert.InRange(p.Driver.LastRecoverySeconds, 0.0, 3.0);
            }
            _out.WriteLine($"after the handover: {c.Compared} comparisons, {c.Mismatches} mismatches {c.FirstMismatch}");
            Assert.True(c.Compared > 1000);
            Assert.Equal(0, c.Mismatches);
        }

        [Fact]
        public void MasterLeavingProperlyHandsOverAtOnce()
        {
            var rig = Start(3, i => Link(40));
            var c = new Checker();
            RunChecked(rig, c, 20f);
            var first = rig.Master()!;
            first.Driver.Leave();
            rig.Phones.Remove(first);
            RunChecked(rig, c, 10f);
            var heir = rig.Master()!;
            Assert.NotSame(first, heir);
            foreach (var p in rig.Phones.Where(p => p != heir))
                Assert.InRange(p.Driver.LastRecoverySeconds, 0.0, 1.0);
            Assert.Equal(0, c.Mismatches);
        }

        [Fact]
        public void BackgroundedSixtySecondsTheWardenIsOutOfPlayAndTheRejoinPutsItBack()
        {
            var rig = Start(3, i => Link(50, 5));
            var c = new Checker();
            RunChecked(rig, c, 10f);
            var master = rig.Master()!;
            var away = rig.Phones.First(p => p != master);
            string id = away.Driver.LocalPlayerId!;
            var token = away.Driver.Settings.Who.PlayerToken;
            var name = away.Session.Name;
            var mm = master.Driver.Match!;
            var mine = mm.PlayerById(id)!;
            mine.SaltLeft = 2;
            mm.Components[0].CarriedBy = id;              // something they carried (test hook on the master)
            var code = master.Session.Room;

            away.Driver.NotifyBackground();
            rig.Run(0.5f);
            rig.Cloud.Kill(away.Session);                // the OS froze the app: silence
            var heldAt = mine.Pos;
            Assert.True(mine.Away, "the Warden should be out of play while they are away");
            Assert.Null(mm.Components[0].CarriedBy);      // dropped: the team can go on
            RunChecked(rig, c, 60f);
            Assert.True(mine.Away);
            Assert.False(mine.IsBot);                    // never an AI in their place (owner 2026-10-15)
            Assert.Equal(heldAt, mine.Pos);              // and nobody walked it
            foreach (var p in rig.Phones.Where(p => p != away && !p.Session.IsDead))
                Assert.True(p.Driver.Match!.PlayerById(id)!.Away, "every phone sees them away");

            // back: tear down, rejoin from scratch with the stored room and token
            var back = rig.AddPhone(name: name + "'", token: token);
            double t0 = rig.Cloud.Now;
            back.Driver.JoinRoom(code);
            RunChecked(rig, c, 10f, until: () => back.Driver.LocalPlayerId == id && !mine.Away && back.Driver.Match != null);
            double rejoin = rig.Cloud.Now - t0;
            _out.WriteLine($"rejoined as {back.Driver.LocalPlayerId} in {rejoin:0.00} s");
            Assert.Equal(id, back.Driver.LocalPlayerId);
            Assert.False(mine.Away);
            Assert.False(mine.IsBot);
            Assert.Equal(0, mine.SaltLeft);              // empty-handed
            Assert.InRange(rejoin, 0, 10);
            Assert.Contains(mm.Events, e => e.Kind == "returned" && e.Actor == id);
            var at = mine.Pos;
            RunChecked(rig, c, 10f);
            Assert.Equal(0, c.Mismatches);
            Assert.True(Vec2.Distance(at, mine.Pos) > 1f, "the rejoined player's inputs must drive the Warden again");
            Assert.True(Vec2.Distance(back.Warden.Pos, mine.Pos) < 0.5f);
        }

        [Fact]
        public void ALateHumanTakesAnAiSeat()
        {
            var rig = Start(2, i => Link(30));
            var master = rig.Master()!;
            Assert.Equal(4, master.Driver.Match!.Players.Count);           // two people, two AI
            rig.Run(10f);
            var late = rig.AddPhone();
            late.Driver.JoinRoom(master.Session.Room);
            rig.Run(5f, until: () => late.Driver.LocalPlayerId != null);
            Assert.Equal("p3", late.Driver.LocalPlayerId);
            Assert.False(master.Driver.Match!.PlayerById("p3")!.IsBot);
            Assert.Contains(master.Driver.Match.Events, e => e.Kind == "slot_claimed" && e.Actor == "p3");
        }

        [Fact]
        public void QuickPlayStartsWithAiAfterTheSearchWindowAndLateHumansReplaceThem()
        {
            var rig = new LoopbackRig(NetTestContent.Get(), Build, 5);
            var a = rig.AddPhone();
            a.Driver.StartQuickPlay();
            rig.Run(1f);
            var b = rig.AddPhone();
            b.Driver.StartQuickPlay();
            rig.Run(2f);
            Assert.Equal(NetPhase.Lobby, a.Driver.Phase);                  // still searching
            rig.Run(4f, until: () => a.Driver.Phase == NetPhase.Playing);
            Assert.Equal(NetPhase.Playing, a.Driver.Phase);
            rig.Run(2f);
            var m = a.Driver.Match!;
            Assert.Equal(2, m.Players.Count(p => !p.IsBot));
            Assert.Equal(2, m.Players.Count(p => p.IsBot));
            var c = rig.AddPhone();
            c.Driver.StartQuickPlay();
            rig.Run(4f, until: () => c.Driver.LocalPlayerId != null);
            Assert.Equal(a.Session.Room, c.Session.Room);
            Assert.Equal(3, m.Players.Count(p => !p.IsBot));
        }

        [Fact]
        public void ClientCommandsReachTheMasterOnceAndSurviveAMigration()
        {
            var rig = Start(3, i => Link(80, 10, 0.05f));
            rig.Run(5f);
            var master = rig.Master()!;
            var client = rig.Phones.First(p => p != master);
            var m = master.Driver.Match!;
            var law = m.Laws.First(l => !l.IsHidden).Def.Id;
            client.Driver.SendCommand(new MatchCommand(CommandKind.MarkLaw, "spoofed", law));
            client.Driver.SendCommand(new MatchCommand(CommandKind.Background, "p1"));   // not a client's to send: ignored
            rig.Run(3f);
            Assert.Contains(law, m.MarkedLaws);
            Assert.Single(m.Events.Where(e => e.Kind == "law_marked"));
            Assert.Equal(client.Driver.LocalPlayerId, m.Events.First(e => e.Kind == "law_marked").Actor);
            Assert.DoesNotContain(m.Players, p => p.Away);
            Assert.Contains(law, client.Driver.Match!.MarkedLaws);                        // and it came back down

            // a command sent just as the master dies is applied by the next one
            var other = m.Laws.First(l => !l.IsHidden && l.Def.Id != law).Def.Id;
            rig.Cloud.Kill(master.Session);
            client.Driver.SendCommand(new MatchCommand(CommandKind.MarkLaw, "", other));
            rig.Run(8f);
            var heir = rig.Master()!;
            Assert.Contains(other, heir.Driver.Match!.MarkedLaws);
        }

        [Fact]
        public void AMasterThatFreezesStepsDownAndGetsItsWardenBack()
        {
            var rig = Start(3, i => Link(50, 5));
            rig.Run(10f);
            var first = rig.Master()!;
            string id = first.Driver.LocalPlayerId!;
            first.Frozen = true;                          // a phone call: silent, but still in the room
            rig.Run(4f);
            var heir = rig.Master(first);
            Assert.NotNull(heir);
            Assert.True(heir!.Driver.Match!.PlayerById(id)!.Away);
            first.Frozen = false;                         // the call ends
            rig.Run(4f, until: () => !first.Driver.Acting && !heir.Driver.Match!.PlayerById(id)!.Away);
            Assert.False(first.Driver.Acting);
            var p = heir.Driver.Match!.PlayerById(id)!;
            Assert.False(p.Away);
            var at = p.Pos;
            rig.Run(6f);
            Assert.True(Vec2.Distance(at, p.Pos) > 1f, "its inputs must count again after stepping down");
        }

        [Fact]
        public void APeerCannotClaimAuthorityWithAHigherEpoch()
        {
            var rig = Start(3, i => Link(30));
            rig.Run(3f);
            var master = rig.Master()!;
            var liar = rig.Phones.First(p => p != master);
            var victim = rig.Phones.First(p => p != master && p != liar);
            int epoch = victim.Driver.MasterEpoch;
            var w = new HollowLaws.Sim.State.StateWriter();
            w.Byte((byte)NetMsg.Digest); w.Int(99); w.VarU(0);
            liar.Session.Send(NetTarget.Others, NetChannel.Reliable, w.Buffer, 0, w.Length);
            w.Reset(); w.Byte((byte)NetMsg.Refused);
            liar.Session.Send(victim.Session.LocalPeerId, NetChannel.Reliable, w.Buffer, 0, w.Length);
            rig.Run(2f);
            Assert.True(master.Driver.Acting);
            Assert.Equal(epoch, victim.Driver.MasterEpoch);
            Assert.Equal(NetPhase.Playing, victim.Driver.Phase);
        }

        [Fact]
        public void NoPhoneEverReceivesAnotherPlayersToken()
        {
            var rig = new LoopbackRig(NetTestContent.Get(), Build, 9);
            var received = new Dictionary<FakePhone, List<byte[]>>();
            FakePhone Add()
            {
                var p = rig.AddPhone(link: Link(30));
                received[p] = new List<byte[]>();
                p.Session.MessageReceived += (from, ch, seg) => { var b = new byte[seg.Count]; Buffer.BlockCopy(seg.Array!, seg.Offset, b, 0, seg.Count); received[p].Add(b); };
                return p;
            }
            var host = Add();
            host.Driver.CreateRoom("eu");
            rig.Run(2f, until: () => host.Driver.Phase == NetPhase.Lobby);
            var b = Add(); b.Driver.JoinRoom(host.Session.Room);
            var c = Add(); c.Driver.JoinRoom(host.Session.Room);
            rig.Run(4f, until: () => host.Driver.AllReady && host.Driver.Lobby.Count == 3);
            host.Driver.StartMatch();
            rig.Run(15f);
            var late = Add(); late.Driver.JoinRoom(host.Session.Room);
            rig.Run(5f);
            foreach (var p in rig.Phones.Where(p => p != host))
                foreach (var other in rig.Phones.Where(o => o != p))
                {
                    var token = System.Text.Encoding.UTF8.GetBytes(other.Driver.Settings.Who.PlayerToken);
                    Assert.DoesNotContain(received[p], m => IndexOf(m, token) >= 0);
                }
            // and the seats still work: everyone has one, matched by its key
            Assert.All(rig.Phones, p => Assert.NotNull(p.Driver.LocalPlayerId));
        }

        private static int IndexOf(byte[] hay, byte[] needle)
        {
            for (int i = 0; i + needle.Length <= hay.Length; i++)
            {
                int k = 0;
                while (k < needle.Length && hay[i + k] == needle[k]) k++;
                if (k == needle.Length) return i;
            }
            return -1;
        }

        [Fact]
        public void EveryEventOfTheNewMasterReachesThePhonesAfterAHandover()
        {
            var rig = Start(4, i => Link(80, 15, 0.03f));
            rig.Run(30f);
            var first = rig.Master()!;
            rig.Cloud.Kill(first.Session);
            rig.Run(4f, until: () => rig.Master() != null && rig.Master() != first);
            var heir = rig.Master()!;
            int from = heir.Driver.Match!.Tick;
            rig.Run(20f);
            var m = heir.Driver.Match!;
            var heirEvents = m.Events.Where(e => e.Tick >= from).Select(e => $"{e.Tick}|{e.Kind}|{e.Actor}").ToList();
            Assert.NotEmpty(heirEvents);
            foreach (var p in rig.Phones.Where(p => p != first && p != heir))
            {
                var mine = p.Driver.Match!.Events.Where(e => e.Tick >= from).Select(e => $"{e.Tick}|{e.Kind}|{e.Actor}").ToList();
                int upTo = mine.Count == 0 ? 0 : heirEvents.Count(e => int.Parse(e.Split('|')[0]) <= p.Driver.Match.Tick - 1);
                Assert.Equal(heirEvents.Take(upTo), mine.Take(upTo));
                Assert.True(mine.Count >= upTo);
            }
        }

        [Fact]
        public void ACommandIsKeptUntilAKeyframeHoldsIt()
        {
            var rig = Start(2, i => Link(50));
            rig.Run(3f);
            var master = rig.Master()!;
            var client = rig.Phones.First(p => p != master);
            var law = master.Driver.Match!.Laws.First(l => !l.IsHidden).Def.Id;
            client.Driver.SendCommand(new MatchCommand(CommandKind.MarkLaw, "", law));
            Assert.Equal(1, client.Driver.PendingCommands);
            rig.Run(0.4f, until: () => client.Driver.Match!.MarkedLaws.Contains(law));
            Assert.Contains(law, client.Driver.Match!.MarkedLaws);         // acknowledged by a digest...
            rig.Run(1.2f);
            Assert.Equal(0, client.Driver.PendingCommands);                 // ...and released once a keyframe holds it
        }

        [Fact]
        public void RemotePosesGlideBetweenDigestsInsteadOfJumping()
        {
            var rig = Start(2, i => Link(120, 30, 0.05f));
            rig.Run(25f);
            var client = rig.Phones.First(p => !p.Driver.Acting);
            float worst = 0f;
            Assert.True(client.Driver.EntityPose(out var last, out _));
            for (int f = 0; f < 600; f++)                     // 10 s at 60 fps
            {
                rig.Update(1f / 60f);
                Assert.True(client.Driver.EntityPose(out var now, out _));
                if (now.Floor == last.Floor) worst = Math.Max(worst, Vec2.Distance(now, last));
                last = now;
            }
            _out.WriteLine($"largest entity step between frames: {worst:0.000} m");
            Assert.InRange(worst, 0f, 0.25f);                  // ~ chase speed / 60 fps, never a digest-sized jump
        }

        [Fact]
        public void AMasterGoingToTheBackgroundHandsOverAtOnce()
        {
            var rig = Start(3, i => Link(60, 10));
            rig.Run(10f);
            var first = rig.Master()!;
            string id = first.Driver.LocalPlayerId!;
            int tick = first.Driver.Match!.Tick;
            first.Driver.NotifyBackground();
            rig.Run(0.3f);
            first.Frozen = true;                                      // a phone call: the app stops right after
            double t0 = rig.Cloud.Now;
            rig.Run(3f, until: () => rig.Master() != null && rig.Master() != first);
            var heir = rig.Master()!;
            _out.WriteLine($"handover in {rig.Cloud.Now - t0:0.00} s");
            Assert.NotSame(first, heir);
            Assert.True(rig.Cloud.Now - t0 < 0.5);
            rig.Run(2f);
            Assert.True(heir.Driver.Match!.PlayerById(id)!.Away);        // the AI holds the caller's Warden
            Assert.True(heir.Driver.Match.Tick > tick);
        }

        [Fact]
        public void APhoneCannotTakeASecondSeatWithAnotherToken()
        {
            var rig = Start(2, i => Link(30));
            rig.Run(3f);
            var master = rig.Master()!;
            var cheat = rig.Phones.First(p => p != master);
            int humans = master.Driver.Match!.Players.Count(p => !p.IsBot);
            var w = new HollowLaws.Sim.State.StateWriter();
            w.Byte((byte)NetMsg.Hello); w.Str("another-token"); w.Str("Mallory");
            cheat.Session.Send(NetTarget.Master, NetChannel.Reliable, w.Buffer, 0, w.Length);
            rig.Run(2f);
            Assert.Equal(humans, master.Driver.Match.Players.Count(p => !p.IsBot));
        }
    }
}
