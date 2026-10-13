using HollowLaws.Game.Player;
using NUnit.Framework;
using UnityEngine;

namespace HollowLaws.Tests
{
    public class ControlsTests
    {
        [Test]
        public void StickHasADeadZoneAndFullRangeOutsideIt()
        {
            Assert.AreEqual(Vector2.zero, StickMath.Move(new Vector2(10, 0), 100, 0.12f, 1.3f, out _));
            var half = StickMath.Move(new Vector2(56, 0), 100, 0.12f, 1.3f, out bool sprintHalf);
            Assert.AreEqual(0.5f, half.x, 1e-3f);
            Assert.IsFalse(sprintHalf);
            var rim = StickMath.Move(new Vector2(0, 110), 100, 0.12f, 1.3f, out bool sprintRim);
            Assert.AreEqual(1f, rim.magnitude, 1e-4f);
            Assert.IsFalse(sprintRim, "the rim is full walking speed, not sprint");
            StickMath.Move(new Vector2(0, 140), 100, 0.12f, 1.3f, out bool sprintUp);
            Assert.IsTrue(sprintUp, "dragging up past the ring sprints (PUBG style)");
            StickMath.Move(new Vector2(160, 20), 100, 0.12f, 1.3f, out bool sprintSide);
            StickMath.Move(new Vector2(0, -160), 100, 0.12f, 1.3f, out bool sprintBack);
            Assert.IsFalse(sprintSide || sprintBack, "never sprint sideways or backwards");
            StickMath.Move(new Vector2(110, 140), 100, 0.12f, 1.3f, out bool sprintWide);
            Assert.IsFalse(sprintWide, "outside the 30 degree cone");
            Assert.AreEqual(new Vector2(0, 100), StickMath.KnobOffset(new Vector2(0, 150), 100));
        }

        [Test]
        public void SmoothLookPaysOutTheWholeTurnAcrossFrames()
        {
            var pending = Vector2.zero;
            var first = StickMath.SmoothLook(ref pending, new Vector2(30, 0), 1f / 30f);
            Assert.Greater(first.x, 0f);
            Assert.Less(first.x, 30f, "a burst is spread over frames, not applied at once");
            float total = first.x;
            for (int i = 0; i < 30; i++) total += StickMath.SmoothLook(ref pending, Vector2.zero, 1f / 30f).x;
            Assert.AreEqual(30f, total, 0.01f, "nothing is lost");
            Assert.AreEqual(1f, StickMath.LookAcceleration(0.2f), 1e-5f);
            Assert.AreEqual(1.5f, StickMath.LookAcceleration(5f), 1e-5f);
        }

        [Test]
        public void OldSettingsMigrateToFasterLook()
        {
            string before = PlayerPrefs.GetString(GameSettings.Key, "");
            try
            {
                PlayerPrefs.SetString(GameSettings.Key, "{\"lookSensitivity\":180,\"sprintThreshold\":0.92,\"fieldOfView\":70}");
                var s = GameSettings.Load();
                Assert.AreEqual(360f, s.lookSensitivity);
                Assert.AreEqual(1.65f, s.sprintPull, 1e-5f);
                Assert.AreEqual(0.55f, s.controlsOpacity, 1e-5f);
                Assert.AreEqual(70f, s.fieldOfView, "other settings are kept");
                Assert.AreEqual(GameSettings.CurrentVersion, s.version);
            }
            finally
            {
                if (before.Length > 0) PlayerPrefs.SetString(GameSettings.Key, before); else PlayerPrefs.DeleteKey(GameSettings.Key);
            }
        }

        [Test]
        public void SettingsSaveLoadAndClamp()
        {
            string before = PlayerPrefs.GetString(GameSettings.Key, "");
            try
            {
                var s = new GameSettings { lookSensitivity = 240f, fieldOfView = 120f, haptics = false, gyroEnabled = true, brightness = 0.4f };
                s.Save();
                var back = GameSettings.Load();
                Assert.AreEqual(240f, back.lookSensitivity);
                Assert.AreEqual(90f, back.fieldOfView, "FOV is clamped to 55..90");
                Assert.IsFalse(back.haptics);
                Assert.IsTrue(back.gyroEnabled);
                Assert.AreEqual(0.4f, back.brightness, 1e-5f);
            }
            finally
            {
                if (before.Length > 0) PlayerPrefs.SetString(GameSettings.Key, before); else PlayerPrefs.DeleteKey(GameSettings.Key);
            }
        }
    }
}
