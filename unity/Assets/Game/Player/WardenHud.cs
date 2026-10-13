using System;
using HollowLaws.Game.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// The touch HUD, built in code (no hand-made prefabs): floating stick visuals, a large context button, crouch,
    /// a stamina bar, a status line (tier / fps), and the settings screen (look, stick, FOV, brightness, gyro, haptics).
    /// Presentation only.
    /// </summary>
    public sealed class WardenHud : MonoBehaviour
    {
        public WardenController warden;
        public WardenInput input;
        public Camera playerCamera;
        public Interactor interactor;

        public bool SettingsOpen => _settings != null && _settings.activeSelf;
        public int InteractCount { get; private set; }

        private RectTransform _canvas, _stickBase, _stickKnob, _staminaFill, _sprintMarker;
        private Text _sprintLabel;
        private bool _shownSprint = true;
        private RectTransform[] _buttons = new RectTransform[0];
        private GameObject _settings;
        private Text _status, _crouchLabel, _actionLabel;
        private int _shownAction = -1;
        private static readonly string[] ActionNames = { "SEARCH", "OPEN", "CLOSE", "LOCKED" };
        private Sprite _circle;
        private Font _font;
        private ColorAdjustments _grade;
        private float _baseExposure;
        private float _fps = 30f;
        private float _nextStatus;
        private int _shownTier = -1, _shownFps = -1, _shownGait = -1;
        private static readonly string[] GaitNames = { "walk", "crouch", "sprint" };
        private readonly System.Collections.Generic.Dictionary<int, string> _statusCache = new System.Collections.Generic.Dictionary<int, string>();

        private void Start()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _circle = CircleSprite(128);
            BuildCanvas();
            var volume = FindAnyObjectByType<Volume>();
            if (volume != null && volume.profile.TryGet(out _grade)) _baseExposure = _grade.postExposure.value;
            ApplyVisualSettings(input != null ? input.Settings : GameSettings.Load());
        }

        // ---------------- per frame ----------------

        private void Update()
        {
            _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f), 0.05f);
            _status.enabled = !SettingsOpen;
            UpdateActionLabel();
            if (warden != null)
            {
                _staminaFill.anchorMax = new Vector2(Mathf.Clamp01(warden.Stamina01), 1f);
                _staminaFill.GetComponent<Image>().color = warden.Exhausted ? new Color(0.8f, 0.3f, 0.25f, 0.8f) : new Color(0.85f, 0.85f, 0.8f, 0.6f);
                // text only when something changed, at most twice a second: no per-frame string allocations
                int gait = warden.IsSprinting ? 2 : warden.IsCrouching ? 1 : 0;
                int fps = Mathf.RoundToInt(_fps), tier = TierBudget.CurrentTier;
                if (Time.unscaledTime >= _nextStatus && (gait != _shownGait || fps != _shownFps || tier != _shownTier))
                {
                    _nextStatus = Time.unscaledTime + 0.5f;
                    _shownGait = gait; _shownFps = fps; _shownTier = tier;
                    int key = (tier * 1000 + Mathf.Clamp(fps, 0, 999)) * 3 + gait;
                    if (!_statusCache.TryGetValue(key, out var line))
                        _statusCache[key] = line = QualitySettings.names[tier] + "  " + fps + " fps  " + GaitNames[gait];
                    _status.text = line;
                    _crouchLabel.text = gait == 1 ? "STAND" : "CROUCH";
                }
            }
        }

        private void UpdateActionLabel()
        {
            if (_actionLabel == null) return;
            var door = interactor != null ? interactor.Focus : null;
            int action = door == null ? 0 : door.locked ? 3 : door.IsOpen ? 2 : 1;
            if (action == _shownAction) return;
            _shownAction = action;
            _actionLabel.text = ActionNames[action];
        }

        public void ShowStick(bool active, Vector2 originScreen, Vector2 fingerScreen, bool sprinting)
        {
            if (_stickBase == null) return;
            _stickBase.gameObject.SetActive(active);
            if (!active) return;
            var s = input != null ? input.Settings : null;
            float radius = (s != null ? s.joystickSize : 0.13f) * Screen.height;
            float pull = s != null ? s.sprintPull : 1.3f;
            _stickBase.position = originScreen;
            _stickBase.sizeDelta = Vector2.one * radius * 2f / _canvas.localScale.x;
            _stickKnob.position = originScreen + StickMath.KnobOffset(fingerScreen - originScreen, radius, sprinting ? pull : 1f);
            _stickKnob.sizeDelta = _stickBase.sizeDelta * 0.42f;
            // the SPRINT marker sits above the ring where the thumb has to go; it lights while sprinting
            _sprintMarker.position = originScreen + Vector2.up * radius * pull;
            _sprintMarker.sizeDelta = _stickKnob.sizeDelta * 1.15f;
            if (sprinting != _shownSprint)
            {
                _shownSprint = sprinting;
                _sprintMarker.GetComponent<Image>().color = sprinting ? new Color(0.91f, 0.64f, 0.24f, 0.75f) : new Color(1, 1, 1, 0.1f);
                _sprintLabel.color = sprinting ? new Color(0.1f, 0.08f, 0.05f, 0.95f) : new Color(1, 1, 1, 0.45f);
            }
        }

        public bool IsOverButton(Vector2 screen)
        {
            foreach (var b in _buttons)
                if (b != null && b.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(b, screen, null)) return true;
            return SettingsOpen;
        }

        /// <summary>The context action: uses what the player looks at (a door), otherwise search (feedback only for now).</summary>
        public void Interact()
        {
            InteractCount++;
            if (interactor != null) interactor.Use();
#if UNITY_ANDROID || UNITY_IOS
            if (input == null || input.Settings.haptics) Handheld.Vibrate();
#endif
        }

        // ---------------- building ----------------

        private void BuildCanvas()
        {
            var go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            _canvas = (RectTransform)go.transform;

            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            _stickBase = Img("StickBase", _canvas, _circle, new Color(1, 1, 1, 0.12f));
            _stickKnob = Img("StickKnob", _stickBase, _circle, new Color(1, 1, 1, 0.35f));
            _sprintMarker = Img("SprintMarker", _stickBase, _circle, new Color(1, 1, 1, 0.1f));
            _sprintLabel = Label("SprintLabel", _sprintMarker, "SPRINT", 20, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.45f));
            ((RectTransform)_sprintLabel.transform).anchorMin = Vector2.zero; ((RectTransform)_sprintLabel.transform).anchorMax = Vector2.one;
            ((RectTransform)_sprintLabel.transform).offsetMin = ((RectTransform)_sprintLabel.transform).offsetMax = Vector2.zero;
            _stickBase.gameObject.SetActive(false);

            var search = RoundButton("Search", new Vector2(-190, 230), 260, "SEARCH", Interact);
            _actionLabel = search.GetComponentInChildren<Text>();
            var crouch = RoundButton("Crouch", new Vector2(-430, 130), 150, "CROUCH", () => warden.ToggleCrouch());
            _crouchLabel = crouch.GetComponentInChildren<Text>();
            var gear = CornerButton("SettingsButton", new Vector2(-70, -70), new Vector2(110, 110), "⚙", OpenSettings);
            _buttons = new[] { search, crouch, gear };

            var bar = Img("Stamina", _canvas, null, new Color(0, 0, 0, 0.35f));
            Anchor(bar, new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(420, 10));
            _staminaFill = Img("Fill", bar, null, Color.white);
            _staminaFill.anchorMin = Vector2.zero; _staminaFill.anchorMax = Vector2.one;
            _staminaFill.offsetMin = _staminaFill.offsetMax = Vector2.zero;

            _status = Label("Status", _canvas, "", 26, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.55f));
            Anchor((RectTransform)_status.transform, new Vector2(0, 1), new Vector2(260, -40), new Vector2(480, 40));

            _settings = BuildSettingsPanel();
            _settings.SetActive(false);
        }

        private GameObject BuildSettingsPanel()
        {
            var s = input != null ? input.Settings : GameSettings.Load();
            var panel = Img("Settings", _canvas, null, new Color(0.02f, 0.02f, 0.02f, 1f));
            panel.anchorMin = Vector2.zero; panel.anchorMax = Vector2.one; panel.offsetMin = panel.offsetMax = Vector2.zero;
            var title = Label("Title", panel, "SETTINGS", 46, TextAnchor.UpperLeft, Color.white);
            Anchor((RectTransform)title.transform, new Vector2(0, 1), new Vector2(380, -70), new Vector2(600, 60));

            float y = -170;
            void Row(string label, float min, float max, float value, Action<float> set, string fmt)
            {
                MakeSlider(panel, label, new Vector2(0, 1), new Vector2(560, y), min, max, value, set, fmt);
                y -= 92;
            }
            Row("Look sensitivity", 60, 900, s.lookSensitivity, v => s.lookSensitivity = v, "0");
            Row("Joystick size", 0.07f, 0.25f, s.joystickSize, v => s.joystickSize = v, "0.00");
            Row("Joystick dead zone", 0f, 0.4f, s.deadZone, v => s.deadZone = v, "0.00");
            Row("Sprint: drag up past ring", 1.1f, 1.8f, s.sprintPull, v => s.sprintPull = v, "0.00");
            Row("Field of view", 55, 90, s.fieldOfView, v => { s.fieldOfView = v; ApplyVisualSettings(s); }, "0");
            Row("Gyro sensitivity", 0.2f, 3f, s.gyroSensitivity, v => s.gyroSensitivity = v, "0.0");
            MakeToggle(panel, "Gyro look", new Vector2(220, y), s.gyroEnabled, v => s.gyroEnabled = v);
            MakeToggle(panel, "Vibration", new Vector2(620, y), s.haptics, v => s.haptics = v);
            MakeToggle(panel, "Invert look", new Vector2(1020, y), s.invertY, v => s.invertY = v);

            // brightness calibration (right side)
            var calib = Img("Calibration", panel, null, Color.black);
            Anchor(calib, new Vector2(1, 1), new Vector2(-330, -330), new Vector2(420, 300));
            var mark = Img("Mark", calib, _circle, new Color(0.035f, 0.035f, 0.035f, 1f));
            mark.sizeDelta = new Vector2(120, 120);
            var hint = Label("Hint", panel, "Raise brightness until the circle is BARELY visible.", 24, TextAnchor.UpperCenter, new Color(1, 1, 1, 0.7f));
            Anchor((RectTransform)hint.transform, new Vector2(1, 1), new Vector2(-330, -520), new Vector2(460, 70));
            MakeSlider(panel, "Brightness", new Vector2(1, 1), new Vector2(-330, -600), -1f, 1.5f, s.brightness,
                v => { s.brightness = v; ApplyVisualSettings(s); }, "+0.00;-0.00");

            var close = CornerButton("Close", new Vector2(-170, 90), new Vector2(260, 100), "DONE", () =>
            {
                if (input != null) input.ApplySettings(s); else s.Save();
                ApplyVisualSettings(s);
                _settings.SetActive(false);
            });
            close.SetParent(panel, false);
            close.anchorMin = close.anchorMax = new Vector2(1, 0);
            close.anchoredPosition = new Vector2(-170, 90);
            return panel.gameObject;
        }

        private void OpenSettings() => _settings.SetActive(true);

        public void ApplyVisualSettings(GameSettings s)
        {
            if (playerCamera != null) playerCamera.fieldOfView = s.fieldOfView;
            if (_grade != null) _grade.postExposure.value = _baseExposure + s.brightness;
        }

        // ---------------- tiny UI kit ----------------

        private RectTransform Img(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return (RectTransform)go.transform;
        }

        private Text Label(string name, Transform parent, string text, int size, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font; t.text = text; t.fontSize = size; t.alignment = align; t.color = color;
            t.raycastTarget = false;
            return t;
        }

        private static void Anchor(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        private RectTransform RoundButton(string name, Vector2 posFromBottomRight, float size, string text, Action onClick)
        {
            var r = Img(name, _canvas, _circle, new Color(1, 1, 1, 0.16f));
            Anchor(r, new Vector2(1, 0), posFromBottomRight, Vector2.one * size);
            AddButton(r, onClick);
            var l = Label("Label", r, text, Mathf.RoundToInt(size * 0.13f), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.75f));
            ((RectTransform)l.transform).anchorMin = Vector2.zero; ((RectTransform)l.transform).anchorMax = Vector2.one;
            ((RectTransform)l.transform).offsetMin = ((RectTransform)l.transform).offsetMax = Vector2.zero;
            return r;
        }

        private RectTransform CornerButton(string name, Vector2 posFromTopRight, Vector2 size, string text, Action onClick)
        {
            var r = Img(name, _canvas, null, new Color(1, 1, 1, 0.12f));
            Anchor(r, new Vector2(1, 1), posFromTopRight, size);
            AddButton(r, onClick);
            var l = Label("Label", r, text, 44, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.8f));
            ((RectTransform)l.transform).anchorMin = Vector2.zero; ((RectTransform)l.transform).anchorMax = Vector2.one;
            ((RectTransform)l.transform).offsetMin = ((RectTransform)l.transform).offsetMax = Vector2.zero;
            return r;
        }

        private static void AddButton(RectTransform r, Action onClick)
        {
            r.GetComponent<Image>().raycastTarget = true;
            var b = r.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => onClick());
        }

        private void MakeSlider(RectTransform parent, string label, Vector2 anchor, Vector2 pos, float min, float max, float value, Action<float> set, string fmt)
        {
            var row = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(parent, false);
            Anchor(row, anchor, pos, new Vector2(820, 70));
            var name = Label("Name", row, label, 28, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.85f));
            Anchor((RectTransform)name.transform, new Vector2(0, 0.5f), new Vector2(160, 0), new Vector2(320, 60));
            var valueText = Label("Value", row, value.ToString(fmt), 28, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.6f));
            Anchor((RectTransform)valueText.transform, new Vector2(1, 0.5f), new Vector2(-50, 0), new Vector2(100, 60));

            var bg = Img("Track", row, null, new Color(1, 1, 1, 0.15f));
            Anchor(bg, new Vector2(0.5f, 0.5f), new Vector2(110, 0), new Vector2(360, 12));
            var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(bg, false); fillArea.anchorMin = Vector2.zero; fillArea.anchorMax = Vector2.one; fillArea.offsetMin = fillArea.offsetMax = Vector2.zero;
            var fill = Img("Fill", fillArea, null, new Color(0.85f, 0.85f, 0.75f, 0.7f));
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0, 1); fill.offsetMin = fill.offsetMax = Vector2.zero;
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(bg, false); handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one; handleArea.offsetMin = handleArea.offsetMax = Vector2.zero;
            var handle = Img("Handle", handleArea, _circle, Color.white);
            handle.sizeDelta = new Vector2(46, 46);
            handle.GetComponent<Image>().raycastTarget = true;

            var slider = bg.gameObject.AddComponent<Slider>();
            bg.GetComponent<Image>().raycastTarget = true;
            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = min; slider.maxValue = max; slider.value = value;
            slider.onValueChanged.AddListener(v => { set(v); valueText.text = v.ToString(fmt); });
        }

        private void MakeToggle(RectTransform parent, string label, Vector2 pos, bool value, Action<bool> set)
        {
            var box = Img(label, parent, null, new Color(1, 1, 1, 0.15f));
            Anchor(box, new Vector2(0, 1), pos, new Vector2(56, 56));
            box.GetComponent<Image>().raycastTarget = true;
            var check = Img("Check", box, null, new Color(0.9f, 0.9f, 0.8f, 0.9f));
            check.anchorMin = new Vector2(0.2f, 0.2f); check.anchorMax = new Vector2(0.8f, 0.8f); check.offsetMin = check.offsetMax = Vector2.zero;
            var t = box.gameObject.AddComponent<Toggle>();
            t.targetGraphic = box.GetComponent<Image>(); t.graphic = check.GetComponent<Image>(); t.isOn = value;
            t.onValueChanged.AddListener(v => set(v));
            var l = Label("Label", box, label, 28, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.85f));
            Anchor((RectTransform)l.transform, new Vector2(1, 0.5f), new Vector2(150, 0), new Vector2(260, 56));
        }

        private static Sprite CircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float r = size / 2f;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    byte a = (byte)(Mathf.Clamp01(r - d) * 255);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
