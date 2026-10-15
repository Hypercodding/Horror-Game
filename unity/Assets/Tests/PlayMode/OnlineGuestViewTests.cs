using System.Collections;
using System.Diagnostics;
using System.Text;
using HollowLaws.Game.Online;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Net;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace HollowLaws.Tests
{
    /// <summary>
    /// The guest's own view in a real map scene, online (owner 2026-10-15: "the second player saw bugs moving like
    /// vertigo and a blank screen"). On the loopback cloud with a fake host, this phone joins as a guest, loads Saltmarsh
    /// and is sampled every frame: without look input the camera must not turn; the camera must stay inside walkable
    /// space on the right floor; the character must stay with the master's view of it.
    /// </summary>
    public class OnlineGuestViewTests
    {
        private const float IdleSeconds = 20f, WalkSeconds = 25f;

        [UnityTearDown]
        public IEnumerator UnloadTheMap()
        {
            // leave an empty scene behind: later tests must not walk into Saltmarsh's walls
            var empty = SceneManager.CreateScene("AfterGuestView_" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s != empty && s.isLoaded) yield return SceneManager.UnloadSceneAsync(s);
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (NetService.Instance != null) Object.Destroy(NetService.Instance.gameObject);
            NetService.ForceLoopback = false;
            NetService.LoadSceneOnStart = true;
            NetService.LoopbackLink = null;
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            var sw = Stopwatch.StartNew();
            while (!done() && sw.Elapsed.TotalSeconds < seconds) yield return null;
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheGuestsViewStaysPutInsideTheMapAndNeverSpins()
        {
            LogAssert.ignoreFailingMessages = true;
            // HL_GUEST_CODE=EU-XXXXX: be the guest of a real Photon room (e.g. the emulator launched "-online create")
            var realCode = System.Environment.GetEnvironmentVariable("HL_GUEST_CODE");
            NetService.ForceLoopback = string.IsNullOrEmpty(realCode);
            NetService.LoadSceneOnStart = false;
            NetService.LoopbackLink = new HollowLaws.Net.Loopback.LinkProfile(150f, 50f, 0.05f);   // a phone on a mobile network
            var svc = NetService.Ensure();
            RoomCode host;
            if (NetService.ForceLoopback) host = svc.DevRooms.Find(r => r.label == "fake host, joinable").code;
            else Assert.AreEqual(RoomCodeError.None, RoomCode.TryParse(realCode, out host));
            svc.Join(host);
            yield return Until(() => svc.Driver.Phase != NetPhase.Joining, 30f);
            yield return Until(() => svc.Driver.Phase == NetPhase.Lobby, 5f);
            svc.Driver.SetReady(true);
            yield return Until(() => svc.Driver.Phase == NetPhase.Playing && svc.Driver.LocalPlayerId != null, NetService.ForceLoopback ? 10f : 60f);
            Assert.AreEqual(NetPhase.Playing, svc.Driver.Phase, "the fake host should start");
            Assert.IsFalse(svc.Driver.Acting, "this phone must be a guest");

            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Maps/Saltmarsh/Saltmarsh.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var runner = Object.FindAnyObjectByType<SimRunner>();
            var warden = Object.FindAnyObjectByType<WardenController>();
            Assert.IsNotNull(runner); Assert.IsNotNull(warden);
            Assert.AreSame(svc.Driver, runner.Net, "the scene's runner should be a view of the online match");
            Assert.AreEqual(svc.Driver.LocalPlayerId, runner.LocalPlayerId);
            var input = warden.GetComponent<WardenInput>();
            if (input != null) input.enabled = false;               // the test is the only input
            var cam = Camera.main;
            Assert.IsNotNull(cam);

            var report = new StringBuilder();
            int bad = 0;
            string first = "";
            void Check(string phase, float expectedYaw, bool turning)
            {
                var m = runner.Match;
                var me = m.PlayerById(runner.LocalPlayerId);
                var p = cam.transform.position;
                var sim = SimSpace.ToSim(warden.transform.position);
                var room = m.Map.NearestRoom(new Vec2(p.x, p.z, me.Pos.Floor));
                bool inside = p.x > room.X - 0.6f && p.x < room.X + room.W + 0.6f && p.z > room.Y - 0.6f && p.z < room.Y + room.D + 0.6f;
                float floorY = me.Pos.Floor * SimSpace.FloorHeight;
                bool height = p.y > floorY + 0.3f && p.y < floorY + 2.5f;
                bool withMaster = Vec2.Distance(new Vec2(sim.X, sim.Y, me.Pos.Floor), me.Pos) < 2.5f;
                bool spin = !turning && Mathf.Abs(Mathf.DeltaAngle(warden.transform.eulerAngles.y, expectedYaw)) > 1f;
                if (inside && height && withMaster && !spin) return;
                if (bad++ == 0) first = $"{phase} t={Time.time:0.0}: cam {p} room {room.Id} inside={inside} height={height} sim {sim} master {me.Pos} spin={spin} yaw {warden.transform.eulerAngles.y:0.0} vs {expectedYaw:0.0}";
            }

            // 1. idle: nobody touches the phone
            float yaw0 = warden.transform.eulerAngles.y;
            var sw = Stopwatch.StartNew();
            while (sw.Elapsed.TotalSeconds < IdleSeconds) { Check("idle", yaw0, false); yield return null; }
            report.AppendLine($"idle: {bad} bad frames {first}");

            // 2. walking with occasional turns (the corrections must never fight the look)
            sw.Restart();
            float yaw = warden.transform.eulerAngles.y;
            int phase = 0;
            while (sw.Elapsed.TotalSeconds < WalkSeconds)
            {
                bool turning = (int)sw.Elapsed.TotalSeconds % 5 == 4;
                float turn = turning ? 45f * Time.deltaTime : 0f;
                warden.SetIntent(new Vector2(0f, 1f), new Vector2(turn, 0f), false);
                yield return null;
                yaw += turn;
                if (turning) yaw = warden.transform.eulerAngles.y;
                Check("walk", yaw, turning);
                phase++;
            }
            report.AppendLine($"total: {bad} bad frames of {phase} walking; corrections {svc.Driver.CorrectionsApplied}; {first}");
            Debug.Log("[GuestView] " + report);
            Assert.AreEqual(0, bad, report.ToString());
        }
    }
}
