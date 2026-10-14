using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>Owner 2026-10-14: teammates walked through beds, tubs and chairs. Walkers steer round furniture.</summary>
    public class RoomNavTests
    {
        [Fact]
        public void ATeammateWalksRoundABedNotThroughIt()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 3, Humans = 1, Bots = 1, MapId = "map.saltmarsh_slice" });
            var ward = m.Map.Room("room.ward_lower");
            var c = ward.Center;
            // a bed-sized block across the middle of the ward
            var set = new ObstacleSetDef { Id = "obstacles.test", Map = "map.saltmarsh_slice",
                Boxes = new List<List<float>> { new List<float> { ward.Floor, c.X - 0.5f, c.Y - 1.5f, c.X + 0.5f, c.Y + 1.5f } } };
            m.Map.SetObstacles(set);
            var bot = m.Players.First(p => p.IsBot);
            bot.Pos = bot.PrevPos = new Vec2(c.X - 3f, c.Y, c.Floor);
            var goal = new Vec2(c.X + 3f, c.Y, c.Floor);
            bool inside = false;
            for (int i = 0; i < SimTime.Seconds(10) && Vec2.Distance(bot.Pos, goal) > 0.2f; i++)
            {
                m.Bots.MoveToward(bot, goal, false);
                if (bot.Pos.X > c.X - 0.5f && bot.Pos.X < c.X + 0.5f && bot.Pos.Y > c.Y - 1.5f && bot.Pos.Y < c.Y + 1.5f) inside = true;
            }
            Assert.False(inside, "walked through the bed");
            Assert.True(Vec2.Distance(bot.Pos, goal) < 0.3f, $"did not get round it: {bot.Pos}");
        }

        [Fact]
        public void NothingInTheWayMeansAStraightLine()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 3, Humans = 1, Bots = 0, MapId = "map.saltmarsh_slice" });
            var c = m.Map.Room("room.ward_lower").Center;
            var to = new Vec2(c.X + 2f, c.Y, c.Floor);
            Assert.Equal(to.X, m.Map.Steer(c, to).X, 3);
        }
    }
}
