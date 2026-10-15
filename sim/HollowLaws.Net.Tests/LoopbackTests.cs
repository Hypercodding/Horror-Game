using System.Collections.Generic;
using HollowLaws.Net.Loopback;
using Xunit;

namespace HollowLaws.Net.Tests
{
    /// <summary>The loopback transport behaves like the cloud: rooms, every join failure, latency, master handover.</summary>
    public class LoopbackTests
    {
        private const string Build = "test+n1s1";

        private static NetJoinRequest Who(string name, string build = Build) => new NetJoinRequest { PlayerName = name, PlayerToken = name, BuildKey = build };

        private static JoinResult Await(LoopbackCloud cloud, LoopbackNetSession s, float seconds = 2f)
        {
            JoinResult? got = null;
            s.JoinCompleted += r => got = r;
            for (float t = 0; t < seconds && got == null; t += 0.01f) { cloud.Advance(0.01f); s.Poll(); }
            Assert.NotNull(got);
            return got!.Value;
        }

        [Fact]
        public void CreateThenJoinByCode()
        {
            var cloud = new LoopbackCloud();
            var a = cloud.Connect("A", new LinkProfile(40));
            a.CreateRoom("eu", false, Who("A"));
            var ra = Await(cloud, a);
            Assert.True(ra.Ok);
            Assert.True(ra.Created);
            Assert.Equal("EU", ra.Code.Region);
            Assert.True(a.IsMaster);

            var b = cloud.Connect("B", new LinkProfile(60));
            b.JoinRoom(ra.Code, Who("B"));
            var rb = Await(cloud, b);
            Assert.True(rb.Ok);
            Assert.False(b.IsMaster);
            Assert.Equal(a.LocalPeerId, b.MasterPeerId);
            Assert.Equal(2, b.Peers.Count);
            for (int i = 0; i < 20; i++) { cloud.Advance(0.01f); a.Poll(); }
            Assert.Equal(2, a.Peers.Count);
        }

        [Fact]
        public void EveryJoinFailureCanBeTriggered()
        {
            var cloud = new LoopbackCloud();
            var full = cloud.AddRoom("eu", Build, ghosts: 5);
            var closed = cloud.AddRoom("eu", Build, open: false);
            var old = cloud.AddRoom("eu", "old+n0s1");
            var far = cloud.AddRoom("us", Build);
            var cases = new List<(RoomCode code, JoinFailure expect)>
            {
                (full.Code, JoinFailure.Full),
                (closed.Code, JoinFailure.Closed),
                (old.Code, JoinFailure.WrongVersion),
                (new RoomCode("EU", far.Code.Key), JoinFailure.WrongRegion),
                (new RoomCode("EU", "00000"), JoinFailure.NotFound),
            };
            int n = 0;
            foreach (var (code, expect) in cases)
            {
                var s = cloud.Connect("P" + n++);
                s.JoinRoom(code, Who("P"));
                var r = Await(cloud, s);
                Assert.Equal(expect, r.Failure);
                Assert.Equal(NetConnectionState.Failed, s.State);
                if (expect == JoinFailure.WrongRegion) Assert.Equal("us", r.Detail);
            }
            var offline = cloud.Connect("Off", new LinkProfile { Offline = true });
            offline.JoinRoom(full.Code, Who("Off"));
            Assert.Equal(JoinFailure.Network, Await(cloud, offline).Failure);
        }

        [Fact]
        public void QuickPlayFillsOneRoomOfTheSameBuild()
        {
            var cloud = new LoopbackCloud();
            var a = cloud.Connect("A");
            a.QuickPlay(Who("A"));
            var ra = Await(cloud, a);
            Assert.True(ra.Created && ra.QuickPlay);
            Assert.Equal("eu", a.Region);                   // the best ping
            var b = cloud.Connect("B");
            b.QuickPlay(Who("B"));
            var rb = Await(cloud, b);
            Assert.False(rb.Created);
            Assert.Equal(ra.Code, rb.Code);
            var c = cloud.Connect("C");
            c.QuickPlay(Who("C", build: "other+n1s1"));
            var rc = Await(cloud, c);
            Assert.True(rc.Created);                         // another build never lands in their room
            Assert.NotEqual(ra.Code, rc.Code);
        }

        [Fact]
        public void LatencyIsApplied()
        {
            var cloud = new LoopbackCloud();
            var a = cloud.Connect("A", new LinkProfile(100));
            a.CreateRoom("eu", false, Who("A"));
            var code = Await(cloud, a).Code;
            var b = cloud.Connect("B", new LinkProfile(50));
            b.JoinRoom(code, Who("B"));
            Await(cloud, b);
            double sentAt = -1, gotAt = -1;
            b.MessageReceived += (from, ch, data) => gotAt = cloud.Now;
            for (int i = 0; i < 50; i++) { cloud.Advance(0.01f); a.Poll(); b.Poll(); }
            sentAt = cloud.Now;
            a.Send(NetTarget.Others, NetChannel.Reliable, new byte[] { 1, 2, 3 }, 0, 3);
            for (int i = 0; i < 100 && gotAt < 0; i++) { cloud.Advance(0.005f); a.Poll(); b.Poll(); }
            Assert.InRange(gotAt - sentAt, 0.145, 0.16);    // 100 ms up + 50 ms down
        }

        [Fact]
        public void AKilledMasterIsReplacedOnRequestOrAfterTheTimeout()
        {
            var cloud = new LoopbackCloud { DisconnectTimeoutS = 10f };
            var a = cloud.Connect("A");
            a.CreateRoom("eu", false, Who("A"));
            var code = Await(cloud, a).Code;
            var b = cloud.Connect("B");
            var c = cloud.Connect("C");
            b.JoinRoom(code, Who("B")); Await(cloud, b);
            c.JoinRoom(code, Who("C")); Await(cloud, c);
            cloud.Kill(a);
            int masterSeenByC = -1;
            c.MasterChanged += m => masterSeenByC = m;
            for (int i = 0; i < 100; i++) { cloud.Advance(0.01f); b.Poll(); c.Poll(); }
            Assert.Equal(a.LocalPeerId, b.MasterPeerId);     // the cloud does not know yet
            b.RequestMasterTakeover();                       // only 1 s of silence: refused (Fusion's 2 s idle rule)
            for (int i = 0; i < 30; i++) { cloud.Advance(0.01f); b.Poll(); c.Poll(); }
            Assert.False(b.IsMaster);
            for (int i = 0; i < 80; i++) { cloud.Advance(0.01f); b.Poll(); c.Poll(); }
            b.RequestMasterTakeover();                       // 2.1 s: granted
            for (int i = 0; i < 30; i++) { cloud.Advance(0.01f); b.Poll(); c.Poll(); }
            Assert.True(b.IsMaster);
            Assert.Equal(b.LocalPeerId, masterSeenByC);
            Assert.Equal(3, c.Peers.Count);                  // A is still "in" the room until the timeout
            for (int i = 0; i < 900; i++) { cloud.Advance(0.01f); b.Poll(); c.Poll(); }
            Assert.Equal(2, c.Peers.Count);
        }

        [Fact]
        public void AHealthyMasterCannotBeTakenOver()
        {
            var cloud = new LoopbackCloud();
            var a = cloud.Connect("A");
            a.CreateRoom("eu", false, Who("A"));
            var code = Await(cloud, a).Code;
            var b = cloud.Connect("B");
            b.JoinRoom(code, Who("B")); Await(cloud, b);
            // A keeps talking (a digest every tick); B's own link was down and it asks anyway
            for (int i = 0; i < 300; i++)
            {
                cloud.Advance(0.01f);
                a.Send(NetTarget.Others, NetChannel.Unreliable, new byte[] { 8 }, 0, 1);
                a.Poll(); b.Poll();
                if (i % 25 == 0) b.RequestMasterTakeover();
            }
            Assert.True(a.IsMaster);
            Assert.False(b.IsMaster);
        }
    }
}
