using System;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.State;
using Xunit;
using Xunit.Abstractions;

namespace HollowLaws.Sim.Tests
{
    /// <summary>The per-tick digest keeps a never-stepped replica in step with the master (poses, doors, progress).</summary>
    public class TickDigestTests
    {
        private readonly ITestOutputHelper _out;
        public TickDigestTests(ITestOutputHelper output) { _out = output; }

        [Fact]
        public void AReplicaFedOnlyDigestsMatchesTheMaster()
        {
            var master = new Match(TestContent.Get(), new MatchOptions { Seed = 42, Humans = 0, Bots = 5 });
            var replica = MatchSnapshot.Create(TestContent.Get(), MatchSnapshot.Take(master));
            var w = new StateWriter();
            var r = new StateReader();
            int maxSize = 0;
            for (int t = 0; t < 12000 && master.Outcome == MatchOutcome.Running; t++)
            {
                master.Step();
                w.Reset(); TickDigest.Write(master, w);
                maxSize = Math.Max(maxSize, w.Length);
                r.Begin(w.Segment);
                TickDigest.Apply(replica, r);
                Assert.Equal(0, r.Remaining);
                Assert.Equal(master.Tick, replica.Tick);
                Assert.True(Vec2.Distance(master.Entity.Pos, replica.Entity.Pos) < 0.01f);
                Assert.Equal(master.Entity.State, replica.Entity.State);
                for (int i = 0; i < master.Players.Count; i++)
                {
                    Assert.True(Vec2.Distance(master.Players[i].Pos, replica.Players[i].Pos) < 0.01f);
                    Assert.Equal(master.Players[i].Life, replica.Players[i].Life);
                    Assert.Equal(master.Players[i].HiddenIn, replica.Players[i].HiddenIn);
                }
                Assert.True(master.World.SaltLines.SetEquals(replica.World.SaltLines));
                Assert.True(master.World.LockedDoors.SetEquals(replica.World.LockedDoors));
                Assert.True(master.World.CandlesLit.SetEquals(replica.World.CandlesLit));
                Assert.True(master.World.LightsOff.SetEquals(replica.World.LightsOff));
                Assert.True(master.World.ValvesOn.SetEquals(replica.World.ValvesOn));
                Assert.Equal(master.Clues.Select(c => c.Found), replica.Clues.Select(c => c.Found));
                Assert.Equal(master.Components.Select(c => (c.CarriedBy, c.Delivered)), replica.Components.Select(c => (c.CarriedBy, c.Delivered)));
                Assert.True(master.MarkedLaws.SetEquals(replica.MarkedLaws));
                Assert.Equal(master.BindStep, replica.BindStep);
                Assert.Equal(master.Outcome, replica.Outcome);
            }
            _out.WriteLine($"largest digest (5 players): {maxSize} bytes");
            Assert.InRange(maxSize, 1, 256);
        }

        [Fact]
        public void PosesOnlyOverlayLeavesSetsAndTimersAlone()
        {
            var master = new Match(TestContent.Get(), new MatchOptions { Seed = 7, Humans = 0, Bots = 4 });
            master.Run(3000);
            var keyframe = MatchSnapshot.Take(master);
            master.Run(15);
            var w = new StateWriter();
            w.Reset(); TickDigest.Write(master, w);
            var heir = MatchSnapshot.Create(TestContent.Get(), keyframe);
            var salt = heir.World.SaltLines.ToList();
            var r = new StateReader();
            r.Begin(w.Segment);
            TickDigest.Apply(heir, r, posesOnly: true);
            Assert.Equal(master.Tick, heir.Tick);
            Assert.True(Vec2.Distance(master.Entity.Pos, heir.Entity.Pos) < 0.01f);
            Assert.Equal(salt, heir.World.SaltLines.ToList());
            heir.Run(200);                                    // and the heir runs on from there
        }

        [Fact]
        public void WritingADigestDoesNotAllocate()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 3, Humans = 2, Bots = 3 });
            m.Run(2000);
            var w = new StateWriter();
            w.Reset(); TickDigest.Write(m, w);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) w.Reset(); TickDigest.Write(m, w);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
