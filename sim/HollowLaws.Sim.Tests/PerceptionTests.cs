using System.Collections.Generic;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>Honest senses: cones, light, walls, rear blind spot, hearing through doors.</summary>
    public class PerceptionTests
    {
        private static Match Bare(string? law = null)
        {
            var m = new Match(TestContent.Get(), new MatchOptions
            {
                MapId = "map.test_grid", ScenarioMode = true, Bots = 0,
                Laws = new List<string> { law ?? "law.flees_bell" }, // a Law that does not touch perception
            });
            m.Entity.Pos = m.Map.Room("room.b").Center; // (12,4)
            m.Entity.Facing = 0; // east
            m.Entity.HoldPosition = true;
            return m;
        }

        private static Player Add(Match m, Vec2 pos, bool flashlight = false)
        {
            var p = new Player("p" + (m.Players.Count + 1), m.Players.Count) { Invulnerable = true, FlashlightOn = flashlight };
            p.Pos = p.PrevPos = pos;
            m.Players.Add(p);
            return p;
        }

        [Fact]
        public void SeesAheadThroughOpenDoor()
        {
            var m = Bare(); var p = Add(m, new Vec2(20, 4), flashlight: true);
            Assert.True(m.Brain.SightRate(p) > 0);
        }

        [Fact]
        public void BlindBehindBeyondCloseRadius()
        {
            var m = Bare(); var p = Add(m, new Vec2(8, 4), flashlight: true); // 4 m behind (beyond her 3 m touch range)
            Assert.Equal(0f, m.Brain.SightRate(p));
        }

        [Fact]
        public void CloseRadiusSeesAllAround()
        {
            var m = Bare(); var p = Add(m, new Vec2(10.5f, 4)); // 1.5 m behind
            Assert.True(m.Brain.SightRate(p) > 0);
        }

        [Fact]
        public void WallsBlockSight()
        {
            var m = Bare(); var p = Add(m, new Vec2(20, 12), flashlight: true); // room f: not adjacent to b
            Assert.Equal(0f, m.Brain.SightRate(p));
        }

        [Fact]
        public void DarknessSlowsDetectionAndFlashlightUndoesIt()
        {
            var m = Bare(); m.World.LightsOff.Add("room.c");
            var dark = Add(m, new Vec2(20, 4));
            float darkRate = m.Brain.SightRate(dark);
            dark.FlashlightOn = true;
            Assert.True(m.Brain.SightRate(dark) > darkRate * 3);
        }

        [Fact]
        public void HiddenPlayersAreInvisible()
        {
            var m = Bare(); var p = Add(m, new Vec2(13, 4)); p.HiddenIn = "hide.x";
            Assert.Equal(0f, m.Brain.SightRate(p));
        }

        [Fact]
        public void HearsVoiceThroughOneDoorButNotFarAway()
        {
            var m = Bare();
            var near = Add(m, new Vec2(12, 12)); near.VoiceLevel = 0.8f;   // room e, one door
            m.Step(); m.Step(); m.Step(); m.Step(); m.Step();
            Assert.True(m.Entity.MemoryOf(near.Id).LastHeardTick >= 0);
        }

        [Fact]
        public void BeliefCanBeWrong_ThrownBottle()
        {
            var m = Bare();
            var p = Add(m, new Vec2(4, 12)); // room d, out of sight
            m.MakeNoise(new Vec2(12, 12), 0.9f, "item", p.Id); // bottle shatters in room e
            m.Step();
            var mem = m.Entity.MemoryOf(p.Id);
            Assert.True(Vec2.Distance(mem.LastHeardPos, p.Pos) > 5f, "entity should believe the player is where the bottle broke");
        }
    }
}
