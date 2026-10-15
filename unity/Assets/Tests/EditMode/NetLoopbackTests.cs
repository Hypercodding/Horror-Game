using System;
using System.Collections.Generic;
using System.Linq;
using HollowLaws.Game.Sim;
using HollowLaws.Net;
using HollowLaws.Net.Loopback;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.State;
using NUnit.Framework;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>
    /// The network layer under Unity's own runtime: 3-5 phones on the in-process loopback cloud play a seeded match
    /// and stay consistent with the master; the master dies mid-chase and a new one carries on within 3 s; a phone
    /// backgrounds for 60 s, the AI holds its Warden, and the rejoin gets it back. (The same scenarios, longer, run
    /// under .NET in sim/HollowLaws.Net.Tests.)
    /// </summary>
    public class NetLoopbackTests
    {
        private const string Build = "editmode+n1s1";
        private const float Frame = 1f / 60f;

        private sealed class Checker
        {
            private readonly Dictionary<int, (Vec2 e, EntityState s, string doors, Vec2[] players)> _master = new Dictionary<int, (Vec2, EntityState, string, Vec2[])>();
            public int Compared, Mismatches;
            public string First = "";

            private static string Doors(Match m) =>
                string.Join(",", m.World.SaltLines.OrderBy(x => x, StringComparer.Ordinal)) + "|" + string.Join(",", m.World.LockedDoors.OrderBy(x => x, StringComparer.Ordinal)) + "|" +
                string.Join(",", m.World.CandlesLit.OrderBy(x => x, StringComparer.Ordinal)) + "|" + string.Join(",", m.World.ValvesOn.OrderBy(x => x, StringComparer.Ordinal));

            public void Record(Match m) => _master[m.Tick] = (m.Entity.Pos, m.Entity.State, Doors(m), m.Players.Select(p => p.Pos).ToArray());

            public void Check(string who, Match r)
            {
                if (!_master.TryGetValue(r.Tick, out var x)) return;
                Compared++;
                bool ok = Vec2.Distance(x.e, r.Entity.Pos) < 0.011f && x.s == r.Entity.State && x.doors == Doors(r);
                for (int i = 0; ok && i < x.players.Length && i < r.Players.Count; i++) ok = Vec2.Distance(x.players[i], r.Players[i].Pos) < 0.011f;
                if (!ok && Mismatches++ == 0) First = $"{who} at tick {r.Tick}";
            }

            public void Reset() { _master.Clear(); Compared = 0; Mismatches = 0; }
        }

        private static LoopbackRig Start(int phones, LinkProfile link, ulong seed = 42)
        {
            var rig = new LoopbackRig(SimContent.Load(), Build, seed);
            var host = rig.AddPhone(link: Copy(link));
            host.Driver.CreateRoom("eu");
            rig.Run(2f, until: () => host.Driver.Phase == NetPhase.Lobby);
            for (int i = 1; i < phones; i++) rig.AddPhone(link: Copy(link)).Driver.JoinRoom(host.Session.Room);
            rig.Run(5f, until: () => host.Driver.Lobby.Count == phones && host.Driver.AllReady);
            Assert.AreEqual(phones, host.Driver.Lobby.Count, "everyone in the lobby");
            host.Driver.StartMatch();
            rig.Run(5f, until: () => rig.Phones.All(p => p.Driver.Phase == NetPhase.Playing && p.Driver.LocalPlayerId != null));
            return rig;
        }

        private static LinkProfile Copy(LinkProfile l) => new LinkProfile(l.LatencyMs, l.JitterMs, l.Loss);

        private static void Run(LoopbackRig rig, Checker c, float seconds, Func<bool> until = null)
        {
            for (float t = 0; t < seconds; t += Frame)
            {
                rig.Update(Frame);
                var m = rig.Master();
                if (m != null && m.Driver.Match != null) c.Record(m.Driver.Match);
                foreach (var p in rig.Phones)
                    if (!p.Session.IsDead && !p.Driver.Acting && p.Driver.Match != null) c.Check(p.Session.Name, p.Driver.Match);
                if (until != null && until()) return;
            }
        }

        [Test]
        public void FourPhonesStayConsistent()
        {
            var rig = Start(4, new LinkProfile(60, 10));
            var c = new Checker();
            Run(rig, c, 40f);
            Assert.Greater(c.Compared, 4000);
            Assert.AreEqual(0, c.Mismatches, c.First);
        }

        [Test]
        public void FivePhonesWithLossAndLatencyStayConsistent()
        {
            var rig = Start(5, new LinkProfile(150, 20, 0.05f));
            var c = new Checker();
            Run(rig, c, 40f);
            Assert.Greater(c.Compared, 4000);
            Assert.AreEqual(0, c.Mismatches, c.First);
        }

        [Test]
        public void MasterLeavesMidChaseAndANewOneContinuesWithinThreeSeconds()
        {
            var rig = Start(4, new LinkProfile(60, 10));
            var c = new Checker();
            var first = rig.Master();
            Run(rig, c, 240f, () => first.Driver.Match.Entity.State == EntityState.Chase && first.Driver.Match.Tick > SimTime.Seconds(20));
            Assert.AreEqual(EntityState.Chase, first.Driver.Match.Entity.State, "no chase happened");
            int at = first.Driver.Match.Tick;
            rig.Cloud.Kill(first.Session);
            var survivors = rig.Phones.Where(p => p != first).ToList();
            Run(rig, c, 5f, () => rig.Master() != null && survivors.All(p => p.Driver.Acting || p.Driver.LastRecoverySeconds >= 0));
            var heir = rig.Master();
            Assert.IsNotNull(heir);
            Assert.AreNotEqual(EntityState.Dormant, heir.Driver.Match.Entity.State, "she must not reset");
            foreach (var p in survivors.Where(p => p != heir))
            {
                Debug.Log($"[NetLoopbackTests] {p.Session.Name}: master recovered in {p.Driver.LastRecoverySeconds:0.000} s");
                Assert.That(p.Driver.LastRecoverySeconds, Is.InRange(0.0, 3.0));
            }
            c.Reset();
            Run(rig, c, 20f);
            Assert.Greater(heir.Driver.Match.Tick, at + SimTime.Seconds(19));
            Assert.AreEqual(0, c.Mismatches, c.First);
        }

        [Test]
        public void BackgroundSixtySecondsTheWardenIsOutOfPlayAndRejoinPutsItBack()
        {
            var rig = Start(3, new LinkProfile(50, 5));
            var c = new Checker();
            Run(rig, c, 5f);
            var master = rig.Master();
            var phone = rig.Phones.First(p => p != master);
            string id = phone.Driver.LocalPlayerId;
            var me = master.Driver.Match.PlayerById(id);
            me.Inventory.Add("item.bell_clapper");
            me.Invulnerable = true;
            phone.Driver.NotifyBackground();
            rig.Run(0.5f);
            rig.Cloud.Kill(phone.Session);
            var heldAt = me.Pos;
            Run(rig, c, 60f);
            Assert.IsTrue(me.Away);
            Assert.IsFalse(me.IsBot, "never an AI in their place (owner 2026-10-15)");
            Assert.AreEqual(heldAt, me.Pos, "out of play: nobody walks it");
            var back = rig.AddPhone(phone.Session.Name + "'", token: phone.Driver.Settings.Who.PlayerToken);
            back.Driver.JoinRoom(master.Session.Room);
            Run(rig, c, 10f, () => back.Driver.LocalPlayerId == id && !me.Away);
            Assert.AreEqual(id, back.Driver.LocalPlayerId);
            Assert.IsFalse(me.Away);
            CollectionAssert.IsEmpty(me.Inventory);                 // back empty-handed (what it carried was dropped)
            Assert.AreEqual(0, c.Mismatches, c.First);
        }

        [Test]
        public void SnapshotRestoresBitExactInUnity()
        {
            var a = new Match(SimContent.Load(), new MatchOptions { Seed = 42, Humans = 0, Bots = 5 });
            a.Run(3000);
            var b = MatchSnapshot.Create(SimContent.Load(), MatchSnapshot.Take(a));
            int ea = a.Events.Count, eb = b.Events.Count;
            a.Run(2000);
            b.Run(2000);
            CollectionAssert.AreEqual(a.Events.Skip(ea).Select(e => e.Tick + e.Kind + e.Actor + e.Detail).ToList(),
                                      b.Events.Skip(eb).Select(e => e.Tick + e.Kind + e.Actor + e.Detail).ToList());
            CollectionAssert.AreEqual(MatchSnapshot.Take(a), MatchSnapshot.Take(b));
            Assert.Less(MatchSnapshot.Take(a).Length, 16 * 1024);
        }
    }
}
