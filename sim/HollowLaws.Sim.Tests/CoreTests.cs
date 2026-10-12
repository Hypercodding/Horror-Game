using System;
using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    public class CoreTests
    {
        [Fact]
        public void RngIsDeterministicAndStreamsAreIndependent()
        {
            var a = Rng.For(42, "entity"); var b = Rng.For(42, "entity"); var c = Rng.For(42, "director");
            var sa = Enumerable.Range(0, 20).Select(_ => a.NextUInt()).ToList();
            var sb = Enumerable.Range(0, 20).Select(_ => b.NextUInt()).ToList();
            var sc = Enumerable.Range(0, 20).Select(_ => c.NextUInt()).ToList();
            Assert.Equal(sa, sb);
            Assert.NotEqual(sa, sc);
        }

        [Fact]
        public void RngFloatStaysInRange()
        {
            var r = new Rng(1);
            for (int i = 0; i < 10000; i++) { var f = r.NextFloat(); Assert.InRange(f, 0f, 0.9999999f); }
        }

        [Fact]
        public void SameSeedGivesIdenticalMatch()
        {
            var c = TestContent.Get();
            string Log(ulong seed)
            {
                var m = new Match(c, new MatchOptions { Seed = seed });
                m.Run(SimTime.Seconds(240));
                return string.Join("\n", m.Events) + $"|{m.Entity.Pos}|{string.Join(",", m.Players.Select(p => p.Pos))}";
            }
            Assert.Equal(Log(5), Log(5));
            Assert.NotEqual(Log(5), Log(6));
        }

        [Fact]
        public void SimHasNoUnityDependency()
        {
            var asm = typeof(Match).Assembly;
            Assert.DoesNotContain(asm.GetReferencedAssemblies(), a => a.Name != null && a.Name.StartsWith("UnityEngine"));
        }

        [Fact]
        public void AllAttackWindupsAreAtLeastPointSixSeconds()
        {
            foreach (var body in TestContent.Get().Bodies.Values)
                foreach (var a in body.Attacks)
                    Assert.True(a.WindupS >= 0.6f, $"{body.Id}.{a.Id} windup {a.WindupS}");
        }
    }
}
