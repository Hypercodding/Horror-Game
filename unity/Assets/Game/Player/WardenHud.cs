using System;
using System.Collections.Generic;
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
    /// The touch HUD, built in code (no hand-made prefabs). Owner brief (2026-10-13): modern and intuitive, PUBG-like:
    ///   - the joystick is always visible (bottom-left) at the opacity set in Settings; a SPRINT marker sits clearly above it
    ///     (drag into it to sprint, let go inside it to lock sprint)
    ///   - actions appear where they happen: a round door icon floats on the door you can reach; tap it to open/close
    ///   - icons, not words; dark glass circles with thin rings; amber when something is active (art bible palette)
    ///   - no debug text in normal play; stamina shows only when you are tired
    /// Presentation only. The map and the objectives list live in HudPanels (one concept per file).
    /// </summary>
    public sealed class WardenHud : MonoBehaviour, ISettingsHost
    {
        public WardenController warden;
        public WardenInput input;
        public Camera playerCamera;
        public Interactor interactor;
        [Header("Look (set by the scene builder; built-ins are used if missing)")]
        public Font font;
        public Sprite icDoorOpen, icDoorClosed, icCrouch, icStand, icSprint, icLock, icSettings;

        /// <summary>When a map sets this (Harrow Court), a torch button sits over crouch: tap to switch your torch on or off
        /// (owner 2026-10-17: "an option to use the flashlight... useful in dark areas"). Unset: the torch is always on.</summary>
        public Light torch;
        public Sprite icTorchOn, icTorchOff;
        private Image _torchIcon;
        private int _shownTorch = -1;
        private float _torchIntensity = 9f;            // Harrow's softer room torch (HarrowBuilder)

        public bool TorchOn => torch != null && torch.enabled && torch.intensity > 0.01f;

        /// <summary>Switch the torch (intensity, so a light budget that enables lights cannot undo an "off").</summary>
        public void ToggleTorch()
        {
            if (torch == null) return;
            if (torch.intensity > 0.01f) _torchIntensity = torch.intensity;
            else if (_torchIntensity < 0.01f) _torchIntensity = 9f;
            if (TorchOn) torch.intensity = 0f;
            else { torch.enabled = true; torch.intensity = _torchIntensity; }
        }

        public bool SettingsOpen => _settings != null && _settings.activeSelf;
        public int InteractCount { get; private set; }
        /// <summary>The HUD canvas (other HUD parts attach here).</summary>
        public RectTransform Canvas => _canvas;
        /// <summary>The door button while it shows (other prompts step aside from it).</summary>
        public RectTransform DoorPrompt => _promptGroup != null && _promptGroup.alpha > 0.3f ? _prompt : null;
        /// <summary>The group that the controls-opacity setting fades.</summary>
        public RectTransform ControlsRoot { get; private set; }

        public static readonly Color Amber = new Color(0.91f, 0.64f, 0.24f, 1f);
        public static readonly Color Glass = new Color(0.05f, 0.06f, 0.07f, 0.55f);
        public static readonly Color Line = new Color(1f, 1f, 1f, 0.85f);

        private RectTransform _canvas, _stickBase, _stickKnob, _sprintMarker, _staminaFill, _prompt;
        private CanvasGroup _controls, _promptGroup, _staminaGroup;
        private Image _sprintRing, _sprintIcon, _crouchIcon, _promptIcon, _knobImage;
        private Text _promptLabel, _status;
        private readonly List<RectTransform> _buttons = new List<RectTransform>();
        private readonly List<(RectTransform r, Vector2 pos, float anchorX)> _edgeButtons = new List<(RectTransform, Vector2, float)>();
        private Vector2 _shownCut = new Vector2(-1f, -1f);
        private GameObject _settings;
        private float _fps = 30f, _nextStatus, _promptAlpha, _staminaAlpha;
        private int _shownAction = -1, _shownCrouch = -1, _shownSprint = -1;
        private bool _showStatus;

        public Font UiFont => font;
        /// <summary>Leave the match for the office (not in self-tests: they never see the office). Online this is a
        /// deliberate leave: everyone is told this Warden left the case for good.</summary>
        public Action Leave => HollowLaws.Game.Maps.Boot.SkipsOffice ? (Action)null
            : () =>
            {
                if (HollowLaws.Game.Online.NetService.InOnlineCase) HollowLaws.Game.Online.NetService.Instance.LeaveRoom();
                HollowLaws.Game.Maps.SceneFlow.Go(HollowLaws.Game.Maps.MapKeys.Office, "Back to the office");
            };
        public Sprite DiscSprite { get; private set; }
        public Sprite RingSprite { get; private set; }
        public Sprite ThinRingSprite { get; private set; }
        public Sprite RoundedSprite { get; private set; }

        private void Awake()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            DiscSprite = HudSprites.Disc(256, 0f);
            RingSprite = HudSprites.Disc(256, 0.045f);
            ThinRingSprite = HudSprites.Disc(256, 0.022f);
            RoundedSprite = HudSprites.RoundedRect(96, 28);
        }

        private void Start()
        {
            _showStatus = WardenInput.StateLogging || HollowLaws.Game.Perf.LaunchOptions.Has("-overlay");
            BuildCanvas();
            ApplyVisualSettings(input != null ? input.Settings : GameSettings.Load());
        }

        // ---------------------------------------------------------------- per frame

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(dt, 1e-4f), 0.05f);
            UpdateLayoutFrame();
            UpdatePrompt(dt);
            if (warden == null || _staminaGroup == null) return;

            // stamina: only while it is not full
            float st = Mathf.Clamp01(warden.Stamina01);
            _staminaAlpha = Mathf.MoveTowards(_staminaAlpha, st < 0.995f ? 1f : 0f, dt * 2f);
            _staminaGroup.alpha = _staminaAlpha;
            _staminaFill.anchorMax = new Vector2(st, 1f);

            int lit = TorchOn ? 1 : 0;
            if (_torchIcon != null && lit != _shownTorch)
            {
                _shownTorch = lit;
                _torchIcon.sprite = lit == 1 ? icTorchOn : icTorchOff;
                _torchIcon.color = lit == 1 ? Amber : Line;
            }

            int crouch = warden.IsCrouching ? 1 : 0;
            if (crouch != _shownCrouch)
            {
                _shownCrouch = crouch;
                _crouchIcon.sprite = crouch == 1 && icStand != null ? icStand : icCrouch;
                _crouchIcon.color = crouch == 1 ? Amber : Line;
            }
            if (_showStatus && Time.unscaledTime >= _nextStatus)
            {
                _nextStatus = Time.unscaledTime + 0.5f;
                _status.text = QualitySettings.names[TierBudget.CurrentTier] + "  " + Mathf.RoundToInt(_fps) + " fps";
            }
        }

        /// <summary>Feeds HudLayout the canvas width, the camera-cutout insets and the stick settings; moves the corner
        /// buttons off a cutout when it changes (a phone turned the other way round puts the notch on the other side).</summary>
        private void UpdateLayoutFrame()
        {
            if (_canvas == null) return;
            var safe = Screen.safeArea;
            float k = HudLayout.H / Mathf.Max(1f, Screen.height);
            var s = input != null ? input.Settings : null;
            var cut = HudLayout.CutoutOverride ?? new Vector2(safe.xMin * k, (Screen.width - safe.xMax) * k);
            HudLayout.Current = new HudLayout.Frame(_canvas.rect.width, cut.x, cut.y,
                s != null ? s.joystickSize : 0.13f, s != null ? s.sprintPull : 1.65f);
            if (cut == _shownCut) return;
            _shownCut = cut;
            foreach (var (r, pos, ax) in _edgeButtons)
                if (r != null) r.anchoredPosition = pos + new Vector2(HudLayout.EdgeShift(HudLayout.Current, ax), 0f);
        }

        /// <summary>The door icon follows the door in reach (screen-projected) and fades in and out.</summary>
        private void UpdatePrompt(float dt)
        {
            if (_promptGroup == null) return;
            var door = interactor != null ? interactor.Focus : null;
            bool show = door != null && !SettingsOpen && playerCamera != null;
            Vector3 sp = Vector3.zero;
            if (show)
            {
                sp = playerCamera.WorldToScreenPoint(door.Centre + Vector3.down * 0.1f);
                show = sp.z > 0.2f;
            }
            _promptAlpha = Mathf.MoveTowards(_promptAlpha, show ? 1f : 0f, dt * 6f);
            _promptGroup.alpha = _promptAlpha;
            _promptGroup.blocksRaycasts = _promptAlpha > 0.5f;
            if (!show) return;
            // keep it on screen and out of the thumbs' corners (the same middle band as every world prompt: at 12 % it
            // could sit on the sprint chevron)
            _prompt.position = WorldPrompt.Clamp(sp);
            int action = door.useLabel != null ? 4 : door.locked ? 3 : door.IsOpen ? 2 : 1;
            if (action != _shownAction || (action == 4 && !ReferenceEquals(door.useLabel, _promptLabel.text)))
            {
                _shownAction = action;
                if (action == 4)
                {
                    _promptIcon.sprite = icDoorOpen;
                    _promptLabel.text = door.useLabel;       // a lift button: its own word (set on change, not per frame)
                    _promptIcon.color = Line;
                    return;
                }
                _promptIcon.sprite = action == 2 ? icDoorClosed : icDoorOpen;
                _promptLabel.text = action == 1 ? "OPEN" : action == 2 ? "CLOSE" : "LOCKED";
                _promptIcon.color = action == 3 ? new Color(1f, 0.45f, 0.4f) : Line;
            }
        }

        /// <summary>Is a touch on a HUD control (so it must not move or look)?</summary>
        public bool IsOverButton(Vector2 screen)
        {
            foreach (var b in _buttons)
                if (b != null && b.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(b, screen, null))
                    return true;
            if (_promptGroup != null && _promptGroup.blocksRaycasts && RectTransformUtility.RectangleContainsScreenPoint(_prompt, screen, null)) return true;
            return SettingsOpen || HudPanels.AnyOpen || HollowLaws.Game.Case.CaseBoard.Open || HollowLaws.Game.Case.ClueInspect.Open || HollowLaws.Game.Case.CaseBriefing.Open;
        }

        /// <summary>Registers a control built by another HUD part so touches on it are left to it.</summary>
        public void RegisterButton(RectTransform r) => _buttons.Add(r);

        /// <summary>The context action: uses what the player looks at (a door). Keyboard E / pad A / tapping the door icon.</summary>
        public void Interact()
        {
            InteractCount++;
            if (interactor != null && interactor.Use())
            {
#if UNITY_ANDROID || UNITY_IOS
                if (input == null || input.Settings.haptics) Handheld.Vibrate();
#endif
            }
        }

        /// <summary>Joystick: origin and finger in screen pixels (origin bottom-left).</summary>
        public void ShowStick(Vector2 originScreen, Vector2 fingerScreen, bool touching, bool sprinting, bool locked)
        {
            if (_stickBase == null) return;
            var s = input != null ? input.Settings : null;
            float radius = (s != null ? s.joystickSize : 0.13f) * Screen.height;
            float pull = s != null ? s.sprintPull : 1.65f;
            float k = 1f / _canvas.localScale.x;
            _stickBase.position = originScreen;
            _stickBase.sizeDelta = Vector2.one * radius * 2f * k;
            _stickKnob.position = originScreen + StickMath.KnobOffset(fingerScreen - originScreen, radius, sprinting ? pull : 1f);
            _stickKnob.sizeDelta = _stickBase.sizeDelta * 0.4f;
            _sprintMarker.position = originScreen + Vector2.up * radius * pull;
            _sprintMarker.sizeDelta = _stickBase.sizeDelta * 0.42f;
            int state = locked ? 2 : sprinting ? 1 : 0;
            if (state == _shownSprint) return;
            _shownSprint = state;
            _sprintRing.color = state > 0 ? Amber : new Color(1, 1, 1, 0.55f);
            _sprintIcon.sprite = state == 2 && icLock != null ? icLock : icSprint;
            _sprintIcon.color = state > 0 ? Amber : new Color(1, 1, 1, 0.75f);
            _knobImage.color = state > 0 ? new Color(Amber.r, Amber.g, Amber.b, 0.55f) : new Color(1, 1, 1, 0.32f);
        }

        // ---------------------------------------------------------------- building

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

            // everything the thumbs use lives under one group: the opacity setting fades it as a whole
            ControlsRoot = new GameObject("Controls", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            ControlsRoot.SetParent(_canvas, false);
            Ui.Stretch(ControlsRoot);
            _controls = ControlsRoot.GetComponent<CanvasGroup>();

            // joystick: glass disc + ring, knob, and the SPRINT marker above it
            _stickBase = Ui.Img("Stick", ControlsRoot, DiscSprite, Glass);
            Ui.Img("Ring", _stickBase, RingSprite, new Color(1, 1, 1, 0.55f), stretch: true);
            _stickKnob = Ui.Img("Knob", _stickBase, DiscSprite, new Color(1, 1, 1, 0.32f));
            _knobImage = _stickKnob.GetComponent<Image>();
            Ui.Img("KnobRing", _stickKnob, ThinRingSprite, new Color(1, 1, 1, 0.8f), stretch: true);
            _sprintMarker = Ui.Img("Sprint", _stickBase, DiscSprite, Glass);
            _sprintRing = Ui.Img("SprintRing", _sprintMarker, ThinRingSprite, new Color(1, 1, 1, 0.55f), stretch: true).GetComponent<Image>();
            _sprintIcon = Ui.Img("SprintIcon", _sprintMarker, icSprint, new Color(1, 1, 1, 0.75f), inset: 0.22f).GetComponent<Image>();

            // crouch (right thumb, low) and settings (top right)
            var crouch = RoundButton("Crouch", ControlsRoot, new Vector2(1, 0), new Vector2(-170, 170), 150, icCrouch, () => warden.ToggleCrouch());
            _crouchIcon = crouch.Find("Icon").GetComponent<Image>();
            if (torch != null)
            {
                if (torch.intensity > 0.01f) _torchIntensity = torch.intensity;
                var tb = RoundButton("Torch", ControlsRoot, new Vector2(1, 0), new Vector2(-170, 360), 120, TorchOn ? icTorchOn : icTorchOff, ToggleTorch);
                _torchIcon = tb.Find("Icon").GetComponent<Image>();
            }
            RoundButton("Settings", _canvas, new Vector2(1, 1), new Vector2(-80, -80), 96, icSettings, OpenSettings);

            // a tiny centre dot: where "looking at" is
            var dot = Ui.Img("Dot", _canvas, DiscSprite, new Color(1, 1, 1, 0.28f));
            Ui.Anchor(dot, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7, 7));

            // the door prompt, positioned on the door each frame
            _prompt = Ui.Img("DoorPrompt", _canvas, DiscSprite, Glass);
            _prompt.sizeDelta = new Vector2(132, 132);
            _promptGroup = _prompt.gameObject.AddComponent<CanvasGroup>();
            _promptGroup.alpha = 0f;
            _promptGroup.blocksRaycasts = false;
            Ui.Img("Ring", _prompt, RingSprite, new Color(1, 1, 1, 0.75f), stretch: true);
            _promptIcon = Ui.Img("Icon", _prompt, icDoorOpen, Line, inset: 0.24f).GetComponent<Image>();
            _promptLabel = Ui.Label("Label", _prompt, font, "OPEN", 24, TextAnchor.UpperCenter, new Color(1, 1, 1, 0.85f));
            Ui.Anchor((RectTransform)_promptLabel.transform, new Vector2(0.5f, 0f), new Vector2(0, -26), new Vector2(200, 34));
            Ui.AddButton(_prompt, Interact);

            // stamina: a thin bar low in the centre, only while tired
            var bar = Ui.Img("Stamina", _canvas, RoundedSprite, new Color(0, 0, 0, 0.45f), sliced: true);
            Ui.Anchor(bar, new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(360, 8));
            _staminaGroup = bar.gameObject.AddComponent<CanvasGroup>();
            _staminaGroup.alpha = 0f;
            _staminaFill = Ui.Img("Fill", bar, RoundedSprite, new Color(1, 1, 1, 0.85f), sliced: true);
            _staminaFill.anchorMin = Vector2.zero; _staminaFill.anchorMax = Vector2.one;
            _staminaFill.offsetMin = _staminaFill.offsetMax = Vector2.zero;

            // (test builds only: bottom centre, under the stamina bar; top left it sat on the checklist button)
            _status = Ui.Label("Status", _canvas, font, "", 22, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.5f));
            Ui.Anchor((RectTransform)_status.transform, new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(300, 30));
            _status.gameObject.SetActive(_showStatus);

            _settingsData = input != null ? input.Settings : GameSettings.Load();
            _settings = SettingsPanel.Build(this, _canvas, _settingsData);
            _settings.SetActive(false);
            // Android back (audit M3): closes settings; in a case with a way out, opens settings (it holds Leave)
            _backSettings = () => { if (_settings == null || !_settings.activeSelf) return false; CloseSettings(_settingsData); return true; };
            _backPause = () => { if (Leave == null || _settings == null) return false; OpenSettings(); return true; };
            BackStack.Push(_backSettings, 200);
            BackStack.Push(_backPause, 0);
            var home = StickMath.Home(Screen.height, (input != null ? input.Settings.joystickSize : 0.13f) * Screen.height, Screen.safeArea.xMin);
            ShowStick(home, home, false, false, false);
        }

        private void OpenSettings() => _settings.SetActive(true);

        private Func<bool> _backSettings, _backPause;
        private GameSettings _settingsData;

        private void OnDestroy()
        {
            if (_backSettings != null) BackStack.Remove(_backSettings);
            if (_backPause != null) BackStack.Remove(_backPause);
        }

        /// <summary>Closes the settings screen after saving (called by its Done button).</summary>
        public void CloseSettings(GameSettings s)
        {
            if (input != null) input.ApplySettings(s); else s.Save();
            ApplyVisualSettings(s);
            _settings.SetActive(false);
        }

        public void ApplyVisualSettings(GameSettings s)
        {
            if (playerCamera != null) playerCamera.fieldOfView = s.fieldOfView;
            HollowLaws.Game.Presentation.PlayerBrightness.Apply(s.brightness);
            if (_controls != null) _controls.alpha = s.controlsOpacity;
            AudioListener.volume = s.volume;
            HollowLaws.Game.Audio.Voice.VoiceSettings.Apply(s);
        }

        /// <summary>A round glass button with an icon (registered so touches on it never move or look).</summary>
        public RectTransform RoundButton(string name, Transform parent, Vector2 anchor, Vector2 pos, float size, Sprite icon, Action onClick)
        {
            var r = Ui.Img(name, parent, DiscSprite, Glass);
            Ui.Anchor(r, anchor, pos, Vector2.one * size);
            Ui.Img("Ring", r, RingSprite, new Color(1, 1, 1, 0.55f), stretch: true);
            Ui.Img("Icon", r, icon, Line, inset: 0.25f);
            Ui.AddButton(r, onClick);
            _buttons.Add(r);
            if (anchor.x <= 0.01f || anchor.x >= 0.99f)
            {
                _edgeButtons.Add((r, pos, anchor.x));
                r.anchoredPosition = pos + new Vector2(HudLayout.EdgeShift(HudLayout.Current, anchor.x), 0f);
            }
            return r;
        }
    }
}
