using System;
using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>Player-facing control and display settings, saved on the device (PlayerPrefs, JSON).</summary>
    [Serializable]
    public sealed class GameSettings
    {
        public const string Key = "hl.settings.v1";
        public const int CurrentVersion = 4;

        [Tooltip("Settings layout version (2: faster look, PUBG-style sprint). 0 = saved before versions existed.")]
        public int version;
        [Tooltip("Degrees of turn per screen-width of swipe.")]
        public float lookSensitivity = 360f;
        public bool invertY;
        public bool gyroEnabled;
        public float gyroSensitivity = 1f;
        [Tooltip("Joystick radius as a fraction of screen height.")]
        public float joystickSize = 0.13f;
        [Tooltip("Fraction of the radius ignored around the centre.")]
        public float deadZone = 0.12f;
        [Tooltip("Drag up this many stick radii to sprint (1.65 = a clear gap above the ring).")]
        public float sprintPull = 1.65f;
        [Tooltip("Opacity of the on-screen controls (joystick, buttons).")]
        public float controlsOpacity = 0.55f;
        public float fieldOfView = 68f;
        [Tooltip("Brightness offset in exposure stops, set with the calibration screen.")]
        public float brightness;
        [Tooltip("Graphics quality: -1 automatic (from the phone's hardware), 0 Low, 1 Mid, 2 High, 3 Ultra.")]
        public int graphicsTier = -1;
        public bool haptics = true;
        [Tooltip("Master volume 0..1.")]
        public float volume = 1f;
        [Tooltip("The recorded voices of the story's people and calls, 0..1 (under the master volume).")]
        public float voiceVolume = 1f;
        [Tooltip("Spoken lines also show as text (accessibility). On by default.")]
        public bool subtitles = true;

        public static GameSettings Load()
        {
            var json = PlayerPrefs.GetString(Key, "");
            var s = string.IsNullOrEmpty(json) ? new GameSettings() : JsonUtility.FromJson<GameSettings>(json) ?? new GameSettings();
            if (s.version < 2)
            {
                // v1 turned only 180 degrees per screen width and sprinted when the stick was pushed to the rim any way
                if (s.lookSensitivity <= 180f) s.lookSensitivity = 360f;
            }
            if (s.version < 3 && s.volume <= 0f) s.volume = 1f;     // saved before volume existed
            if (s.version < 3)
            {
                // v3: the sprint marker sits further above the stick (owner: "should have more gap"); opacity is new
                s.sprintPull = 1.65f;
                if (s.controlsOpacity <= 0f) s.controlsOpacity = 0.55f;
            }
            if (s.version < 4)
            {
                // v4: recorded voices: their own volume, and subtitles (on unless the player turns them off)
                s.voiceVolume = 1f;
                s.subtitles = true;
            }
            s.version = CurrentVersion;
            s.Clamp();
            return s;
        }

        public void Save()
        {
            version = CurrentVersion;
            Clamp();
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public void Clamp()
        {
            lookSensitivity = Mathf.Clamp(lookSensitivity, 60f, 900f);
            gyroSensitivity = Mathf.Clamp(gyroSensitivity, 0.2f, 3f);
            joystickSize = Mathf.Clamp(joystickSize, 0.07f, 0.25f);
            deadZone = Mathf.Clamp(deadZone, 0f, 0.4f);
            sprintPull = Mathf.Clamp(sprintPull, 1.3f, 2.2f);
            controlsOpacity = Mathf.Clamp(controlsOpacity, 0.15f, 1f);
            volume = Mathf.Clamp01(volume);
            voiceVolume = Mathf.Clamp01(voiceVolume);
            fieldOfView = Mathf.Clamp(fieldOfView, 55f, 90f);
            brightness = Mathf.Clamp(brightness, -1f, 1.5f);
            graphicsTier = Mathf.Clamp(graphicsTier, -1, 3);
        }
    }
}
