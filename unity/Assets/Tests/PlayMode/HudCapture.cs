using System;
using System.Collections;
using System.IO;
using HollowLaws.Game.Case;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Model;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HollowLaws.Tests
{
    /// <summary>
    /// The HUD in the real Saltmarsh scene at phone shapes (HUD QA 2026-10-16): 2400x1080 (20:9, the owner's A05s),
    /// 1920x1080 (16:9) and 2400x1080 with a camera cutout on the left. Tutorial (card, toast, the case panel opened by
    /// hand) and a case (NEXT ribbon, panel open on TASKS and CREW, the panel coming up by itself and clearing off, a
    /// downed teammate with the radio line). The HUD is drawn by the camera into a render texture, so the stick (placed
    /// in screen pixels by the input) is put at its home from HudLayout for the picture. Opt-in, needs the GPU:
    ///   HL_CAPTURE=1 Unity -batchmode -projectPath unity -runTests -testPlatform PlayMode -testFilter HollowLaws.Tests.HudCapture
    /// Pictures go to HL_OUT (default reports/screens/hud_fix/after).
    /// </summary>
    public class HudCapture
    {
        private static readonly (int w, int h, float cutLeft, string tag)[] Shapes =
            { (2400, 1080, 0f, "2400x1080"), (1920, 1080, 0f, "1920x1080"), (2400, 1080, 80f, "2400x1080_cutout") };

        private string _out;
        private Camera _cam;

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator TutorialHud()
        {
            if (Environment.GetEnvironmentVariable("HL_CAPTURE") != "1") Assert.Ignore("set HL_CAPTURE=1 (and run with graphics) to capture");
            var mode = HollowLaws.Game.Maps.GameSession.Mode;
            HollowLaws.Game.Maps.GameSession.Mode = HollowLaws.Game.Maps.GameMode.Tutorial;
            try
            {
                yield return Load();
                var runner = UnityEngine.Object.FindAnyObjectByType<SimRunner>();
                var panels = UnityEngine.Object.FindAnyObjectByType<HudPanels>();
                yield return Wait(3f);
                runner.Queue(x => x.MarkLaw(TutorialGuide.Law, runner.LocalPlayerId));      // the board's toast under the card
                yield return Wait(1.2f);
                foreach (var s in Shapes)
                {
                    yield return Shape(s);
                    yield return Shot(s.tag + "_tutorial");
                    panels.TogglePanel();
                    yield return Wait(0.8f);
                    Assert.IsFalse(panels.NextHeadingShown, "no empty NEXT in the tutorial");
                    yield return Shot(s.tag + "_tutorial_panel_open");
                    panels.TogglePanel();
                    yield return Wait(1.2f);
                }
            }
            finally { HollowLaws.Game.Maps.GameSession.Mode = mode; HudLayout.CutoutOverride = null; }
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator CaseHud()
        {
            if (Environment.GetEnvironmentVariable("HL_CAPTURE") != "1") Assert.Ignore("set HL_CAPTURE=1 (and run with graphics) to capture");
            int teammates = HollowLaws.Game.Maps.GameSession.Teammates;
            HollowLaws.Game.Maps.GameSession.Teammates = 3;
            try
            {
                yield return Load();
                var runner = UnityEngine.Object.FindAnyObjectByType<SimRunner>();
                var panels = UnityEngine.Object.FindAnyObjectByType<HudPanels>();
                runner.Queue(x => { foreach (var p in x.Players) p.Invulnerable = true; x.Entity.HoldPosition = true; });
                yield return Wait(2.5f);
                Assert.AreEqual(0f, panels.PanelAlpha, 0.01f, "the panel does not open by itself at the start");
                bool first = true;
                string bot = null;
                foreach (var s in Shapes)
                {
                    yield return Shape(s);
                    if (first) { yield return Wait(1f); yield return Shot(s.tag + "_case_next_ribbon"); }
                    panels.TogglePanel();
                    yield return Wait(0.8f);
                    yield return Shot(s.tag + "_case_panel_tasks");
                    panels.SetTab(true);
                    yield return Wait(0.3f);
                    yield return Shot(s.tag + "_case_panel_crew");
                    panels.SetTab(false);
                    panels.TogglePanel();
                    yield return Wait(1.5f);
                    if (first)
                    {
                        // an objective moves on: the panel comes up by itself, then clears off after AutoShowS
                        var m = runner.Match;
                        string law = m.Laws.Find(l => !l.IsHidden).Def.Id;
                        runner.Queue(x => x.MarkLaw(law, runner.LocalPlayerId));
                        yield return Wait(0.9f);
                        Assert.Greater(panels.PanelAlpha, 0.9f, "it comes up when an objective moves on");
                        yield return Shot(s.tag + "_case_auto_open");
                        yield return Wait(HudPanels.AutoShowS + 1.5f);
                        Assert.Less(panels.PanelAlpha, 0.05f, "and clears off by itself");
                        yield return Shot(s.tag + "_case_auto_closed");
                        // a teammate goes down: the downed marker or arrow, the radio line
                        bot = m.Players.Find(p => p.IsBot).Id;
                        runner.Queue(x => { var b = x.PlayerById(bot); b.Invulnerable = false; x.HitPlayer(b, "down"); });
                        yield return Wait(1.0f);
                        first = false;
                    }
                    yield return Shot(s.tag + "_case_downed_radio");
                    // the downed teammate off screen to the right, left, behind (bottom) and ahead while looking down (top):
                    // the edge arrow's words stay upright, inside the screen and off the controls
                    var marks = UnityEngine.Object.FindAnyObjectByType<TeamMarkers>();
                    var mm = runner.Match;
                    string downed = bot;
                    var meP = mm.PlayerById(runner.LocalPlayerId).Pos;
                    var room = mm.Map.NearestRoom(meP);
                    var at = room.Clamp(new HollowLaws.Sim.Core.Vec2(meP.X + 3f, meP.Y + 0.5f, meP.Floor));
                    runner.Queue(x => { var b = x.PlayerById(downed); if (b.Life != LifeState.Downed) x.HitPlayer(b, "down"); b.Pos = b.PrevPos = at; b.BleedOutTicks = Math.Max(b.BleedOutTicks, HollowLaws.Sim.Core.SimTime.Seconds(60)); });
                    var body = UnityEngine.Object.FindAnyObjectByType<WardenController>().transform;
                    yield return Wait(1.5f);                                                   // the body settles where it is drawn
                    var shown = HollowLaws.Game.Presentation.TeammateView.TryShownPosition(downed, out var drawn) ? drawn : HollowLaws.Game.Sim.SimSpace.ToUnity(at);
                    var flat = shown - _cam.transform.position;
                    float toBot = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;                   // Unity yaw facing the body as drawn
                    var yaw0 = body.rotation;
                    var pitch = _cam.transform.localRotation;
                    foreach (var (side, yaw, look) in new[] { ("right", toBot - 90f, 0f), ("left", toBot + 90f, 0f), ("behind", toBot + 180f, 0f), ("ahead_look_down", toBot, 80f) })
                    {
                        // still down, and nobody near enough to pull her up (the others wait in the morgue)
                        var far = mm.Map.Room("room.morgue").Center;
                        runner.Queue(x =>
                        {
                            foreach (var o in x.Players) if (o.IsBot && o.Id != downed) o.Pos = o.PrevPos = far;
                            var b = x.PlayerById(downed);
                            if (b.Life != LifeState.Downed) x.HitPlayer(b, "down");
                            b.Pos = b.PrevPos = at;
                        });
                        float until = Time.realtimeSinceStartup + 1.2f;
                        while (Time.realtimeSinceStartup < until)
                        {
                            body.rotation = Quaternion.Euler(0f, yaw, 0f);
                            _cam.transform.localRotation = Quaternion.Euler(look, 0f, 0f);
                            yield return null;
                        }
                        bool any = false;
                        for (int k = 0; k < 4; k++)
                            if (marks.ArrowLabel(k, out var text, out bool upright)) { any = true; Assert.IsTrue(upright, $"{side}: '{text}' is turned"); }
                        Debug.Log($"[HudCapture] arrow {side}: shown {any}, markers {marks.DownedMarkers}, view yaw {body.eulerAngles.y:0} cam {_cam.transform.eulerAngles}");
                        yield return Shot(s.tag + "_downed_arrow_" + side);
                    }
                    body.rotation = yaw0;
                    _cam.transform.localRotation = pitch;
                }
            }
            finally { HollowLaws.Game.Maps.GameSession.Teammates = teammates; HudLayout.CutoutOverride = null; }
        }

        // ---------------------------------------------------------------- helpers

        private IEnumerator Load()
        {
            LogAssert.ignoreFailingMessages = true;
            PlayerPrefs.SetInt(CaseBriefing.SeenKey, 1);
            _out = Environment.GetEnvironmentVariable("HL_OUT") ?? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens", "hud_fix", "after"));
            Directory.CreateDirectory(_out);
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Maps/Saltmarsh/Saltmarsh.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var runner = UnityEngine.Object.FindAnyObjectByType<SimRunner>();
            for (float t = 0; runner.Match == null && t < 30f; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsNotNull(runner.Match, "the match did not start");
            var input = UnityEngine.Object.FindAnyObjectByType<WardenInput>();
            if (input != null) input.enabled = false;
            foreach (var c in UnityEngine.Object.FindObjectsByType<WardenController>(FindObjectsSortMode.None)) c.enabled = false;   // the capture turns the view
            _cam = Camera.main;
        }

        private IEnumerator Shape((int w, int h, float cutLeft, string tag) s)
        {
            var old = _cam.targetTexture;
            _cam.targetTexture = new RenderTexture(s.w, s.h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            if (old != null) old.Release();
            HudLayout.CutoutOverride = new Vector2(s.cutLeft, 0f);
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = _cam; c.planeDistance = 0.12f; }
            yield return Wait(0.5f);
        }

        /// <summary>The stick at its home (the input places it in screen pixels, which a render texture does not have).</summary>
        private static void PlaceStick()
        {
            var hud = UnityEngine.Object.FindAnyObjectByType<WardenHud>();
            if (hud == null) return;
            var f = HudLayout.Current;
            float r = f.StickSize * HudLayout.H;
            foreach (var t in hud.Canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if (t.name == "Stick")
                {
                    t.anchorMin = t.anchorMax = Vector2.zero;
                    t.anchoredPosition = HudLayout.StickHome(f);
                    t.sizeDelta = Vector2.one * 2f * r;
                    t.localRotation = Quaternion.identity; t.localScale = Vector3.one;
                    var pos = t.localPosition; pos.z = 0f; t.localPosition = pos;
                }
                else if (t.name == "Knob" || t.name == "Sprint")
                {
                    t.anchorMin = t.anchorMax = new Vector2(0.5f, 0.5f);
                    t.anchoredPosition = t.name == "Knob" ? Vector2.zero : new Vector2(0f, r * f.SprintPull);
                    t.sizeDelta = Vector2.one * 2f * r * (t.name == "Knob" ? 0.4f : 0.42f);
                    var pos = t.localPosition; pos.z = 0f; t.localPosition = pos;
                }
            }
        }

        private IEnumerator Shot(string name)
        {
            PlaceStick();
            yield return null;
            PlaceStick();
            yield return null;                                     // (WaitForEndOfFrame never comes in batch mode)
            var rt = _cam.targetTexture;
            _cam.Render();
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(_out, name + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
            Debug.Log($"[HudCapture] {name} panel {UnityEngine.Object.FindAnyObjectByType<HudPanels>()?.PanelRect} frame W {HudLayout.Current.W} cut {HudLayout.Current.SafeLeft}");
        }

        private static IEnumerator Wait(float s)
        {
            float until = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < until) yield return null;
        }
    }
}
