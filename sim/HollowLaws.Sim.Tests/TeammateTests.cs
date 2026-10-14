using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>Owner QA 2026-10-14: teammates walked through each other, jogged everywhere and ignored the player.</summary>
    public class TeammateTests
    {
        private static (Match m, Player me) Team()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 21, Humans = 1, Bots = 3, MapId = "map.saltmarsh_slice" });
            var me = m.Players.First(p => !p.IsBot);
            me.Invulnerable = true;
            m.Entity.HoldPosition = true;
            return (m, me);
        }

        private static void Run(Match m, Player me, float seconds, System.Action? each = null)
        {
            for (int i = 0; i < SimTime.Seconds(seconds); i++) { m.SetInput(me.Id, new PlayerInput { Pos = me.Pos, Facing = me.Facing }); m.Step(); each?.Invoke(); }
        }

        [Fact]
        public void TheyKeepApartFromEachOtherAndFromYou()
        {
            var (m, me) = Team();
            int close = 0, samples = 0;
            Run(m, me, 120, () =>
            {
                var w = m.Players.Where(p => p.Active && p.HiddenIn == null).ToList();
                for (int a = 0; a < w.Count; a++)
                    for (int b = a + 1; b < w.Count; b++)
                    {
                        if (w[a].Pos.Floor != w[b].Pos.Floor) continue;
                        samples++;
                        if (Vec2.Distance(w[a].Pos, w[b].Pos) < 0.5f) close++;
                    }
            });
            Assert.True(close <= samples / 200, $"{close} of {samples} pair samples closer than 0.5 m");
        }

        [Fact]
        public void TheBuddyStaysNearYou()
        {
            var (m, me) = Team();
            me.Pos = me.PrevPos = m.Map.Room("room.rotunda").Center;
            int near = 0, n = 0;
            Run(m, me, 90, () =>
            {
                var buddy = m.Players.First(p => p.IsBot && p.Active);
                if (m.Tick < SimTime.Seconds(20)) return;                 // time to come over
                n++;
                if (Vec2.Distance(buddy.Pos, me.Pos) <= m.Controller.Teammates.BuddyRangeM + 2f) near++;
            });
            Assert.True(near >= n * 0.85, $"buddy near only {near}/{n}");
        }

        [Fact]
        public void SearchingIsAWalkNotAJog()
        {
            var (m, me) = Team();
            Run(m, me, 5);
            var bot = m.Players.Last(p => p.IsBot);
            var a = bot.Pos;
            Run(m, me, 1);
            if (!bot.Sprinting) Assert.True(Vec2.Distance(a, bot.Pos) <= m.Controller.Teammates.SearchSpeed + 0.2f);
        }
    }
}
