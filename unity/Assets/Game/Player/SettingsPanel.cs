using System;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// The settings screen: a dark card with two columns (Controls and Graphics; Display and Sound), thin sliders with an amber fill,
    /// pill switches, and a brightness calibration patch. Built in code.
    /// </summary>
    public static class SettingsPanel
    {
        public static GameObject Build(ISettingsHost hud, RectTransform canvas, GameSettings s)
        {
            var font = hud.UiFont;
            var shade = Ui.Img("Settings", canvas, null, new Color(0f, 0f, 0f, 0.72f), stretch: true);
            shade.GetComponent<Image>().raycastTarget = true;
            var card = Ui.Img("Card", shade, hud.RoundedSprite, new Color(0.07f, 0.08f, 0.09f, 0.97f), sliced: true);
            Ui.Anchor(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1560, 960));
            var title = Ui.Label("Title", card, font, "Settings", 52, TextAnchor.MiddleLeft, Color.white);
            Ui.Anchor((RectTransform)title.transform, new Vector2(0, 1), new Vector2(330, -70), new Vector2(520, 70));

            float yl = -170, yr = -170;
            void Section(string text, float x, ref float y)
            {
                var l = Ui.Label(text, card, font, text.ToUpperInvariant(), 22, TextAnchor.MiddleLeft, WardenHud.Amber);
                Ui.Anchor((RectTransform)l.transform, new Vector2(0, 1), new Vector2(x + 330, y), new Vector2(660, 30));
                y -= 50;
            }
            void Row(float x, ref float y, string label, float min, float max, float value, Action<float> set, string fmt)
            {
                Slider(hud, card, label, new Vector2(x, y), min, max, value, set, fmt);
                y -= 80;
            }
            void Switch(float x, ref float y, string label, bool value, Action<bool> set)
            {
                Toggle(hud, card, label, new Vector2(x, y), value, set);
                y -= 70;
            }

            // left: how you move and look (the gyro is a way to look), then the graphics tier
            Section("Controls", 70, ref yl);
            Row(70, ref yl, "Look sensitivity", 60, 900, s.lookSensitivity, v => s.lookSensitivity = v, "0");
            Row(70, ref yl, "Controls opacity", 0.15f, 1f, s.controlsOpacity, v => { s.controlsOpacity = v; hud.ApplyVisualSettings(s); }, "0%");
            Row(70, ref yl, "Joystick size", 0.07f, 0.25f, s.joystickSize, v => s.joystickSize = v, "0.00");
            Row(70, ref yl, "Sprint distance", 1.3f, 2.2f, s.sprintPull, v => s.sprintPull = v, "0.00");
            Switch(70, ref yl, "Invert look", s.invertY, v => s.invertY = v);
            Switch(70, ref yl, "Vibration", s.haptics, v => s.haptics = v);
            Switch(70, ref yl, "Gyro look", s.gyroEnabled, v => s.gyroEnabled = v);
            Row(70, ref yl, "Gyro sensitivity", 0.2f, 3f, s.gyroSensitivity, v => s.gyroSensitivity = v, "0.0");
            Section("Graphics", 70, ref yl);
            Choice(hud, card, "Quality", new Vector2(70, yl), s.graphicsTier, v =>
            {
                s.graphicsTier = v;
                int tier = v >= 0 ? v : HollowLaws.Game.Perf.DeviceTier.Pick();
                QualitySettings.SetQualityLevel(Mathf.Clamp(tier, 0, QualitySettings.names.Length - 1), true);
                Application.targetFrameRate = HollowLaws.Game.Perf.DeviceTier.FrameRate(tier);
            });
            yl -= 80;

            // right: what you see, then what you hear
            Section("Display", 820, ref yr);
            Row(820, ref yr, "Field of view", 55, 90, s.fieldOfView, v => { s.fieldOfView = v; hud.ApplyVisualSettings(s); }, "0");
            Row(820, ref yr, "Brightness", -1f, 1.5f, s.brightness, v => { s.brightness = v; hud.ApplyVisualSettings(s); }, "+0.00;-0.00");
            var calib = Ui.Img("Calibration", card, hud.RoundedSprite, Color.black, sliced: true);
            Ui.Anchor(calib, new Vector2(0, 1), new Vector2(820 + 160, yr - 60), new Vector2(300, 150));
            var mark = Ui.Img("Mark", calib, hud.DiscSprite, new Color(0.035f, 0.035f, 0.035f, 1f));
            mark.sizeDelta = new Vector2(90, 90);
            var hint = Ui.Label("Hint", card, font, "Raise brightness until the circle is barely visible.", 22, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.65f));
            Ui.Anchor((RectTransform)hint.transform, new Vector2(0, 1), new Vector2(820 + 520, yr - 60), new Vector2(380, 120));
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            yr -= 170;
            Section("Sound", 820, ref yr);
            Row(820, ref yr, "Volume", 0f, 1f, s.volume, v => { s.volume = v; hud.ApplyVisualSettings(s); }, "0%");
            // the recorded voices of the story's people and calls, under the master volume
            Row(820, ref yr, "Voices", 0f, 1f, s.voiceVolume, v => { s.voiceVolume = v; hud.ApplyVisualSettings(s); }, "0%");
            // spoken lines as text too (accessibility); dialogue cards always show their words
            Switch(820, ref yr, "Subtitles", s.subtitles, v => { s.subtitles = v; hud.ApplyVisualSettings(s); });
            // voice chat with friends: on asks the system for the microphone (never asked at a match's start)
            Switch(820, ref yr, "Voice chat (mic)", VoiceConsent.Allowed, v => { if (v) VoiceConsent.Allow(); else VoiceConsent.Decline(); });

            var done = Ui.Img("Done", card, hud.RoundedSprite, WardenHud.Amber, sliced: true);
            Ui.Anchor(done, new Vector2(1, 1), new Vector2(-170, -70), new Vector2(240, 84));   // top right: never under a row
            var dl = Ui.Label("Label", done, font, "Done", 34, TextAnchor.MiddleCenter, new Color(0.08f, 0.06f, 0.03f));
            Ui.Stretch((RectTransform)dl.transform);
            Ui.AddButton(done, () => hud.CloseSettings(s));
            if (hud.Leave != null)
            {
                // back to the Warden's office: a quiet glass button, away from Done so it is never hit by mistake
                var leave = Ui.Img("Leave", card, hud.RoundedSprite, new Color(1, 1, 1, 0.1f), sliced: true);
                Ui.Anchor(leave, new Vector2(1, 1), new Vector2(-500, -70), new Vector2(330, 84));
                // online it is final: the crew is told you left and your Warden leaves the case
                var ll = Ui.Label("Label", leave, font, HollowLaws.Game.Online.NetService.InOnlineCase ? "Leave the case" : "Leave to office", 30, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.85f));
                Ui.Stretch((RectTransform)ll.transform);
                var leaveAction = hud.Leave;
                bool online = HollowLaws.Game.Online.NetService.InOnlineCase;
                float armedUntil = -1f;
                Ui.AddButton(leave, () =>
                {
                    // online a second tap confirms: leaving a crew mid-case is not something to do by accident
                    if (online && Time.unscaledTime > armedUntil) { armedUntil = Time.unscaledTime + 3f; ll.text = "Tap again: leave"; return; }
                    s.Save();
                    leaveAction();
                });
            }
            return shade.gameObject;
        }

        private static void Slider(ISettingsHost hud, RectTransform parent, string label, Vector2 pos, float min, float max, float value, Action<float> set, string fmt)
        {
            var row = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(parent, false);
            Ui.Anchor(row, new Vector2(0, 1), new Vector2(pos.x + 330, pos.y), new Vector2(660, 70));
            var name = Ui.Label("Name", row, hud.UiFont, label, 30, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.9f));
            Ui.Anchor((RectTransform)name.transform, new Vector2(0, 0.5f), new Vector2(130, 0), new Vector2(260, 60));
            string Show(float v) => fmt == "0%" ? Mathf.RoundToInt(v * 100) + "%" : v.ToString(fmt);
            var valueText = Ui.Label("Value", row, hud.UiFont, Show(value), 28, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.55f));
            Ui.Anchor((RectTransform)valueText.transform, new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(90, 60));

            var track = Ui.Img("Track", row, hud.RoundedSprite, new Color(1, 1, 1, 0.14f), sliced: true);
            Ui.Anchor(track, new Vector2(0.5f, 0.5f), new Vector2(95, 0), new Vector2(280, 8));
            var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(track, false);
            Ui.Stretch(fillArea);
            var fill = Ui.Img("Fill", fillArea, hud.RoundedSprite, WardenHud.Amber, sliced: true);
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0, 1); fill.offsetMin = fill.offsetMax = Vector2.zero;
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(track, false);
            Ui.Stretch(handleArea);
            var handle = Ui.Img("Handle", handleArea, hud.DiscSprite, Color.white);
            handle.sizeDelta = new Vector2(40, 40);
            handle.GetComponent<Image>().raycastTarget = true;
            var slider = track.gameObject.AddComponent<UnityEngine.UI.Slider>();
            track.GetComponent<Image>().raycastTarget = true;
            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = min; slider.maxValue = max; slider.value = value;
            slider.onValueChanged.AddListener(v => { set(v); valueText.text = Show(v); });
        }

        private static readonly string[] Tiers = { "Auto", "Low", "Mid", "High", "Ultra" };

        /// <summary>A setting with named steps: tap to go to the next (Auto -> Low -> Mid -> High -> Ultra).</summary>
        private static void Choice(ISettingsHost hud, RectTransform parent, string label, Vector2 pos, int value, Action<int> set)
        {
            var row = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(parent, false);
            Ui.Anchor(row, new Vector2(0, 1), new Vector2(pos.x + 330, pos.y), new Vector2(660, 64));
            var name = Ui.Label("Name", row, hud.UiFont, label, 30, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.9f));
            Ui.Anchor((RectTransform)name.transform, new Vector2(0, 0.5f), new Vector2(130, 0), new Vector2(260, 60));
            var button = Ui.Img("Button", row, hud.RoundedSprite, new Color(1, 1, 1, 0.16f), sliced: true);
            Ui.Anchor(button, new Vector2(1, 0.5f), new Vector2(-130, 0), new Vector2(220, 56));
            var text = Ui.Label("Value", button, hud.UiFont, "", 28, TextAnchor.MiddleCenter, WardenHud.Amber);
            Ui.Stretch((RectTransform)text.transform);
            int current = value;
            void Show() => text.text = current < 0 ? $"Auto ({QualitySettings.names[QualitySettings.GetQualityLevel()]})" : Tiers[current + 1];
            Show();
            Ui.AddButton(button, () => { current = current >= 3 ? -1 : current + 1; set(current); Show(); });
        }

        private static void Toggle(ISettingsHost hud, RectTransform parent, string label, Vector2 pos, bool value, Action<bool> set)
        {
            var row = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(parent, false);
            Ui.Anchor(row, new Vector2(0, 1), new Vector2(pos.x + 330, pos.y), new Vector2(660, 64));
            var name = Ui.Label("Name", row, hud.UiFont, label, 30, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.9f));
            Ui.Anchor((RectTransform)name.transform, new Vector2(0, 0.5f), new Vector2(130, 0), new Vector2(260, 60));
            var pill = Ui.Img("Pill", row, hud.RoundedSprite, new Color(1, 1, 1, 0.16f), sliced: true);
            Ui.Anchor(pill, new Vector2(1, 0.5f), new Vector2(-80, 0), new Vector2(96, 48));
            var pillImg = pill.GetComponent<Image>();
            pillImg.raycastTarget = true;
            var knob = Ui.Img("Knob", pill, hud.DiscSprite, Color.white);
            knob.sizeDelta = new Vector2(38, 38);
            void Show(bool on)
            {
                knob.anchorMin = knob.anchorMax = new Vector2(on ? 0.74f : 0.26f, 0.5f);
                knob.anchoredPosition = Vector2.zero;
                pillImg.color = on ? WardenHud.Amber : new Color(1, 1, 1, 0.16f);
            }
            Show(value);
            var t = pill.gameObject.AddComponent<UnityEngine.UI.Toggle>();
            t.targetGraphic = pillImg;
            t.isOn = value;
            t.onValueChanged.AddListener(v => { set(v); Show(v); });
        }
    }
}
