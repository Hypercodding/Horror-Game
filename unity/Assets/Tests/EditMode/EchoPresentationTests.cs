using HollowLaws.Game.Echo;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Story;
using NUnit.Framework;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>The Echo's presentation (P4): every sound the case and the sim can ask for exists, and the sim's Tomorrow on
    /// Harrow Court runs inside Unity's runtime with the same honest rules (windups before it comes out of a shaft).</summary>
    public class EchoPresentationTests
    {
        [Test]
        public void EveryEchoAndUnderstoodCueHasASound()
        {
            var def = SimContent.Load().Scenarios["scenario.case1_kitchen_2b"];
            foreach (var e in def.Stages.Tomorrow.Echoes)
                Assert.IsNotNull(EchoSounds.Get(EchoSounds.ForCue(e.Presentation)), e.Presentation);
            foreach (var u in def.Stages.Tomorrow.UnderstoodSounds)
                Assert.IsNotNull(EchoSounds.Get(EchoSounds.ForCue(u.Cue)), u.Cue);
        }

        [Test]
        public void EveryShaftAndMomentOfTheEchoHasASound()
        {
            foreach (var kind in new[] { "lift", "dumbwaiter", "chute", "cavity" })
                Assert.IsNotNull(EchoSounds.Get(EchoSounds.ForShaft(kind)), kind);
            foreach (var clip in new[] { "echo_hatch_knock", "echo_hatch_open", "echo_lift_rattle", "echo_windup_sting", "imit_radio_burst",
                                         "clock_tick", "clock_wind", "echo_step_0", "echo_step_3" })
            {
                var c = EchoSounds.Get(clip);
                Assert.IsNotNull(c, clip);
                Assert.Greater(c.length, 0.1f, clip);
            }
            Assert.GreaterOrEqual(EchoSounds.Get("echo_hatch_knock").length, 0.6f);      // the windup is heard for its whole length
        }

        [Test]
        public void TomorrowRunsInUnityWithTheEchoInTheStructure()
        {
            var m = new StoryMatch(SimContent.Load(), new StoryOptions { Seed = 3, Stage = Stage.Tomorrow, Humans = 0, Bots = 2, BotSkill = 1 });
            m.Run(HollowLaws.Sim.Core.SimTime.Seconds(180));
            Assert.IsTrue(m.Tomorrow.StructureBody);
            var ev = m.Events;
            Assert.IsTrue(ev.Exists(e => e.Kind == "echo_travel"), "heard travelling");
            foreach (var em in ev.FindAll(e => e.Kind == "echo_emerge"))
            {
                var w = ev.FindLast(x => x.Kind == "echo_windup" && x.Tick <= em.Tick);
                Assert.IsNotNull(w);
                Assert.GreaterOrEqual(em.Tick - w.Tick, 12, "a windup of at least 0.6 s");
            }
        }
    }
}
