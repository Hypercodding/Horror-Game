using System.Collections;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    /// <summary>The first-person controller moves at the data/controller speeds and uses the sim's stamina rule.</summary>
    public class WardenControllerTests
    {
        private GameObject _floor, _warden;

        private WardenController Make()
        {
            _floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _floor.transform.localScale = new Vector3(200, 1, 200);
            _floor.transform.position = new Vector3(0, -0.5f, 0);
            _warden = new GameObject("Warden");
            _warden.transform.position = new Vector3(0, 0.05f, 0);
            var cc = _warden.AddComponent<CharacterController>();
            cc.center = new Vector3(0, 0.9f, 0);
            var eye = new GameObject("Eye").transform;
            eye.SetParent(_warden.transform, false);
            var w = _warden.AddComponent<WardenController>();
            w.cameraPivot = eye;
            w.acceleration = 1000f; // reach target speed at once, so we measure the data speed
            return w;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_warden);
            Object.Destroy(_floor);
        }

        private static float Run(WardenController w, Vector2 move, bool sprint, float seconds)
        {
            var start = w.transform.position;
            const float dt = 0.02f;
            for (float t = 0; t < seconds; t += dt) { w.SetIntent(move, Vector2.zero, sprint); w.Tick(dt); }
            var d = w.transform.position - start;
            d.y = 0;
            return d.magnitude / seconds;
        }

        [UnityTest]
        public IEnumerator WalkCrouchAndSprintUseDataSpeeds()
        {
            var w = Make();
            yield return null;
            var speeds = SimContent.Load().Controllers["controller.default"].Speeds;
            Assert.AreEqual(speeds.Walk, Run(w, Vector2.up, false, 1f), 0.15f);
            Assert.AreEqual(speeds.Sprint, Run(w, Vector2.up, true, 1f), 0.15f);
            w.ToggleCrouch();
            Assert.IsTrue(w.IsCrouching);
            Assert.AreEqual(speeds.Crouch, Run(w, Vector2.up, false, 1f), 0.15f);
        }

        [UnityTest]
        public IEnumerator SprintRunsOutAndLocksUntilRecovered()
        {
            var w = Make();
            yield return null;
            Run(w, Vector2.up, true, 6.2f);
            Assert.IsTrue(w.Exhausted, "6 s of stamina should be gone");
            Run(w, Vector2.up, true, 0.5f);
            Assert.IsFalse(w.IsSprinting, "no sprinting while exhausted");
        }

        [UnityTest]
        public IEnumerator LookTurnsBodyAndClampsPitch()
        {
            var w = Make();
            yield return null;
            w.SetIntent(Vector2.zero, new Vector2(90f, 500f), false);
            w.Tick(0.02f);
            Assert.AreEqual(90f, w.transform.eulerAngles.y, 0.01f);
            float pitch = w.cameraPivot.localEulerAngles.x;
            Assert.AreEqual(280f, pitch, 0.01f, "pitch clamps at 80 degrees up");
        }
    }
}
