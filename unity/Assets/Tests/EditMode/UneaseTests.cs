using HollowLaws.Game.Audio.Harrow;
using HollowLaws.Game.Sim;
using HollowLaws.Game.Story.Unease;
using HollowLaws.Sim.Story;
using NUnit.Framework;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>Tomorrow's unease in Unity (data/scenarios/case1_kitchen_2b_unease.yaml, Game/Story/Unease): the bundled
    /// content has it, every presentation the data names is one the presenter stages, every clip it plays loads, and the
    /// sim's event detail parses back to what the scheduler wrote.</summary>
    public class UneaseTests
    {
        private const string Case = "scenario.case1_kitchen_2b";

        [Test]
        public void TheBundledContentHasTheCasesUnease()
        {
            var c = SimContent.Load();
            Assert.IsTrue(c.Unease.ContainsKey(Case), "data/scenarios/*_unease.yaml is bundled (scripts/sync_sim.sh)");
            Assert.IsFalse(c.Scenarios.ContainsKey("scenario_unease.case1_kitchen_2b"));
        }

        [Test]
        public void EveryPresentationIsStagedAndEveryClipLoads()
        {
            foreach (var i in SimContent.Load().Unease[Case].Incidents)
                CollectionAssert.Contains(UneasePresenter.Presentations, i.Presentation, i.Id);
            foreach (var clip in UneasePresenter.Clips) Assert.IsNotNull(HarrowSounds.Get(clip), clip);
        }

        [Test]
        public void TheEventDetailParses()
        {
            Assert.IsTrue(UneaseEvent.TryParse("p2", "unease.door_slams unease.door_slams room.3d_hall 20.45 6.60 4 door.3d_front", out var e));
            Assert.AreEqual("unease.door_slams", e.Id);
            Assert.AreEqual("room.3d_hall", e.Room);
            Assert.AreEqual("door.3d_front", e.Ref);
            Assert.AreEqual("p2", e.Target);
            Assert.AreEqual(4, e.At.Floor);
            Assert.AreEqual(20.45f, e.At.X, 1e-4f);
            Assert.IsTrue(UneaseEvent.TryParse("p1", "unease.steps_above unease.steps_above room.3_corridor 3.00 7.50 4 -", out e));
            Assert.IsNull(e.Ref);
            Assert.IsFalse(UneaseEvent.TryParse("p1", "unease.x too short", out _));
            Assert.IsFalse(UneaseEvent.TryParse("p1", null, out _));
        }

        [Test]
        public void TheSceneSchedulesItAndTheDetailIsWhatThePresenterReads()
        {
            var m = new StoryMatch(SimContent.Load(), new StoryOptions { Seed = 21, Stage = Stage.Tomorrow, Humans = 0, Bots = 2, BotSkill = 1 });
            foreach (var p in m.Tomorrow.Players) p.Invulnerable = true;
            m.RunToEnd();
            int n = 0;
            foreach (var ev in m.Events)
            {
                if (ev.Kind != "unease") continue;
                n++;
                Assert.IsTrue(UneaseEvent.TryParse(ev.Actor, ev.Detail, out var u), ev.Detail);
                Assert.IsTrue(m.Map.TryRoom(u.Room, out _), u.Room);
                CollectionAssert.Contains(UneasePresenter.Presentations, u.Presentation);
            }
            Assert.Greater(n, 0, "seed 21 plays some incidents (sim test UneaseTests runs the curve)");
        }
    }
}
