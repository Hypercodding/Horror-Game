using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>Behaviour clues are earned by seeing a Law act, not by searching a room.</summary>
    public class EvidenceTests
    {
        private static Match MatchWith(ulong seed, params string[] laws) =>
            new Match(TestContent.Get(), new MatchOptions { Seed = seed, Laws = laws.ToList() });

        [Theory]
        [InlineData("law.flees_bell", "law.counts_before_striking", "law.hides_among_ordinary")]
        [InlineData("law.unobserved_motion", "law.drawn_to_loudest", "law.counts_before_striking")]
        [InlineData("law.blind_to_candlelight", "law.flees_bell", "law.counts_before_striking")]
        public void BehaviourCluesAreOnlyEverWitnessed(string a, string b, string c)
        {
            for (ulong seed = 1; seed <= 4; seed++)
            {
                var m = MatchWith(seed, a, b, c);
                m.Run(SimTime.Seconds(1100));
                var behaviour = new HashSet<string>(m.Clues.Where(x => x.NeedsWitness).Select(x => x.Clue.Id));
                foreach (var e in m.Events.Where(e => e.Kind == "clue_found" && behaviour.Contains(e.Detail!.Split(' ')[0])))
                    Assert.EndsWith("(witnessed)", e.Detail);
            }
        }

        [Fact]
        public void SeeingItFleeTheBellHandsOutTheFlinchClue()
        {
            var m = MatchWith(1, "law.flees_bell", "law.counts_before_striking", "law.hides_among_ordinary");
            m.Run(SimTime.Seconds(50));
            var e = m.Entity;
            // step to a moment when it is not already retreating
            for (int i = 0; i < SimTime.Seconds(120) && e.State == EntityState.Retreat; i++) m.Step();
            Assert.NotEqual(EntityState.Retreat, e.State);
            var room = m.RoomOf(e.Pos);
            var p = m.Players[0];
            p.Pos = room.Clamp(new Vec2(e.Pos.X + 2f, e.Pos.Y, e.Pos.Floor));
            Assert.True(m.SeesEntity(p, 20f), "test setup: player should see the entity");
            Assert.DoesNotContain(m.Clues, x => x.Clue.Id == "clue.flinch" && x.Found);

            m.World.RingBell(SimTime.Seconds(2));
            m.Laws.First(l => l.Def.Id == "law.flees_bell").Tick(m);

            Assert.Contains(m.Clues, x => x.Clue.Id == "clue.flinch" && x.Found);
            Assert.Contains(m.Events, ev => ev.Kind == "clue_found" && ev.Detail!.StartsWith("clue.flinch") && ev.Actor == p.Id);
        }

        [Fact]
        public void DisguiseHasACooldownAfterItTimesOut()
        {
            // Regression: it used to re-disguise one tick after a timeout and stand in one room all match.
            var cooldown = SimTime.Seconds(TestContent.Get().Laws["law.hides_among_ordinary"].P("cooldown_s", 30));
            for (ulong seed = 1; seed <= 4; seed++)
            {
                var m = MatchWith(seed, "law.counts_before_striking", "law.flees_bell", "law.hides_among_ordinary");
                m.Run(SimTime.Seconds(1100));
                int lastDrop = -1;
                foreach (var ev in m.Events)
                {
                    if (ev.Kind == "disguise_dropped") lastDrop = ev.Tick;
                    else if (ev.Kind == "ability" && ev.Detail!.StartsWith("disguise") && lastDrop >= 0)
                        Assert.True(ev.Tick - lastDrop >= cooldown, $"seed {seed}: re-disguised {ev.Tick - lastDrop} ticks after dropping");
                }
            }
        }

        [Fact]
        public void HeldCandleHidesOnlyWhileCarried()
        {
            var m = MatchWith(1, "law.blind_to_candlelight", "law.flees_bell", "law.counts_before_striking");
            var law = m.Laws.First(l => l.Def.Id == "law.blind_to_candlelight");
            var p = m.Players[0];
            var stub = m.Components.First(c => c.ItemId == "item.candle_stub");
            p.Holding = "item.candle_stub";

            stub.CarriedBy = p.Id;
            float sight = 1f, hearing = 1f;
            law.ModifyPerception(m, p, ref sight, ref hearing);
            Assert.Equal(0f, sight);

            stub.CarriedBy = null; // dropped when downed
            sight = 1f;
            law.ModifyPerception(m, p, ref sight, ref hearing);
            Assert.Equal(1f, sight);
        }
    }
}
