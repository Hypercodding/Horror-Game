using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using HollowLaws.Game.Sim;
using HollowLaws.Net;
using HollowLaws.Net.Fusion;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace HollowLaws.Tests
{
    /// <summary>
    /// Against the real Photon cloud (two Fusion runners in this process, multi-peer mode). Opt-in: set
    /// HL_ONLINE_TESTS=1 (and have config/photon.secret.json synced); otherwise ignored, so normal runs stay offline.
    /// </summary>
    public class PhotonOnlineTests
    {
        private readonly List<INetSession> _sessions = new List<INetSession>();
        private readonly List<NetMatchDriver> _drivers = new List<NetMatchDriver>();

        private static void RequireOnline()
        {
            if (Environment.GetEnvironmentVariable("HL_ONLINE_TESTS") != "1") Assert.Ignore("set HL_ONLINE_TESTS=1 to run against Photon");
            if (!PhotonOnline.Ready) Assert.Ignore("no Photon App ID synced (scripts/sync_sim.sh)");
            LogAssert.ignoreFailingMessages = true;   // Fusion logs an error for multi-peer runners without a network scene
        }

        [SetUp]
        public void SetUp()
        {
            PhotonOnline.MultiPeerForTests = true;
            LogAssert.ignoreFailingMessages = true;       // Fusion logs an error for multi-peer runners without a network scene
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var d in _drivers) d.Dispose();
            foreach (var s in _sessions) s.Leave();
            _drivers.Clear();
            _sessions.Clear();
            PhotonOnline.MultiPeerForTests = false;
        }

        private INetSession NewSession()
        {
            var s = PhotonOnline.CreateSession(voice: false);
            _sessions.Add(s);
            return s;
        }

        private static NetJoinRequest Who(string name, string build = "online-test+n1s1") => new NetJoinRequest { PlayerName = name, PlayerToken = "tok-" + name, BuildKey = build };

        private IEnumerator Until(Func<bool> done, float seconds, string what)
        {
            var sw = Stopwatch.StartNew();
            while (!done() && sw.Elapsed.TotalSeconds < seconds)
            {
                foreach (var s in _sessions) s.Poll();
                yield return null;
            }
            Assert.IsTrue(done(), "timed out: " + what);
            Debug.Log($"[PhotonOnline] {what}: {sw.Elapsed.TotalSeconds:0.00} s");
        }

        private static IEnumerator Await(INetSession s, Action<JoinResult> got)
        {
            JoinResult? r = null;
            s.JoinCompleted += x => r = x;
            var sw = Stopwatch.StartNew();
            while (r == null && sw.Elapsed.TotalSeconds < 25) { s.Poll(); yield return null; }
            Assert.IsNotNull(r, "no join result");
            got(r.Value);
        }

        [UnityTest]
        public IEnumerator CreateJoinMessagesFailuresAndHandoverOnRealPhoton()
        {
            RequireOnline();
            var a = NewSession();
            var sw = Stopwatch.StartNew();
            a.CreateRoom(PhotonOnline.FixedRegion, false, Who("A"));
            JoinResult ra = default;
            yield return Await(a, r => ra = r);
            Assert.IsTrue(ra.Ok, "create failed: " + ra.Failure + " " + ra.Detail);
            Assert.IsTrue(ra.Created);
            Assert.IsTrue(a.IsMaster);
            Debug.Log($"[PhotonOnline] created {ra.Code} in {sw.Elapsed.TotalSeconds:0.00} s (region {a.Region}, rtt {a.RttMs} ms)");

            yield return Until(() => false || sw.Elapsed.TotalSeconds > 9.5, 12, "host settles");
            Debug.Log("[PhotonOnline] host before the join: " + PhotonOnline.Describe(a));
            var b = NewSession();
            sw.Restart();
            b.JoinRoom(RoomCode.TryParse(ra.Code.ToString().ToLowerInvariant(), out var typed) == RoomCodeError.None ? typed : ra.Code, Who("B"));
            JoinResult rb = default;
            yield return Await(b, r => rb = r);
            Assert.IsTrue(rb.Ok, "join failed: " + rb.Failure);
            Assert.IsFalse(rb.Created);
            Debug.Log($"[PhotonOnline] joined by code in {sw.Elapsed.TotalSeconds:0.00} s");
            var waitPeers = Until(() => a.Peers.Count == 2 && b.Peers.Count == 2 && b.MasterPeerId == a.LocalPeerId, 10, "both see two peers and the same master");
            while (true)
            {
                bool more;
                try { more = waitPeers.MoveNext(); }
                catch (Exception) { Debug.Log($"[PhotonOnline] peers A={a.Peers.Count} B={b.Peers.Count} B.master={b.MasterPeerId} A.local={a.LocalPeerId} A.master={a.MasterPeerId} B.local={b.LocalPeerId}"); throw; }
                if (!more) break;
                yield return waitPeers.Current;
            }

            // messages: unreliable to the master, reliable small (RPC) and large (reliable data) to the others
            var gotA = new List<byte[]>(); var gotB = new List<byte[]>();
            a.MessageReceived += (from, ch, seg) => { var x = new byte[seg.Count]; Buffer.BlockCopy(seg.Array, seg.Offset, x, 0, seg.Count); gotA.Add(x); };
            b.MessageReceived += (from, ch, seg) => { var x = new byte[seg.Count]; Buffer.BlockCopy(seg.Array, seg.Offset, x, 0, seg.Count); gotB.Add(x); };
            var small = new byte[60]; small[0] = 6; small[59] = 42;
            for (int i = 0; i < 10; i++) b.Send(NetTarget.Master, NetChannel.Unreliable, small, 0, small.Length);
            var big = new byte[2500]; for (int i = 0; i < big.Length; i++) big[i] = (byte)i;
            var mid = new byte[120]; mid[0] = 9;
            a.Send(NetTarget.Others, NetChannel.Reliable, mid, 0, mid.Length);
            a.Send(NetTarget.Others, NetChannel.Reliable, big, 0, big.Length);
            yield return Until(() => gotA.Count > 0 && gotB.Count >= 2, 10, "messages both ways");
            Assert.AreEqual(42, gotA[0][59]);
            Assert.IsTrue(gotB.Exists(x => x.Length == 120 && x[0] == 9));
            Assert.IsTrue(gotB.Exists(x => x.Length == 2500 && x[2499] == unchecked((byte)2499)));

            // failures: a code nobody uses, and a room of another build
            var c = NewSession();
            c.JoinRoom(new RoomCode(ra.Code.Region, ra.Code.Key == "00000" ? "11111" : "00000"), Who("C"));
            JoinResult rc = default;
            yield return Await(c, r => rc = r);
            Assert.AreEqual(JoinFailure.NotFound, rc.Failure);
            var d = NewSession();
            d.JoinRoom(ra.Code, Who("D", build: "other+n1s1"));
            JoinResult rd = default;
            yield return Await(d, r => rd = r);
            Assert.AreEqual(JoinFailure.WrongVersion, rd.Failure);

            // the host leaves: Photon makes B the master
            sw.Restart();
            a.Leave();
            yield return Until(() => b.IsMaster, 10, "B becomes master after A leaves");
            Debug.Log($"[PhotonOnline] master handover after a proper leave: {sw.Elapsed.TotalSeconds:0.00} s");
        }

        [UnityTest]
        public IEnumerator TwoPhonesPlayAMatchOverPhoton()
        {
            RequireOnline();
            var content = SimContent.Load();
            NetMatchDriver Driver(INetSession s, string name)
            {
                var d = new NetMatchDriver(s, content, new NetMatchSettings { Who = Who(name), NewSeed = () => 42UL }) { Telemetry = new LogTelemetry(name) };
                _drivers.Add(d);
                return d;
            }
            var host = Driver(NewSession(), "Host");
            var guest = Driver(NewSession(), "Guest");
            host.CreateRoom(PhotonOnline.FixedRegion);
            yield return Run(() => host.Phase == NetPhase.Lobby, 25, "host room");
            guest.JoinRoom(host.Session.Room);
            yield return Run(() => host.Lobby.Count == 2, 20, "guest in the lobby");
            guest.SetReady(true);
            yield return Run(() => host.AllReady, 10, "everyone ready");
            host.StartMatch();
            yield return Run(() => guest.Match != null && guest.LocalPlayerId != null && guest.Match.Tick > 60, 20, "guest replicates the match");
            Assert.AreEqual("p2", guest.LocalPlayerId);
            Assert.That(host.Match.Tick - guest.Match.Tick, Is.LessThan(20), "the replica keeps up");
            Debug.Log($"[PhotonOnline] before the host leaves: guest keyframe {guest.LastKeyframeBytes} B, digest {guest.LastDigestBytes} B, epoch {guest.MasterEpoch}");
            var sw = Stopwatch.StartNew();
            host.Leave();
            yield return Run(() => guest.Acting && guest.Match.Tick > 0, 10, "guest takes over the match");
            Debug.Log($"[PhotonOnline] driver handover after the host left: {sw.Elapsed.TotalSeconds:0.00} s; host digest {host.LastDigestBytes} B, keyframe {host.LastKeyframeBytes} B");
            int t = guest.Match.Tick;
            yield return Run(() => guest.Match.Tick > t + 40, 10, "the match runs on");
        }

        /// <summary>A guest who leaves on purpose (Bye, then the link closes): the host sees a leave, not a lost link
        /// (owner 2026-10-15: the Warden is gone for good and nobody takes it over).</summary>
        [UnityTest]
        public IEnumerator AGuestsDeliberateLeaveReachesTheHostOverPhoton()
        {
            RequireOnline();
            var content = SimContent.Load();
            NetMatchDriver Driver(INetSession s, string name)
            {
                var d = new NetMatchDriver(s, content, new NetMatchSettings { Who = Who(name), NewSeed = () => 9UL }) { Telemetry = new LogTelemetry(name) };
                _drivers.Add(d);
                return d;
            }
            var host = Driver(NewSession(), "Host");
            var guest = Driver(NewSession(), "Guest");
            host.CreateRoom(PhotonOnline.FixedRegion);
            yield return Run(() => host.Phase == NetPhase.Lobby, 25, "host room");
            guest.JoinRoom(host.Session.Room);
            yield return Run(() => host.Lobby.Count == 2, 20, "guest in the lobby");
            guest.SetReady(true);
            yield return Run(() => host.AllReady, 10, "everyone ready");
            host.StartMatch();
            yield return Run(() => guest.Match != null && guest.LocalPlayerId != null && guest.Match.Tick > 60, 20, "guest replicates the match");
            string id = guest.LocalPlayerId;
            var sw = Stopwatch.StartNew();
            guest.LeaveGracefully();
            yield return Run(() => host.Match.PlayerById(id).Life == HollowLaws.Sim.Model.LifeState.Left, 10, "the host sees the leave");
            Debug.Log($"[PhotonOnline] a deliberate leave reached the host in {sw.Elapsed.TotalSeconds:0.00} s");
            yield return Run(() => guest.Phase == NetPhase.Idle, 5, "the guest's link closes after the Bye");
            Assert.IsFalse(host.Match.PlayerById(id).IsBot, "never an AI in their place");
            Assert.IsTrue(host.Match.Events.Exists(e => e.Kind == "left" && e.Actor == id && e.Detail == "left"));
            Assert.IsFalse(host.Match.Events.Exists(e => e.Kind == "away" && e.Actor == id), "a leave, not a lost link");
        }

        /// <summary>
        /// Measured: a host whose app hangs while its transport stays connected is replaced only when Photon drops it
        /// (~10 s): Fusion grants a reassign request only for an idle connection. A paused host hands over at once
        /// (next test); a killed process should hit the 2 s rule, which needs two real devices to check (net-tests C).
        /// </summary>
        [UnityTest]
        public IEnumerator AFrozenHostIsReplacedByFusionsReassign()
        {
            RequireOnline();
            var content = SimContent.Load();
            NetMatchDriver Driver(INetSession s, string name)
            {
                var d = new NetMatchDriver(s, content, new NetMatchSettings { Who = Who(name), NewSeed = () => 7UL }) { Telemetry = new LogTelemetry(name) };
                _drivers.Add(d);
                return d;
            }
            var host = Driver(NewSession(), "Host");
            var guest = Driver(NewSession(), "Guest");
            host.CreateRoom(PhotonOnline.FixedRegion);
            yield return Run(() => host.Phase == NetPhase.Lobby, 25, "host room");
            guest.JoinRoom(host.Session.Room);
            yield return Run(() => host.Lobby.Count == 2, 20, "guest in the lobby");
            guest.SetReady(true);
            yield return Run(() => host.AllReady, 10, "everyone ready");
            host.StartMatch();
            yield return Run(() => guest.Match != null && guest.Match.Tick > 60, 20, "guest replicates the match");
            _drivers.Remove(host);                       // the host app stops: no updates, no traffic
            PhotonOnline.Freeze(host.Session, true);
            var sw = Stopwatch.StartNew();
            yield return Run(() => guest.Acting, 15, "guest takes over a frozen host");
            Debug.Log($"[PhotonOnline] frozen host replaced after {sw.Elapsed.TotalSeconds:0.00} s; guest saw {guest.LastRecoverySeconds:0.00} s without digests (it is the new master)");
            int t = guest.Match.Tick;
            yield return Run(() => guest.Match.Tick > t + 40, 10, "the match runs on");
            PhotonOnline.Freeze(host.Session, false);
            _drivers.Add(host);
        }

        [UnityTest]
        public IEnumerator AHostGoingToTheBackgroundHandsOverOnPhoton()
        {
            RequireOnline();
            var content = SimContent.Load();
            NetMatchDriver Driver(INetSession s, string name)
            {
                var d = new NetMatchDriver(s, content, new NetMatchSettings { Who = Who(name), NewSeed = () => 9UL }) { Telemetry = new LogTelemetry(name) };
                _drivers.Add(d);
                return d;
            }
            var host = Driver(NewSession(), "Host");
            var guest = Driver(NewSession(), "Guest");
            host.CreateRoom(PhotonOnline.FixedRegion);
            yield return Run(() => host.Phase == NetPhase.Lobby, 25, "host room");
            guest.JoinRoom(host.Session.Room);
            yield return Run(() => host.Lobby.Count == 2, 20, "guest in the lobby");
            guest.SetReady(true);
            yield return Run(() => host.AllReady, 10, "everyone ready");
            host.StartMatch();
            yield return Run(() => guest.Match != null && guest.Match.Tick > 60, 20, "guest replicates the match");
            var sw = Stopwatch.StartNew();
            host.NotifyBackground();                       // a phone call: OnApplicationPause(true)
            for (int i = 0; i < 3; i++) { host.Update(0.016f); yield return null; }
            _drivers.Remove(host);
            PhotonOnline.Freeze(host.Session, true);       // ...and the app stops
            yield return Run(() => guest.Acting, 10, "guest takes over from a host gone to the background");
            Debug.Log($"[PhotonOnline] background handover: {sw.Elapsed.TotalSeconds:0.00} s");
            Assert.Less(sw.Elapsed.TotalSeconds, 3.0);
            int t = guest.Match.Tick;
            yield return Run(() => guest.Match.Tick > t + 40, 10, "the match runs on");
            PhotonOnline.Freeze(host.Session, false);
            _drivers.Add(host);
        }

        private sealed class LogTelemetry : INetTelemetry
        {
            private readonly string _who;
            public LogTelemetry(string who) { _who = who; }
            public void NetEvent(string kind, string detail) => Debug.Log($"[PhotonOnline] {_who} {kind}: {detail}");
        }

        private IEnumerator Run(Func<bool> done, float seconds, string what)
        {
            var sw = Stopwatch.StartNew();
            float last = Time.realtimeSinceStartup;
            while (!done() && sw.Elapsed.TotalSeconds < seconds)
            {
                float now = Time.realtimeSinceStartup;
                foreach (var d in _drivers) d.Update(now - last);
                last = now;
                yield return null;
            }
            Assert.IsTrue(done(), "timed out: " + what);
            Debug.Log($"[PhotonOnline] {what}: {sw.Elapsed.TotalSeconds:0.00} s");
        }
    }
}
