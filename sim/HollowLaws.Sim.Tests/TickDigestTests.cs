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
        public void AnOverlayBringsAnOldSnapshotUpToTheLastPublishedState()
        {
            var master = new Match(TestContent.Get(), new MatchOptions { Seed = 7, Humans = 1, Bots = 3 });   // with a person, teammates never mark
            master.Run(3000);
            var keyframe = MatchSnapshot.Take(master);
            // things happen after the keyframe: a salt line, a clue, a mark, and she starts a chase
            var door = master.Map.Doors.First(d => d.Def.SaltSocket && !master.World.Salted(d));
            master.World.LaySalt(door.Id, 100);
            var clue = master.Clues.First(c => !c.Found);
            clue.Found = true;
            var law = master.Laws.First(l => !l.IsHidden && !master.MarkedLaws.Contains(l.Def.Id)).Def.Id;
            master.MarkedLaws.Add(law);
            master.Entity.State = EntityState.Chase;
            master.Entity.TargetId = master.Players[1].Id;
            master.Run(15);
            var w = new StateWriter();
            w.Reset(); TickDigest.Write(master, w);

            var heir = MatchSnapshot.Create(TestContent.Get(), keyframe);
            var r = new StateReader();
            r.Begin(w.Segment);
            TickDigest.Apply(heir, r, overlay: true);
            Assert.Equal(master.Tick, heir.Tick);
            Assert.True(Vec2.Distance(master.Entity.Pos, heir.Entity.Pos) < 0.01f);
            Assert.Contains(door.Id, heir.World.SaltLines);
            Assert.True(heir.Clues[master.Clues.IndexOf(clue)].Found);
            Assert.Contains(law, heir.MarkedLaws);
            if (master.Entity.State == EntityState.Chase) Assert.Equal(EntityState.Chase, heir.Entity.State);
            Assert.NotEqual(EntityState.Dormant, heir.Entity.State);
            // the salt line laid after the keyframe got a timer: it wears off like any other
            heir.Run(heir.CounterTicks("salt") + 5);
            Assert.DoesNotContain(door.Id, heir.World.SaltLines);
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
