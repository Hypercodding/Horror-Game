using System;
using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.State;
using Xunit;
using Xunit.Abstractions;

namespace HollowLaws.Sim.Tests
{
    /// <summary>
    /// Snapshot and restore (master migration, late join, reconnect): a restored match must run on exactly like the
    /// original, bit for bit within one runtime, and the snapshot must stay small.
    /// </summary>
    public class SnapshotTests
    {
        private readonly ITestOutputHelper _out;
        public SnapshotTests(ITestOutputHelper output) { _out = output; }

        private static Match New(ulong seed, int humans, int bots) =>
            new Match(TestContent.Get(), new MatchOptions { Seed = seed, Humans = humans, Bots = bots });

        /// <summary>Scripted human input, a pure function of the tick and the player (both copies get the same).</summary>
        private static void Drive(Match m)
        {
            foreach (var p in m.Players)
            {
                if (p.IsBot || p.Away) continue;
                float a = (m.Tick * 0.05f) + p.Index;
                var to = new Vec2(p.Pos.X + (float)Math.Cos(a) * 0.12f, p.Pos.Y + (float)Math.Sin(a) * 0.12f, p.Pos.Floor);
                m.SetInput(p.Id, new PlayerInput { Pos = to, Facing = a, VoiceLevel = (m.Tick / 40) % 5 == 0 ? 0.5f : 0f, SaidName = m.Tick % 997 == 0 });
            }
        }

        private static void Run(Match m, int ticks)
        {
            for (int i = 0; i < ticks && m.Outcome == MatchOutcome.Running; i++) { Drive(m); m.Step(); }
        }

        private static List<string> EventsFrom(Match m, int fromIndex) =>
            m.Events.Skip(fromIndex).Select(e => $"{e.Tick}|{e.Kind}|{e.Actor}|{e.Detail}").ToList();

        [Theory]
        [InlineData(7UL, 0, 4, 3000, 3000)]
        [InlineData(42UL, 0, 4, 9000, 4000)]
        [InlineData(101UL, 2, 3, 4000, 4000)]
        [InlineData(5UL, 1, 3, 6400, 6000)]
        public void RestoredMatchRunsOnIdentically(ulong seed, int humans, int bots, int before, int after)
        {
            var a = New(seed, humans, bots);
            Run(a, before);
            var snap = MatchSnapshot.Take(a);
            var b = MatchSnapshot.Create(TestContent.Get(), snap);
            Assert.Equal(a.Tick, b.Tick);
            Assert.Equal(snap, MatchSnapshot.Take(b));       // the restored state writes back byte-identical

            int ea = a.Events.Count, eb = b.Events.Count;
            Run(a, after);
            Run(b, after);
            var evA = EventsFrom(a, ea);
            var evB = EventsFrom(b, eb);
            Assert.NotEmpty(evA);
            Assert.Equal(evA, evB);
            Assert.Equal(MatchSnapshot.Take(a), MatchSnapshot.Take(b));
            Assert.Equal(a.Entity.Pos, b.Entity.Pos);
            Assert.Equal(a.Players.Select(p => p.Pos), b.Players.Select(p => p.Pos));
            _out.WriteLine($"seed {seed}: {evA.Count} events after restore at tick {before}, snapshot {snap.Length} B");
        }

        [Fact]
        public void RestoringInPlaceRewindsAndKeepsObjectIdentity()
        {
            var m = New(42, 1, 3);
            Run(m, 2400);
            var snap = MatchSnapshot.Take(m);
            var players = m.Players.ToList();
            int from = m.Events.Count;
            Run(m, 2000);
            var first = EventsFrom(m, from);

            MatchSnapshot.Restore(m, snap);
            Assert.Equal(players, m.Players);                 // same objects: presentation keeps its references
            from = m.Events.Count;
            Run(m, 2000);
            Assert.Equal(first.Select(e => e), EventsFrom(m, from));
        }

        [Fact]
        public void SnapshotIsSmallForFivePlayers()
        {
            int max = 0;
            foreach (var seed in new ulong[] { 3, 42, 77 })
            {
                var m = New(seed, 2, 3);
                for (int t = 0; t < 20000 && m.Outcome == MatchOutcome.Running; t += 500)
                {
                    Run(m, 500);
                    max = Math.Max(max, MatchSnapshot.Take(m).Length);
                }
            }
            _out.WriteLine($"largest 5-player snapshot: {max} bytes");
            Assert.InRange(max, 1, 16 * 1024);
        }

        [Fact]
        public void OtherFormatVersionsAreRefused()
        {
            var m = New(9, 1, 3);
            Run(m, 200);
            var snap = MatchSnapshot.Take(m);
            snap[3] = (byte)(MatchSnapshot.FormatVersion + 1);
            var ex = Assert.Throws<StateException>(() => MatchSnapshot.Create(TestContent.Get(), snap));
            Assert.Contains("format", ex.Message);
            snap[0] = (byte)'X';
            Assert.Throws<StateException>(() => MatchSnapshot.Restore(m, snap));
        }

        [Fact]
        public void SnapshotsOfAnotherMatchOrTruncatedOnesAreRefused()
        {
            var a = New(1, 1, 3);
            var b = New(2, 1, 3);
            Run(a, 100);
            var snap = MatchSnapshot.Take(a);
            Assert.Throws<StateException>(() => MatchSnapshot.Restore(b, snap));
            Assert.Throws<StateException>(() => MatchSnapshot.Create(TestContent.Get(), snap.Take(snap.Length / 2).ToArray()));
        }

        [Fact]
        public void WritingASnapshotDoesNotAllocateOnceWarm()
        {
            var m = New(42, 2, 3);
            Run(m, 3000);
            var w = new StateWriter();
            MatchSnapshot.Write(m, w);
            MatchSnapshot.Write(m, w);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) MatchSnapshot.Write(m, w);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(0, allocated);
        }

        [Fact]
        public void RestoringIntoAWarmMatchAllocatesLittle()
        {
            var m = New(42, 2, 3);
            Run(m, 3000);
            var snap = MatchSnapshot.Take(m);
            var r = new StateReader();
            r.Begin(snap, 0, snap.Length);
            MatchSnapshot.Restore(m, r);
            r.Begin(snap, 0, snap.Length);
            MatchSnapshot.Restore(m, r);
            long before = GC.GetAllocatedBytesForCurrentThread();
            r.Begin(snap, 0, snap.Length);
            MatchSnapshot.Restore(m, r);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            _out.WriteLine($"restore into a warm match: {allocated} bytes allocated");
            Assert.InRange(allocated, 0, 1024);           // the options header only; every id comes from the pool
        }
    }
}
