using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>A Warden's own counters (owner 2026-10-14: "salt on a door, but there is no salt and I can't spread it").</summary>
    public class PlayerCounterTests
    {
        private static Match Solo() =>
            new Match(TestContent.Get(), new MatchOptions { Seed = 5, Humans = 1, Bots = 0, MapId = "map.saltmarsh_slice" });

        private static void Stand(Player p, Match m, string roomId) => p.Pos = p.PrevPos = m.Map.Room(roomId).Center;

        [Fact]
        public void SaltComesFromTheBinAndSealsADoorway()
        {
            var m = Solo(); var p = m.Players[0];
            var door = m.Map.Doors.First(d => d.Id == "door.ward_linen");
            p.Pos = door.PointIn(door.A);
            Assert.False(m.UseCounter(p.Id, "salt", door.Id));              // no salt yet
            Stand(p, m, "room.linen_store");
            Assert.True(m.UseCounter(p.Id, "salt_take"));
            Assert.Equal(3, p.SaltLeft);
            p.Pos = door.PointIn(door.A);
            Assert.True(m.UseCounter(p.Id, "salt", door.Id));
            Assert.True(m.World.Salted(door));
            Assert.Equal(2, p.SaltLeft);
            Assert.False(m.UseCounter(p.Id, "salt", door.Id));              // already salted
        }

        [Fact]
        public void SaltNeedsASocketAndToBeAtTheDoor()
        {
            var m = Solo(); var p = m.Players[0];
            p.SaltLeft = 3;
            var plain = m.Map.Doors.First(d => !d.Def.SaltSocket && !d.Backstage && !d.Stairs);
            p.Pos = plain.PointIn(plain.A);
            Assert.False(m.UseCounter(p.Id, "salt", plain.Id));
            var socket = m.Map.Doors.First(d => d.Def.SaltSocket);
            Stand(p, m, "room.boiler");
            Assert.False(m.UseCounter(p.Id, "salt", socket.Id) && Vec2.Distance(p.Pos, socket.PointIn(socket.A)) > 2f);
        }

        [Fact]
        public void CandlesBellAndValvesWorkWhereTheyAre()
        {
            var m = Solo(); var p = m.Players[0];
            Stand(p, m, "room.rotunda");
            Assert.False(m.UseCounter(p.Id, "candles"));
            Assert.True(m.UseCounter(p.Id, "bell"));
            Assert.True(m.World.BellRinging);
            Stand(p, m, "room.matron_office");
            Assert.True(m.UseCounter(p.Id, "candles"));
            Assert.Contains("room.matron_office", m.World.CandlesLit);
            Assert.False(m.UseCounter(p.Id, "valve", "valve.channel_north"));   // the valve is in the baths
            Stand(p, m, "room.hydro_baths");
            Assert.True(m.UseCounter(p.Id, "valve", "valve.channel_north"));
            Assert.Contains("valve.channel_north", m.World.ValvesOn);
            Assert.True(m.UseCounter(p.Id, "valve", "valve.channel_south"));   // one channel at a time
            Assert.DoesNotContain("valve.channel_north", m.World.ValvesOn);
        }

        [Fact]
        public void TheBellIsLoud()
        {
            var m = Solo(); var p = m.Players[0];
            Stand(p, m, "room.rotunda");
            m.UseCounter(p.Id, "bell");
            m.Step();
            Assert.True(m.Entity.MemoryOf(p.Id).LastHeardTick >= 0 || m.Events.Any(e => e.Kind == "bell_rung"));
        }

        [Fact]
        public void TheTutorialCaseHasOneLawSaltAndSleepsUntilWoken()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 11, Humans = 1, Bots = 0, MapId = "map.saltmarsh_slice",
                                                                     DirectorId = "director.tutorial", Laws = new System.Collections.Generic.List<string> { "law.cannot_cross_salt" } });
            Assert.Single(m.Laws);
            Assert.Contains(m.Clues, c => c.LawId == "law.cannot_cross_salt");
            Assert.Contains(m.Components, c => c.ItemId == "item.salt_pouch");
            for (int i = 0; i < SimTime.Seconds(120); i++) m.Step();
            Assert.Equal(EntityState.Dormant, m.Entity.State);
            m.WakeEntity("the lesson");
            Assert.NotEqual(EntityState.Dormant, m.Entity.State);
        }
    }
}
