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
            Assert.AreEqual(Vector2.zero, StickMath.Move(new Vector2(10, 0), 100, 0.12f, 0.92f, out _));
            var half = StickMath.Move(new Vector2(56, 0), 100, 0.12f, 0.92f, out bool sprintHalf);
            Assert.AreEqual(0.5f, half.x, 1e-3f);
            Assert.IsFalse(sprintHalf);
            var edge = StickMath.Move(new Vector2(0, 150), 100, 0.12f, 0.92f, out bool sprintEdge);
            Assert.AreEqual(1f, edge.magnitude, 1e-4f);
            Assert.IsTrue(sprintEdge, "pushing to the rim sprints");
            Assert.AreEqual(new Vector2(0, 100), StickMath.KnobOffset(new Vector2(0, 150), 100));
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
