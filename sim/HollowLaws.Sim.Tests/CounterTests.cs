using System.Linq;
using HollowLaws.Sim.Core;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>Counters are windows, not walls: what Wardens set up wears off (reports/playtest_ai_v3).</summary>
    public class CounterTests
    {
        [Fact]
        public void SaltCandlesAndValvesWearOffAndSayWhen()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 1, Bots = 0, ScenarioMode = true });
            var door = m.Map.Doors.First(d => d.Def.SaltSocket);
            var room = m.Map.Rooms.First();
            var valve = m.Map.Def.Valves.First(v => !v.DefaultOn);

            Assert.True(m.World.LaySalt(door.Id, 10));
            Assert.True(m.World.LightCandles(room.Id, 10));
            Assert.True(m.World.OpenValve(valve.Id, 10));
            for (int i = 0; i < 9; i++) m.World.Tick();
            Assert.True(m.World.Salted(door));
            Assert.Contains(room.Id, m.World.CandlesLit);
            Assert.Contains(valve.Id, m.World.ValvesOn);

            m.World.Tick();
            Assert.False(m.World.Salted(door));
            Assert.DoesNotContain(room.Id, m.World.CandlesLit);
            Assert.DoesNotContain(valve.Id, m.World.ValvesOn);
            Assert.Contains(m.Events, e => e.Kind == "salt_faded" && e.Detail == door.Id);
            Assert.Contains(m.Events, e => e.Kind == "valve_closed" && e.Detail == valve.Id);
        }

        [Fact]
        public void UntimedCountersStayAndNoChannelRunsByItself()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 1, Bots = 0, ScenarioMode = true });
            Assert.Empty(m.World.ValvesOn); // the slice map starts with every channel dry
            var valve = m.Map.Def.Valves.First();
            var door = m.Map.Doors.First(d => d.Def.SaltSocket);
            m.World.LaySalt(door.Id, 0);
            m.World.OpenValve(valve.Id, 0);
            Assert.False(m.World.OpenValve(valve.Id, 10)); // already running: no second timer
            for (int i = 0; i < SimTime.Seconds(300); i++) m.World.Tick();
            Assert.Contains(valve.Id, m.World.ValvesOn);
            Assert.True(m.World.Salted(door));
        }

        [Fact]
        public void OnlyOneWaterChannelRunsAtATime()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 1, Bots = 0, ScenarioMode = true });
            var valves = m.Map.Def.Valves.Select(v => v.Id).ToList();
            Assert.True(valves.Count >= 2);
            m.World.OpenValve(valves[0], 100);
            m.World.OpenValve(valves[1], 100);
            Assert.Equal(new[] { valves[1] }, m.World.ValvesOn.ToArray());
            Assert.Contains(m.Events, e => e.Kind == "valve_closed" && e.Detail == valves[0]);
        }

        [Fact]
        public void ThreatUptimeIsMeasuredWhileSheIsActive()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 3 });
            m.Run(SimTime.Seconds(400));
            Assert.True(m.ActiveSamples > 0);
            Assert.InRange(m.ThreatUptime, 0f, 1f);
        }
    }
}
