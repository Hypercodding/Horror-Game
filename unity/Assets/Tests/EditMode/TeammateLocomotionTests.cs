using System.Linq;
using HollowLaws.Game.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>
    /// How a teammate's body follows the sim (TeammateLocomotion, presentation only) and the captured clips' data on the
    /// Warden prefabs (WardenGait, written by WardenSetup from blender/scripts/warden/mocap.py).
    /// </summary>
    public class TeammateLocomotionTests
    {
        private const float Dt = 1f / 30f;
        private GameObject _go;

        [TearDown]
        public void TearDown() { if (_go != null) Object.DestroyImmediate(_go); }

        private TeammateLocomotion Make(bool human = false)
        {
            _go = new GameObject("visual");
            return new TeammateLocomotion(_go.transform, null, null, human, 1f, 3);
        }

        [Test]
        public void StartsLikeAPersonWalksAtTheSimsPaceAndStopsOnTheSpot()
        {
            var loco = Make();
            var target = Vector3.zero;
            loco.Step(target, 0f, -1, false, false, null, Dt);
            float reached = -1f, maxSpeed = 0f;
            for (int i = 0; i < 6 * 30; i++)
            {
                target += Vector3.forward * 1.4f * Dt;
                loco.Step(target, 0f, -1, false, false, null, Dt);
                if (reached < 0f && loco.Speed >= 1.2f) reached = i * Dt;
                maxSpeed = Mathf.Max(maxSpeed, loco.Speed);
                if (i > 90) Assert.That(loco.Speed, Is.InRange(1.1f, 1.8f), "walks at about the sim's pace");
            }
            Assert.That(reached, Is.GreaterThan(0.5f), "no instant start: a person takes a step or two to get going");
            Assert.That(reached, Is.LessThan(2.0f));
            float lag = (target - loco.Pos).magnitude;
            Assert.That(lag, Is.InRange(0.2f, 1.2f), "a little behind the sim, never far");
            for (int i = 0; i < 3 * 30; i++) loco.Step(target, 0f, -1, false, false, null, Dt);
            Assert.That(loco.Speed, Is.LessThan(0.05f), "stopped");
            Assert.That((target - loco.Pos).magnitude, Is.LessThan(0.3f), "stopped where the sim stopped");
            Assert.That(loco.SlideAcc / Mathf.Max(0.01f, loco.MoveAcc), Is.LessThan(0.01f), "walks where it faces: no sideways glide");
        }

        [Test]
        public void RoundsACornerWithoutCuttingThroughIt()
        {
            var loco = Make();
            var target = Vector3.zero;
            loco.Step(target, 0f, -1, false, false, null, Dt);
            float worst = 0f;
            for (int i = 0; i < 12 * 30; i++)
            {
                float d = i * Dt * 1.4f;
                target = d < 5f ? new Vector3(0f, 0f, d) : new Vector3(Mathf.Min(d - 5f, 5f), 0f, 5f);
                loco.Step(target, 0f, -1, false, false, null, Dt);
                // distance from the L-shaped route
                var p = loco.Pos;
                float toFirst = p.z <= 5f ? Mathf.Abs(p.x) : new Vector2(p.x, p.z - 5f).magnitude;
                float toSecond = p.x >= 0f ? Mathf.Abs(p.z - 5f) : new Vector2(p.x, p.z - 5f).magnitude;
                worst = Mathf.Max(worst, Mathf.Min(toFirst, toSecond));
            }
            Assert.That(worst, Is.LessThan(0.45f), "a corner is rounded, not cut across the room");
            Assert.That(loco.SlideAcc / Mathf.Max(0.01f, loco.MoveAcc), Is.LessThan(0.02f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(loco.Yaw, 90f)), Is.LessThan(10f), "faces the way they go");
        }

        [Test]
        public void StepAllocatesNothing()
        {
            var loco = Make();
            var target = Vector3.zero;
            Vector3? me = new Vector3(3f, 1.5f, 3f);
            for (int i = 0; i < 120; i++) { target += new Vector3(0.3f, 0f, 1f).normalized * 1.4f * Dt; loco.Step(target, 0f, 2, false, false, me, Dt); }
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 600; i++)
            {
                if (i < 300) target += new Vector3(Mathf.Sin(i * 0.02f), 0f, 1f).normalized * 1.4f * Dt;
                loco.Step(target, i * 0.5f, i < 200 ? 2 : 3, i > 400, false, me, Dt);
            }
            long after = System.GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(0, after - before, "zero managed allocations per frame");
        }

        [Test]
        public void ARemotePlayerTurnsTheirHeadFirstThenTheirFeet()
        {
            var loco = Make(human: true);
            loco.Step(Vector3.zero, 0f, -1, false, false, null, Dt);
            for (int i = 0; i < 30; i++) loco.Step(Vector3.zero, 40f, -1, false, false, null, Dt);
            Assert.That(Mathf.Abs(loco.Yaw), Is.LessThan(1f), "a glance aside does not turn the body");
        }

        // ---------------------------------------------------------------- the clips' data on the prefabs

        [Test]
        public void EveryWardenCarriesItsClipsMeasuredSpeedsAndTurns()
        {
            foreach (var v in HollowLaws.EditorTools.WardenSetup.Variants)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HollowLaws.EditorTools.WardenSetup.PrefabFor(v));
                Assert.IsNotNull(prefab, v);
                var g = prefab.GetComponentInChildren<WardenGait>();
                Assert.IsNotNull(g, v + ": no WardenGait (re-run Hollow Laws/Characters/Set Up The Warden)");
                Assert.AreEqual(4, g.moveSpeeds.Length);
                for (int i = 1; i < g.moveSpeeds.Length; i++) Assert.Greater(g.moveSpeeds[i], g.moveSpeeds[i - 1], v + " move speeds rise");
                Assert.That(g.moveSpeeds[1], Is.InRange(1.0f, 1.6f), v + ": the walk is a walk");
                Assert.That(g.moveSpeeds[3], Is.InRange(2.8f, 4.5f), v + ": the run is a run");
                Assert.That(g.walkStop.End.y, Is.InRange(0.3f, 0.9f), v + ": a walking stop travels half a metre or so");
                Assert.That(g.turnLeft.End.z, Is.LessThan(-45f), v + ": TurnL turns left");
                Assert.That(g.turnRight.End.z, Is.GreaterThan(45f), v + ": TurnR turns right");
                Assert.That(g.turn180Left.End.z, Is.LessThan(-150f));
                Assert.That(g.turn180Right.End.z, Is.GreaterThan(150f));
            }
        }

        [Test]
        public void TheControllerHoldsEveryStateTheLocomotionPlays()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(HollowLaws.EditorTools.WardenSetup.ControllerPath);
            Assert.IsNotNull(ac);
            var names = ac.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
            foreach (var n in new[] { "Idle", "Idle2", "LookAround", "Move", "CrouchIdle", "CrouchMove", "WalkStop", "TurnL", "TurnR", "Turn180L", "Turn180R", "Downed", "Revive" })
                CollectionAssert.Contains(names, n);
            var move = ac.layers[0].stateMachine.states.First(s => s.state.name == "Move").state;
            var tree = (BlendTree)move.motion;
            var th = tree.children.Select(c => c.threshold).ToArray();
            for (int i = 1; i < th.Length; i++) Assert.Greater(th[i], th[i - 1], "thresholds are the clips' rising speeds");
            Assert.IsTrue(move.speedParameterActive);
        }
    }
}
