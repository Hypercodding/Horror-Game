using System;
using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>Player-facing control and display settings, saved on the device (PlayerPrefs, JSON).</summary>
    [Serializable]
    public sealed class GameSettings
    {
        public const string Key = "hl.settings.v1";

        [Tooltip("Degrees of turn per screen-width of swipe.")]
        public float lookSensitivity = 180f;
        public bool invertY;
        public bool gyroEnabled;
        public float gyroSensitivity = 1f;
        [Tooltip("Joystick radius as a fraction of screen height.")]
        public float joystickSize = 0.13f;
        [Tooltip("Fraction of the radius ignored around the centre.")]
        public float deadZone = 0.12f;
        [Tooltip("Push past this fraction of the radius to sprint.")]
        public float sprintThreshold = 0.92f;
        public float fieldOfView = 68f;
        [Tooltip("Brightness offset in exposure stops, set with the calibration screen.")]
        public float brightness;
        public bool haptics = true;

        public static GameSettings Load()
        {
            var json = PlayerPrefs.GetString(Key, "");
            var s = string.IsNullOrEmpty(json) ? new GameSettings() : JsonUtility.FromJson<GameSettings>(json) ?? new GameSettings();
            s.Clamp();
            return s;
        }

        public void Save()
        {
            Clamp();
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public void Clamp()
        {
            lookSensitivity = Mathf.Clamp(lookSensitivity, 30f, 600f);
            gyroSensitivity = Mathf.Clamp(gyroSensitivity, 0.2f, 3f);
            joystickSize = Mathf.Clamp(joystickSize, 0.07f, 0.25f);
            deadZone = Mathf.Clamp(deadZone, 0f, 0.4f);
            sprintThreshold = Mathf.Clamp(sprintThreshold, 0.6f, 1f);
            fieldOfView = Mathf.Clamp(fieldOfView, 55f, 90f);
            brightness = Mathf.Clamp(brightness, -1f, 1.5f);
        }
    }
}
