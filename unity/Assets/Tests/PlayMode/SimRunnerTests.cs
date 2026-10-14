using System.Collections;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    /// <summary>The adapter drives the sim from Unity's frame loop.</summary>
    public class SimRunnerTests
    {
        private GameObject _go;

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.Destroy(_go);
        }

        [UnityTest]
        public IEnumerator StepsAtTwentyHertzOfRealTime()
        {
            _go = new GameObject("sim");
            var runner = _go.AddComponent<SimRunner>();
            int startTick = runner.Match.Tick;
            float start = Time.time;
            yield return new WaitForSeconds(1f);
            float elapsed = Time.time - start;
            int ticks = runner.Match.Tick - startTick;
            // 20 ticks per second of game time, allowing a frame of slack either way
            Assert.That(ticks, Is.InRange(Mathf.FloorToInt(elapsed * SimTime.TicksPerSecond) - 2, Mathf.CeilToInt(elapsed * SimTime.TicksPerSecond) + 2));
        }

        [UnityTest]
        public IEnumerator InputMovesTheLocalPlayer()
        {
            _go = new GameObject("sim");
            var runner = _go.AddComponent<SimRunner>();
            var me = runner.Match.PlayerById(runner.LocalPlayerId);
            var target = new Vec2(me.Pos.X + 1f, me.Pos.Y, me.Pos.Floor);
            for (int i = 0; i < 30; i++)
            {
                runner.SubmitInput(new PlayerInput { Pos = target, Facing = 0f });
                runner.Advance(SimTime.Dt); // one sim step per iteration, independent of frame time
                yield return null;
            }
            Assert.AreEqual(target.X, me.Pos.X, 0.01f);
        }

        [UnityTest]
        public IEnumerator EventsArePublishedInOrder()
        {
            _go = new GameObject("sim");
            var runner = _go.AddComponent<SimRunner>();
            int count = 0, lastTick = -1;
            bool ordered = true;
            runner.EventRaised += e => { count++; ordered &= e.Tick >= lastTick; lastTick = e.Tick; };
            // she starts dormant until someone comes close, so an untouched match is quiet: wake her, then let her hunt
            runner.Queue(m => m.WakeEntity("test"));
            for (int i = 0; i < 200; i++) runner.Advance(0.2f); // 4 steps each: 40 s of sim time
            yield return null;
            Assert.Greater(count, 0);
            Assert.IsTrue(ordered);
            Assert.AreEqual(runner.Match.Events.Count, count);
        }
    }
}
