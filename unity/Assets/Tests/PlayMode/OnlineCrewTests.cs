using System;
using System.Collections;
using System.IO;
using System.Linq;
using HollowLaws.Game.Case;
using HollowLaws.Game.Online;
using HollowLaws.Game.Player;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using HollowLaws.Net;
using HollowLaws.Net.Loopback;
using HollowLaws.Sim.Model;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HollowLaws.Tests
{
    /// <summary>
    /// The owner's friends match (2026-10-15), replayed in the real Saltmarsh scene as a guest of the loopback cloud with
    /// three fake phones (the host "Night Nurse", "Joe Marsh", "Ines Varga"; friends only, no AI):
    ///   "unable to see partner name": a person's name tag shows over their head, and their downed marker;
    ///   "a small panel with all teammates' names, active and inactive": the CREW tab lists everyone, live;
    ///   "teammate left but I can still see her roaming": Joe leaves, everyone is told, his Warden is gone; Ines's link
    ///   drops (lost connection, out of play), then she is back; nobody is ever replaced by an AI.
    /// With HL_CAPTURE=1 (and graphics) it also saves screenshots into reports/screens/online2/.
    /// </summary>
    public class OnlineCrewTests
    {
        private const int W = 2400, H = 1080;
        private bool _capture;
        private string _dir;
        private RenderTexture _rt;
        private Camera _cam;
        private string _savedProfile;

        private bool _mapLoaded;

        [UnityTearDown]
        public IEnumerator UnloadTheMap()
        {
            // only when this test loaded the map (unloading the test runner's own scene hangs the run)
            if (!_mapLoaded) yield break;
            _mapLoaded = false;
            var empty = SceneManager.CreateScene("AfterOnlineCrew_" + Time.frameCount);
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
            if (_savedProfile != null) { PlayerPrefs.SetString(PlayerProfile.Key, _savedProfile); PlayerPrefs.Save(); }
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null) _rt.Release();
        }

        private static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end) yield return null;
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator PartnersNamesTheCrewPanelAndLeavingWorkOnline() => Play(capture: false);

        /// <summary>Opt-in screenshots of the same match (HL_CAPTURE=1, with graphics).</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CaptureTheCrewPanelNamesAndNotices()
        {
            if (Environment.GetEnvironmentVariable("HL_CAPTURE") != "1") Assert.Ignore("set HL_CAPTURE=1 (and run with graphics) to capture");
            return Play(capture: true);
        }

        private IEnumerator Play(bool capture)
        {
            _capture = capture;
            LogAssert.ignoreFailingMessages = true;
            yield return null;                                            // a NetService destroyed by the last test is gone now
            Debug.Log("[OnlineCrew] start");
            _savedProfile = PlayerPrefs.GetString(PlayerProfile.Key, "");
            var me = PlayerProfile.Load();
            me.name = "Sam Hale"; me.character = 0; me.tint = 0;
            me.Save();
            PlayerPrefs.SetInt(CaseBriefing.SeenKey, 1);                 // straight in: the briefing has its own test
            NetService.ForceLoopback = true;
            NetService.LoadSceneOnStart = false;
            NetService.LoopbackLink = new LinkProfile(80f, 15f, 0.01f);
            var svc = NetService.Ensure();
            var host = svc.Rig.Phones[0];                                 // "Night Nurse", a fake host
            host.AutoStart = false;
            var code = svc.DevRooms.Find(r => r.label == "fake host, joinable").code;
            svc.Join(code);
            yield return Until(() => svc.Driver.Phase == NetPhase.Lobby, 10f);
            var joe = svc.Rig.AddPhone("Joe Marsh", new LinkProfile(90f, 10f), look: new WardenLook(2, 2));
            var ines = svc.Rig.AddPhone("Ines Varga", new LinkProfile(110f, 10f), look: new WardenLook(1, 3));
            joe.Driver.JoinRoom(code);
            ines.Driver.JoinRoom(code);
            svc.Driver.SetReady(true);
            yield return Until(() => host.Driver.Lobby.Count == 4 && host.Driver.AllReady, 10f);
            Assert.AreEqual(4, host.Driver.Lobby.Count, "four in the lobby");
            Assert.IsFalse(host.Driver.AiFill, "a friends room starts without AI");
            int ai = 0;
            if (_capture)
            {
                // the screenshots show an AI Warden in the crew too: the host turns AI fill on for a team of five
                host.Driver.Settings.TeamSize = 5;
                host.Driver.SetAiFill(true);
                ai = 1;
            }
            Debug.Log("[OnlineCrew] lobby full, starting");
            host.Driver.StartMatch();
            yield return Until(() => svc.Driver.Phase == NetPhase.Playing && svc.Driver.LocalPlayerId != null && svc.Driver.Match != null, 10f);
            Assert.IsFalse(svc.Driver.Acting, "this phone is a guest");
            Assert.AreEqual(ai, svc.Driver.Match.Players.Count(p => p.IsBot), "AI only in the empty seats at the start");

            _mapLoaded = true;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Maps/Saltmarsh/Saltmarsh.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var runner = Object.FindAnyObjectByType<SimRunner>();
            var warden = Object.FindAnyObjectByType<WardenController>();
            var panels = Object.FindAnyObjectByType<HudPanels>();
            var marks = Object.FindAnyObjectByType<TeamMarkers>();
            Assert.IsNotNull(runner); Assert.IsNotNull(warden); Assert.IsNotNull(panels); Assert.IsNotNull(marks);
            Assert.AreSame(svc.Driver, runner.Net);
            var input = warden.GetComponent<WardenInput>();
            if (input != null) input.enabled = false;
            Debug.Log("[OnlineCrew] scene loaded");
            if (_capture) SetUpCapture();
            yield return Wait(3f);
            var notices = Object.FindAnyObjectByType<CrewNotices>();
            Assert.IsNotNull(notices, "the crew notices come with the radio");

            if (_capture)
            {
                var brief = Object.FindAnyObjectByType<CaseBriefing>();
                brief.Show();
                yield return Wait(0.5f);
                yield return Shot("00_how_a_case_works_1");
                brief.Next(); brief.Next();
                yield return Wait(0.3f);
                yield return Shot("00_how_a_case_works_3");
                brief.Close();
                yield return Wait(1.0f);
            }

            // ---- the NEXT step and the case panel
            Assert.IsTrue(panels.NextStepShown.StartsWith("Search the rooms"), "next step: " + panels.NextStepShown);
            if (_capture) { yield return Until(() => panels.RibbonAlpha > 0.95f, 15f); yield return Shot("01_next_step_ribbon"); }
            panels.TogglePanel();
            Assert.IsTrue(panels.PanelPinned);
            yield return Wait(0.6f);
            StringAssert.Contains("READ", panels.NextStepLong);
            if (_capture) yield return Shot("02_tasks_panel_open");

            // ---- the crew: four people, me among them
            panels.SetTab(true);
            yield return null;
            Assert.AreEqual(4 + ai, panels.CrewRowsShown);
            string myId = runner.LocalPlayerId;
            var m = runner.Match;
            int mine = m.Players.FindIndex(p => p.Id == myId);
            StringAssert.StartsWith("Sam Hale|YOU", panels.CrewRowText(mine));
            StringAssert.EndsWith("|OK", panels.CrewRowText(mine));
            StringAssert.Contains("MIC OFF", panels.CrewRowText(mine));     // no voice on the loopback: honest
            string hostId = host.Driver.LocalPlayerId, joeId = joe.Driver.LocalPlayerId, inesId = ines.Driver.LocalPlayerId;
            Assert.AreEqual("Night Nurse||OK", panels.CrewRowText(Index(m, hostId)));
            if (_capture) yield return Shot("03_crew_all_active");
            panels.TogglePanel();

            Debug.Log("[OnlineCrew] name tag");
            // ---- a partner's name over their head: the host walks up to me, I turn to face her
            host.Scripted = false;
            bool tagSeen = false;
            float until = Time.realtimeSinceStartup + 25f;
            while (Time.realtimeSinceStartup < until && !tagSeen)
            {
                var mePos = m.PlayerById(myId).Pos;
                var hp = host.Driver.Match.PlayerById(hostId).Pos;
                var to = new HollowLaws.Sim.Core.Vec2(mePos.X - hp.X, mePos.Y - hp.Y, mePos.Floor);
                float d = to.Length;
                var step = d > 2.2f ? new HollowLaws.Sim.Core.Vec2(hp.X + to.X / d * 0.06f, hp.Y + to.Y / d * 0.06f, mePos.Floor) : hp;
                if (hp.Floor != mePos.Floor) step = new HollowLaws.Sim.Core.Vec2(mePos.X + 1.5f, mePos.Y, mePos.Floor);
                host.Driver.SubmitLocalInput(new PlayerInput { Pos = step, Facing = HollowLaws.Sim.Core.Vec2.Heading(step, mePos) });
                if (TeammateView.TryShownPosition(hostId, out var at))
                {
                    var flat = at - warden.transform.position; flat.y = 0f;
                    if (flat.sqrMagnitude > 0.01f)
                    {
                        float want = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                        warden.SetIntent(Vector2.zero, new Vector2(Mathf.DeltaAngle(warden.transform.eulerAngles.y, want) * 0.3f, 0f), false);
                    }
                }
                for (int k = 0; k < 4; k++) if (marks.TagText(k).StartsWith("NIGHT NURSE")) tagSeen = true;
                yield return null;
            }
            Assert.IsTrue(tagSeen, "a remote person's name tag should show over their head (TeamMarkers skipped people before)");
            Assert.IsFalse(marks.TagText(0).Contains("AI"), "a person is never marked AI");
            if (_capture) { yield return Wait(0.4f); yield return Shot("04_partner_name_tag"); }
            warden.SetIntent(Vector2.zero, Vector2.zero, false);

            Debug.Log("[OnlineCrew] downed");
            // ---- a fallen person gets the downed marker (ring or arrow) and the radio calls it
            host.Driver.Match.HitPlayer(host.Driver.Match.PlayerById(inesId), "down");
            yield return Until(() => m.PlayerById(inesId).Life == LifeState.Downed && marks.DownedMarkers > 0, 5f);
            Assert.AreEqual(LifeState.Downed, m.PlayerById(inesId).Life);
            Assert.Greater(marks.DownedMarkers, 0, "a downed person must be marked (TeamMarkers skipped people before)");
            panels.TogglePanel(); panels.SetTab(true);
            yield return Wait(0.5f);
            Assert.AreEqual("Ines Varga||DOWN", panels.CrewRowText(Index(m, inesId)));
            if (_capture) yield return Shot("05_crew_down_and_marker");
            panels.TogglePanel();
            var mi = host.Driver.Match.PlayerById(inesId);                 // up again (test hook on the master)
            mi.Life = LifeState.Injured;

            Debug.Log("[OnlineCrew] leave");
            // ---- Joe leaves on purpose: everyone is told, his Warden is gone, nobody replaces him
            joe.Driver.LeaveGracefully();
            yield return Until(() => m.PlayerById(joeId).Life == LifeState.Left, 5f);
            Assert.AreEqual(LifeState.Left, m.PlayerById(joeId).Life);
            yield return Until(() => notices.History.Any(h => h.Contains("left the shift")), 5f);
            Assert.IsTrue(notices.History.Contains("Joe Marsh left the shift."), string.Join(" / ", notices.History));
            Assert.IsFalse(TeammateView.TryShownPosition(joeId, out _), "a Warden that left is not in the world");
            Assert.IsFalse(m.PlayerById(joeId).IsBot);
            yield return Wait(0.3f);
            Assert.IsTrue(panels.CrewTab && panels.PanelAlpha > 0.1f, "the crew comes up by itself when someone leaves");
            Assert.AreEqual("Joe Marsh||LEFT", panels.CrewRowText(Index(m, joeId)));
            if (_capture) yield return Shot("06_left_notice_and_crew");

            Debug.Log("[OnlineCrew] disconnect");
            // ---- Ines's connection drops: out of play (away), then she is back
            string inesToken = ines.Driver.Settings.Who.PlayerToken;
            svc.Rig.Cloud.Kill(ines.Session);
            yield return Until(() => m.PlayerById(inesId).Away, 20f);
            Assert.IsTrue(m.PlayerById(inesId).Away, "a dropped connection takes the Warden out of play");
            Assert.IsFalse(m.PlayerById(inesId).IsBot, "never an AI in her place");
            yield return Until(() => notices.History.Any(h => h.Contains("lost connection")), 20f);   // quiet first ("is away…"), then the cloud drops the link
            Assert.IsTrue(notices.History.Contains("Ines Varga lost connection…"), string.Join(" / ", notices.History));
            yield return Wait(0.3f);
            yield return Until(() => panels.CrewRowText(Index(m, inesId)) == "Ines Varga||LOST CONNECTION", 3f);
            Assert.AreEqual("Ines Varga||LOST CONNECTION", panels.CrewRowText(Index(m, inesId)));
            Assert.IsFalse(TeammateView.TryShownPosition(inesId, out _), "an away Warden is out of the world");
            if (_capture) yield return Shot("07_lost_connection");
            var back = svc.Rig.AddPhone("Ines Varga", new LinkProfile(110f, 10f), token: inesToken, look: new WardenLook(1, 3));
            back.Driver.JoinRoom(code);
            yield return Until(() => !m.PlayerById(inesId).Away, 15f);
            Assert.IsFalse(m.PlayerById(inesId).Away);
            yield return Until(() => notices.History.Contains("Ines Varga is back."), 5f);
            Assert.IsTrue(notices.History.Contains("Ines Varga is back."), string.Join(" / ", notices.History));
            if (_capture) { yield return Wait(0.5f); yield return Shot("08_back"); }
            Assert.AreEqual(ai, m.Players.Count(p => p.IsBot), "nobody was replaced by an AI, all along");
        }

        private static int Index(HollowLaws.Sim.Match m, string id) => m.Players.FindIndex(p => p.Id == id);

        // ---------------------------------------------------------------- capture (HL_CAPTURE=1)

        private void SetUpCapture()
        {
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens", "online2"));
            Directory.CreateDirectory(_dir);
            _cam = Camera.main;
            _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            _cam.targetTexture = _rt;
        }

        private IEnumerator Shot(string name)
        {
            // overlay canvases are drawn by the camera for the capture (an overlay never reaches a render texture)
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = _cam; c.planeDistance = 0.12f; }
            yield return null;
            yield return null;
            var old = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(_dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            Debug.Log("[OnlineCapture] " + name);
        }
    }
}
