using System.Collections.Generic;
using HollowLaws.Game.Player;
using NUnit.Framework;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>
    /// The HUD's geometry (HudLayout) on every phone shape we ship to: 16:9 to 21:9, a camera cutout on either side,
    /// several joystick sizes. Owner QA 2026-10-16: "How to play" sat on the sprint chevron, the tutorial card hid the task
    /// counts. Nothing that shows text may sit on a touch control, and the cards must not sit on each other.
    /// </summary>
    public class HudLayoutTests
    {
        private static readonly float[] Widths = { 1920f, 2160f, 2340f, 2400f, 2520f };        // 16:9, 18:9, 19.5:9, 20:9, 21:9
        private static readonly (float l, float r)[] Cutouts = { (0f, 0f), (90f, 0f), (0f, 90f) };
        private static readonly (float size, float pull)[] Sticks = { (0.13f, 1.65f), (0.10f, 1.3f), (0.16f, 2.0f), (0.13f, 2.2f) };
        // the case panel's heights: the tutorial's list (no NEXT), a case with three lines of NEXT, the crew of five
        private static readonly float[] PanelHeights = { 316f, 424f, 312f };

        private static IEnumerable<HudLayout.Frame> Frames()
        {
            foreach (var w in Widths) foreach (var c in Cutouts) foreach (var s in Sticks)
                yield return new HudLayout.Frame(w, c.l, c.r, s.size, s.pull);
        }

        private static string Name(HudLayout.Frame f) => $"{f.W}x1080 cutout L{f.SafeLeft}/R{f.SafeRight} stick {f.StickSize}/{f.SprintPull}";

        private static Rect[] Controls(HudLayout.Frame f) => new[]
        {
            HudLayout.TasksButton(f), HudLayout.TopRightButtons(f), HudLayout.Stick(f), HudLayout.SprintMarker(f),
            HudLayout.Crouch(f), HudLayout.HideButton(f),
        };

        private static void Clear(Rect a, string what, HudLayout.Frame f)
        {
            Assert.GreaterOrEqual(a.xMin, f.SafeLeft - 0.01f, $"{what} under the left cutout ({Name(f)})");
            Assert.LessOrEqual(a.xMax, f.W - f.SafeRight + 0.01f, $"{what} under the right cutout or off screen ({Name(f)})");
            var controls = Controls(f);
            for (int i = 0; i < controls.Length; i++)
                Assert.IsFalse(a.Overlaps(controls[i]), $"{what} {a} overlaps touch control #{i} {controls[i]} ({Name(f)})");
        }

        [Test]
        public void TheCasePanelNeverCoversATouchControl()
        {
            foreach (var f in Frames())
                foreach (var h in PanelHeights)
                {
                    var p = HudLayout.Panel(f, h);
                    Clear(p, $"case panel h{h}", f);
                    Assert.LessOrEqual(p.yMax, HudLayout.H - 20f, "the panel stays on screen");
                }
        }

        [Test]
        public void TheDefaultPanelSitsUnderTheChecklistButtonWithRoomAboveTheSprintChevron()
        {
            var f = HudLayout.Frame.Default(2400f);
            var p = HudLayout.Panel(f, 424f);
            Assert.AreEqual(146f, p.xMin, "beside the checklist button, not pushed right");
            Assert.Greater(p.yMin - HudLayout.SprintMarker(f).yMax, 40f, "a clear gap over the sprint chevron");
            Assert.LessOrEqual(p.width, 0.25f * f.W, "compact: about a quarter of a 20:9 screen wide");
        }

        [Test]
        public void TopCardsFitBesideThePanelAndTheButtons()
        {
            foreach (var f in Frames())
                foreach (bool panelOpen in new[] { false, true })
                {
                    var panel = panelOpen ? HudLayout.Panel(f, 424f) : Rect.zero;
                    var ribbon = HudLayout.FitTop(f, HudLayout.RibbonY, HudLayout.RibbonH, 1060f, panel);
                    var tut = HudLayout.FitTop(f, HudLayout.TutorialY, HudLayout.TutorialH, 1180f, panel);
                    foreach (bool tutorial in new[] { false, true })
                    {
                        var toast = HudLayout.FitTop(f, HudLayout.ToastY(tutorial), HudLayout.ToastH, 1100f, panel);
                        var notice = HudLayout.FitTop(f, HudLayout.NoticeY(tutorial), HudLayout.NoticeH, 980f, panel);
                        foreach (var (r, what) in new[] { (ribbon, "NEXT ribbon"), (toast, "toast"), (notice, "crew notice") })
                        {
                            if (panelOpen && what == "NEXT ribbon") continue;          // the ribbon never shows beside the panel
                            Assert.GreaterOrEqual(r.width, 560f, $"{what} has room ({Name(f)}, panel {panelOpen})");
                            Clear(r, what, f);
                            if (panelOpen) Assert.IsFalse(r.Overlaps(panel), $"{what} {r} on the panel {panel} ({Name(f)})");
                        }
                        Assert.IsFalse(toast.Overlaps(notice), "the toast and the crew notice stack");
                        if (tutorial) Assert.IsFalse(toast.Overlaps(tut) || notice.Overlaps(tut), "both sit under the tutorial card");
                    }
                    // the tutorial card shows only with room for it (else it steps aside while the panel is open)
                    if (tut.width >= 640f)
                    {
                        Clear(tut, "tutorial card", f);
                        if (panelOpen) Assert.IsFalse(tut.Overlaps(panel), $"tutorial card {tut} on the panel {panel} ({Name(f)})");
                    }
                    else Assert.IsTrue(panelOpen, $"the tutorial card always has room while the panel is shut ({Name(f)})");
                }
        }

        [Test]
        public void TheTutorialCardStaysBesideTheOpenPanelOnAnOrdinaryPhone()
        {
            foreach (var w in Widths)
            {
                var f = HudLayout.Frame.Default(w);
                var tut = HudLayout.FitTop(f, HudLayout.TutorialY, HudLayout.TutorialH, 1180f, HudLayout.Panel(f, 316f));
                Assert.GreaterOrEqual(tut.width, 640f, $"{w}: the card narrows beside the panel instead of hiding");
            }
        }

        [Test]
        public void BottomLinesStackAndKeepOffTheThumbs()
        {
            foreach (var f in Frames())
            {
                var radio = HudLayout.FitBottom(f, HudLayout.RadioY, HudLayout.RadioH, 1100f);
                Assert.GreaterOrEqual(radio.width, 700f, Name(f));
                Clear(radio, "radio line", f);
                var revive = HudLayout.Centred(f.W * 0.5f, HudLayout.ReviveY, 560f, HudLayout.ReviveH);
                Clear(revive, "revive banner", f);
                var binding = Rect.MinMaxRect(f.W * 0.5f - 310f, HudLayout.BindingY - 7f, f.W * 0.5f + 310f, HudLayout.BindingY + 7f + 26f + 17f);  // bar + label
                Clear(binding, "binding bar", f);
                var stamina = HudLayout.Centred(f.W * 0.5f, HudLayout.StaminaY, 360f, 8f);
                var all = new[] { (stamina, "stamina"), (radio, "radio"), (revive, "revive"), (binding, "binding") };
                for (int i = 0; i < all.Length; i++)
                    for (int j = i + 1; j < all.Length; j++)
                        Assert.IsFalse(all[i].Item1.Overlaps(all[j].Item1), $"{all[i].Item2} overlaps {all[j].Item2} ({Name(f)})");
            }
        }

        [Test]
        public void WorldPromptsStayInTheMiddleBand()
        {
            foreach (var f in Frames())
                foreach (float top in new[] { HudLayout.H, HudLayout.H - HudLayout.TutorialY - HudLayout.TutorialH * 0.5f })
                {
                    var band = HudLayout.PromptBand(f, top);
                    var radio = HudLayout.FitBottom(f, HudLayout.RadioY, HudLayout.RadioH, 1100f);
                    foreach (var c in new[] { new Vector2(band.xMin, band.yMin), new Vector2(band.xMin, band.yMax), new Vector2(band.xMax, band.yMin), new Vector2(band.xMax, band.yMax) })
                    {
                        var prompt = HudLayout.Centred(c.x, c.y, 2f * HudLayout.PromptHalf, 2f * HudLayout.PromptHalf);
                        Clear(prompt, "world prompt", f);
                        Assert.LessOrEqual(prompt.yMax, top, $"a prompt under the tutorial card ({Name(f)})");
                        Assert.IsFalse(prompt.Overlaps(radio), "a prompt over the radio line");
                    }
                }
        }

        [Test]
        public void DownedArrowLabelsKeepOffTheControlsAndThePanel()
        {
            foreach (var f in Frames())
            {
                var panel = HudLayout.Panel(f, 424f);
                foreach (float x in new[] { 0f, f.W * 0.5f, f.W })
                {
                    float cx = HudLayout.ClampArrowX(f, panel, x, 210f);
                    // the label runs the whole height band an arrow can take on the left/right edges
                    var label = Rect.MinMaxRect(cx - 210f, 0f, cx + 210f, HudLayout.H);
                    Assert.IsFalse(label.Overlaps(panel), $"arrow label at {cx} on the panel ({Name(f)})");
                    Assert.IsFalse(label.Overlaps(HudLayout.StickColumn(f)) || label.Overlaps(HudLayout.Crouch(f)), $"arrow label at {cx} on a thumb control ({Name(f)})");
                }
            }
        }
    }
}
