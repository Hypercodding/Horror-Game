using System.Collections.Generic;
using HollowLaws.Game.Player;
using HollowLaws.Game.Story;
using NUnit.Framework;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>
    /// Today's WAIT button (StoryHud, D-24 audit) on every phone shape HudLayoutTests sweeps: it, its caption and its
    /// +15/+30 choice never sit on a thumb control (stick, sprint, crouch, the torch, LEAVE, the corner buttons) or under a
    /// cutout, and the bottom-centre toast that keeps clear of it still has room.
    /// </summary>
    public class StoryWaitLayoutTests
    {
        private static readonly float[] Widths = { 1920f, 2160f, 2340f, 2400f, 2520f };
        private static readonly (float l, float r)[] Cutouts = { (0f, 0f), (90f, 0f), (0f, 90f) };
        private static readonly (float size, float pull)[] Sticks = { (0.13f, 1.65f), (0.10f, 1.3f), (0.16f, 2.0f), (0.13f, 2.2f) };

        private static IEnumerable<HudLayout.Frame> Frames()
        {
            foreach (var w in Widths) foreach (var c in Cutouts) foreach (var s in Sticks)
                yield return new HudLayout.Frame(w, c.l, c.r, s.size, s.pull);
        }

        private static string Name(HudLayout.Frame f) => $"{f.W}x1080 cutout L{f.SafeLeft}/R{f.SafeRight} stick {f.StickSize}/{f.SprintPull}";

        private static void Clear(Rect a, string what, HudLayout.Frame f)
        {
            Assert.GreaterOrEqual(a.xMin, f.SafeLeft - 0.01f, $"{what} under the left cutout ({Name(f)})");
            Assert.LessOrEqual(a.xMax, f.W - f.SafeRight + 0.01f, $"{what} under the right cutout or off screen ({Name(f)})");
            Assert.GreaterOrEqual(a.yMin, 0f, $"{what} off the bottom ({Name(f)})");
            var controls = new[]
            {
                HudLayout.TasksButton(f), HudLayout.TopRightButtons(f), HudLayout.StickColumn(f),
                HudLayout.Crouch(f), HudLayout.HideButton(f), HudLayout.TorchButton(f),
            };
            for (int i = 0; i < controls.Length; i++)
            {
                var c = controls[i];
                var grown = Rect.MinMaxRect(c.xMin - HudLayout.Gap + 0.5f, c.yMin - HudLayout.Gap + 0.5f, c.xMax + HudLayout.Gap - 0.5f, c.yMax + HudLayout.Gap - 0.5f);
                Assert.IsFalse(a.Overlaps(grown), $"{what} {a} is within a gap of touch control #{i} {c} ({Name(f)})");
            }
        }

        [Test]
        public void WaitItsCaptionAndItsChoiceKeepOffEveryControl()
        {
            foreach (var f in Frames())
            {
                Clear(StoryHud.WaitRect(f), "WAIT", f);
                Clear(StoryHud.WaitObstacle(f), "WAIT and its caption", f);
                Clear(StoryHud.WaitChoiceRect(f), "the wait choice", f);
                Assert.IsFalse(StoryHud.WaitChoiceRect(f).Overlaps(StoryHud.WaitRect(f)), "the choice covers its own button");
            }
        }

        [Test]
        public void TheToastKeepsClearOfWaitAndStillHasRoom()
        {
            foreach (var f in Frames())
            {
                var toast = HudLayout.FitCentre(f, 32f, 96f, 900f, StoryHud.WaitObstacle(f));
                Assert.Greater(toast.width, 500f, $"the toast is squeezed ({Name(f)})");
                Assert.IsFalse(toast.Overlaps(StoryHud.WaitObstacle(f)), $"the toast sits on WAIT ({Name(f)})");
                Assert.IsFalse(toast.Overlaps(HudLayout.StickColumn(f)), $"the toast sits on the stick ({Name(f)})");
            }
        }
    }
}
