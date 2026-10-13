using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>
    /// The look-test corridor (data/maps/looktest_corridor.yaml) with one human: the Matron finds and hunts them,
    /// always winds up >= 0.6 s before a hit, and never jumps (CLAUDE.md rule 4).
    /// </summary>
    public class LookTestMapTests
    {
        public static readonly string[] Laws = { "law.drawn_to_loudest", "law.bolder_in_darkness", "law.counts_before_striking" };

        private static Match NewMatch(ulong seed) => new Match(TestContent.Get(), new MatchOptions
        {
            Seed = seed, MapId = "map.looktest_corridor", Laws = new List<string>(Laws), Humans = 1, Bots = 0,
        });

        /// <summary>A player who wanders the corridor at walking pace and talks now and then.</summary>
        private static PlayerInput Wander(Match m, Player p)
        {
            float t = m.Tick * SimTime.Dt;
            float y = 12f + 10f * (float)System.Math.Sin(t * 0.12);
            var target = new Vec2(0.3f * (float)System.Math.Sin(t * 0.5), y, 0);
            var step = target - p.Pos;
            float len = Vec2.Distance(target, p.Pos);
            var next = len > 0.07f ? p.Pos + step.Normalized() * 0.07f : target;   // 1.4 m/s
            return new PlayerInput { Pos = next, Facing = 1.5708f, VoiceLevel = (m.Tick / 60) % 5 == 0 ? 0.6f : 0.05f };
        }

        [Theory]
        [InlineData(1UL)]
        [InlineData(2UL)]
        [InlineData(3UL)]
        public void TheMatronHuntsHonestly(ulong seed)
        {
            var m = NewMatch(seed);
            var p = m.Players[0];
            Assert.Equal("map.looktest_corridor", m.Map.Def.Id);
            var e = m.Entity;
            var prev = e.Pos;
            float maxStep = 0f;
            for (int i = 0; i < SimTime.Seconds(240) && m.Outcome == MatchOutcome.Running; i++)
            {
                m.SetInput(p.Id, Wander(m, p));
                m.Step();
                maxStep = System.Math.Max(maxStep, Vec2.Distance(prev, e.Pos));
                prev = e.Pos;
            }
            var windups = m.Events.Where(x => x.Kind == "attack_windup").ToList();
            Assert.NotEmpty(windups);                                         // she found the player
            foreach (var hit in m.Events.Where(x => x.Kind == "attack_hit"))
            {
                var w = windups.LastOrDefault(x => x.Tick <= hit.Tick);
                Assert.NotNull(w);
                Assert.True(hit.Tick - w!.Tick >= SimTime.Seconds(0.6f), $"hit {hit.Tick - w.Tick} ticks after its windup");
            }
            Assert.True(maxStep <= 4.5f * SimTime.Dt, $"entity moved {maxStep:0.00} m in one tick");   // never teleports
        }
    }
}
