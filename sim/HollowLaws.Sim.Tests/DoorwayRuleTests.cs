using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace HollowLaws.Sim.Tests
{
    /// <summary>
    /// Owner 2026-10-15: "sudden table appear in the door and unable to get out of room". Nothing the sim moves may ever
    /// shut a Warden in: moved beds (law.rearranges_unobserved_beds, the only sim rule that fills doorways) keep every
    /// room the Wardens could reach reachable, and never fill a doorway someone stands in.
    /// </summary>
    public class DoorwayRuleTests
    {
        private readonly ITestOutputHelper _out;
        public DoorwayRuleTests(ITestOutputHelper output) { _out = output; }

        /// <summary>Rooms reachable from the entry, computed independently of the code under test.</summary>
        private static HashSet<string> Reachable(Match m)
        {
            var seen = new HashSet<string> { m.Map.Entry.Id };
            var queue = new Queue<Room>();
            queue.Enqueue(m.Map.Entry);
            while (queue.Count > 0)
            {
                var r = queue.Dequeue();
                foreach (var d in r.Doors.Where(m.World.DoorOpenForPlayers))
                    if (seen.Add(d.Other(r).Id)) queue.Enqueue(d.Other(r));
            }
            return seen;
        }

        private static HashSet<string> ReachableIgnoringBlocks(Match m)
        {
            var saved = new Dictionary<string, int>(m.World.BlockedForPlayers);
            m.World.BlockedForPlayers.Clear();
            var all = Reachable(m);
            foreach (var kv in saved) m.World.BlockedForPlayers[kv.Key] = kv.Value;
            return all;
        }

        [Fact]
        public void EveryDoorThatWouldCutARoomOffIsRefused()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 1, Humans = 1, Bots = 0 });
            m.Players[0].Pos = m.Map.Room("room.solarium").Center;       // out of every doorway
            var all = Reachable(m);
            int refused = 0;
            foreach (var d in m.Map.Doors.Where(d => !d.Backstage))
            {
                m.World.BlockForPlayers(d.Id, 100);
                bool cuts = Reachable(m).Count < all.Count;
                m.World.BlockedForPlayers.Remove(d.Id);
                Assert.Equal(!cuts && m.World.DoorOpenForPlayers(d), m.CanBlockForPlayers(d));
                if (cuts) refused++;
            }
            _out.WriteLine($"{refused} of {m.Map.Doors.Count(d => !d.Backstage)} doors would cut a room off");
            Assert.True(refused > 0, "the map has dead-end rooms; the rule must matter");
        }

        [Fact]
        public void ADoorwaySomeoneStandsInIsNeverFilled()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 1, Humans = 1, Bots = 0 });
            foreach (var d in m.Map.Doors.Where(d => !d.Backstage && !d.Stairs))
            {
                m.Players[0].Pos = d.PointIn(d.A);
                Assert.False(m.CanBlockForPlayers(d), d.Id);
            }
        }

        [Fact]
        public void MovedBedsNeverShutAnyoneInAcrossManySeeds()
        {
            int rearranged = 0, blocks = 0;
            for (ulong seed = 1; seed <= 24; seed++)
            {
                var m = new Match(TestContent.Get(), new MatchOptions
                {
                    Seed = seed, Humans = 0, Bots = 4, LogTransitions = false,
                    Laws = new List<string> { "law.unobserved_motion", "law.cannot_cross_salt", "law.rearranges_unobserved_beds" },
                });
                foreach (var p in m.Players) p.Invulnerable = true;              // keep everyone walking around all match
                var all = ReachableIgnoringBlocks(m);
                int seen = 0;
                for (int t = 0; t < SimTime.Seconds(480) && m.Outcome == MatchOutcome.Running; t++)
                {
                    m.Step();
                    for (; seen < m.Events.Count; seen++)
                    {
                        var e = m.Events[seen];
                        if (e.Kind != "ability" || e.Detail == null || !e.Detail.StartsWith("rearrange_beds")) continue;
                        rearranged++;
                        blocks += m.World.BlockedForPlayers.Count;
                        var now = Reachable(m);
                        Assert.True(now.SetEquals(all), $"seed {seed} tick {m.Tick}: cut off {string.Join(",", all.Except(now))}");
                        foreach (var p in m.Players.Where(p => p.Present))
                            Assert.Contains(m.RoomOf(p.Pos).Id, now);
                    }
                    if (m.World.BlockedForPlayers.Count > 0 && t % 20 == 0)
                        Assert.True(Reachable(m).SetEquals(all), $"seed {seed} tick {m.Tick}: a room is cut off");
                }
            }
            _out.WriteLine($"{rearranged} rearrangements, {blocks} doorways blocked; every room stayed reachable");
            Assert.True(rearranged >= 24, $"only {rearranged} rearrangements: the test did not exercise the Law");
            Assert.True(blocks > 0);
        }
    }
}
