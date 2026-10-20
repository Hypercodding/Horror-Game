using System;
using System.Collections.Generic;
using HollowLaws.Game.Maps;
using HollowLaws.Game.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HollowLaws.Game.Office
{
    /// <summary>
    /// The home screen (owner decision 2026-10-13: a 3D Warden's office). The office is the menu: tap the case board to
    /// play, the cabinet for case files, the lamp to switch it. The same choices sit as buttons on the right for anyone
    /// who doesn't explore. Modes: Solo, Night Shift (AI team), Tutorial, and Friends (rooms by code and quick match:
    /// FriendsPanel over NetService; it explains when this build has no online transport yet). Built in code with the
    /// HUD's UI kit; presentation and navigation only.
    ///
    /// Two games share the office (owner audit 2026-10-17: the front belonged to one of them): a switch under the title
    /// picks HOLLOW LAWS or TOMORROW'S FILES, and the title, subtitle, chip, buttons, hint and the board's tap follow it.
    /// In Tomorrow's Files PLAY opens the drawer (BEGIN / CONTINUE). The choice is remembered; coming home from a story
    /// stage selects Tomorrow's Files. The Android back button closes the top screen (BackStack); every screen keeps
    /// clear of a camera cutout (SafeEdges, the HUD's SafeLeft / SafeRight).
    /// </summary>
    public sealed class OfficeMenu : MonoBehaviour, ISettingsHost
    {
        public Camera officeCamera;
        public OfficeCamera views;
        public OfficeIncidents incidents;
        public Font font, fontBold;
        public Sprite icSettings, icBack, icLock, icHeadphones, icClose;
        public AudioSource ui;
        public AudioClip paper, click;
        [Tooltip("The staff locker room next door (the Warden Room screen and the lobby's portraits).")]
        public WardenStage stage;

        public Font UiFont => font;
        public Sprite RoundedSprite { get; private set; }
        public Sprite DiscSprite { get; private set; }
        public Action Leave => null;

        /// <summary>Which screen is up (tests and the self-check read it).</summary>
        public string Current { get; private set; } = "home";

        /// <summary>Which game the front shows.</summary>
        public enum FrontMode { HollowLaws = 0, TomorrowsFiles = 1 }
        public FrontMode Mode { get; private set; } = FrontMode.HollowLaws;
        private const string ModeKey = "office.front_mode";

        private RectTransform _canvas;
        private CanvasGroup _home;
        private GameObject _play, _cases, _settings, _friends, _warden;
        /// <summary>Tomorrow's Files in the office: the drawer, the phone, the paper, coming home (OfficeStory).</summary>
        private OfficeStory _story;
        private readonly List<GameObject> _extra = new List<GameObject>();
        public OfficeStory Story => _story;
        private FriendsPanel _friendsPanel;
        private WardenRoom _wardenRoom;
        /// <summary>The Warden Room screen (tests drive it).</summary>
        public WardenRoom Warden => _wardenRoom;
        private Image _fade;
        private Text _chipName, _chipRole;
        private float _baseFov = 58f;
        private AudioLowPassFilter _muffle;
        private float _muffleTarget = 22000f;
        /// <summary>The Friends screens (tests drive them).</summary>
        public FriendsPanel Friends => _friendsPanel;
        private GameSettings _s;
        private Vector2 _pressAt;
        private bool _going;
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private Text _title, _subtitle, _hint, _phoneLabel;
        private RectTransform _hlButtons, _tfButtons;
        private Image _tabHl, _tabTf;
        private Text _tabHlLabel, _tabTfLabel;
        private readonly SafeEdges _safe = new SafeEdges();
        private Func<bool> _back;

        private static readonly Color Paper = new Color(0.89f, 0.86f, 0.78f);
        private static readonly Color Card = new Color(0.06f, 0.065f, 0.07f, 0.92f);

        private void Awake()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (fontBold == null) fontBold = font;
            DiscSprite = HudSprites.Disc(256, 0f);
            RoundedSprite = HudSprites.RoundedRect(96, 28);
        }

        private void Start()
        {
            _s = GameSettings.Load();
            Mode = PlayerPrefs.GetInt(ModeKey, 0) == 1 ? FrontMode.TomorrowsFiles : FrontMode.HollowLaws;
            Build();
            ApplyVisualSettings(_s);
            // -flowtest: the player's own path, office -> TUTORIAL, so the office-to-map transition is tested too
            // (every other test starts in the map and missed the loader breaking after the office unloads)
            if (HollowLaws.Game.Perf.LaunchOptions.Has("-flowtest")) Invoke(nameof(GoTutorial), 2f);
            // -tomorrowtest: the story mode's own path, office -> drawer -> Tomorrow -> home -> Today -> Deadline -> home
            if (HollowLaws.Game.Perf.LaunchOptions.Has("-tomorrowtest") || HollowLaws.Game.Perf.LaunchOptions.Has("-tomorrowsoak")) HollowLaws.Game.Story.TomorrowTestDriver.Ensure();
            // back from a story stage: what came back (the evidence, or the paper and the voicemail) before anything else
            bool storyHome = _story.OnArrive();
            if (storyHome)
            {
                OfficeReturn.ToLobby = false;                             // its own BACK TO THE LOBBY button takes them there
                SetMode(FrontMode.TomorrowsFiles);                        // and home from here is the story's front
            }
            // -online create | join CODE | quick: straight into a room (two-phone and emulator tests)
            if (HollowLaws.Game.Perf.LaunchOptions.Has("-online")) Invoke(nameof(GoOnline), 1f);
            // back from an online case: straight to the room's lobby (the host starts the next case from there)
            else if (!storyHome && (OfficeReturn.ToLobby || HollowLaws.Game.Online.NetService.Instance?.Driver?.Phase == HollowLaws.Net.NetPhase.Lobby))
            {
                OfficeReturn.ToLobby = false;
                OpenFriends();
                _friendsPanel.ResumeRoom();
            }
        }

        // ---------------------------------------------------------------- taps on the room

        private void Update()
        {
            var p = Pointer.current;
            if (p == null || _going) return;
            if (p.press.wasPressedThisFrame) _pressAt = p.position.ReadValue();
            if (!p.press.wasReleasedThisFrame) return;
            var at = p.position.ReadValue();
            if ((at - _pressAt).magnitude > 30f || Current != "home" || OverUi(at)) return;
            if (officeCamera == null || !Physics.Raycast(officeCamera.ScreenPointToRay(at), out var hit, 20f)) return;
            var spot = hit.collider.GetComponentInParent<OfficeHotspot>();
            if (spot == null) return;
            switch (spot.kind)
            {
                case OfficeHotspot.Kind.Board:
                    if (Mode == FrontMode.TomorrowsFiles) _story.OpenDrawer(); else OpenPlay();
                    break;
                case OfficeHotspot.Kind.Cabinet: _story.OpenCabinet(); break;
                case OfficeHotspot.Kind.Phone: _story.OpenPhone(); break;
                case OfficeHotspot.Kind.Newspaper: _story.OpenPaper(); break;
                case OfficeHotspot.Kind.Lamp:
                    if (incidents != null) incidents.Toggle();
                    Sound(click);
                    break;
            }
        }

        private bool OverUi(Vector2 screen)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            _hits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = screen }, _hits);
            return _hits.Count > 0;
        }

        // ---------------------------------------------------------------- the back button

        private void OnEnable()
        {
            if (_back == null) _back = OnBackKey;
            BackStack.Push(_back, 100);
        }

        private void OnDisable() => BackStack.Remove(_back);

        /// <summary>Android back: close the top screen (a playing call hangs up first; settings save as with Done).
        /// On the front itself it does nothing (false), so the system's default applies.</summary>
        private bool OnBackKey()
        {
            if (_going || _home == null) return false;
            switch (Current)
            {
                case "home": return false;
                case "settings": CloseSettings(_s); return true;
                case "phone": if (_story != null && _story.HangUp()) return true; break;
            }
            Back();
            return true;
        }

        // ---------------------------------------------------------------- the front: which game

        /// <summary>Switch the front between the two games (the switch under the title; tests call it too).</summary>
        public void SetMode(FrontMode mode)
        {
            Mode = mode;
            PlayerPrefs.SetInt(ModeKey, (int)mode);
            PlayerPrefs.Save();
            RefreshFront();
        }

        private void RefreshFront()
        {
            if (_title == null) return;
            bool tf = Mode == FrontMode.TomorrowsFiles;
            _title.text = tf ? UiText.TitleTomorrow : UiText.TitleHollowLaws;
            _subtitle.text = tf ? UiText.SubTomorrow : UiText.SubHollowLaws;
            _hint.text = tf ? UiText.HintTomorrow : UiText.HintHollowLaws;
            _hlButtons.gameObject.SetActive(!tf);
            _tfButtons.gameObject.SetActive(tf);
            var off = new Color(0.04f, 0.045f, 0.05f, 0.72f);
            _tabHl.color = tf ? off : WardenHud.Amber;
            _tabTf.color = tf ? WardenHud.Amber : off;
            _tabHlLabel.color = tf ? Paper : new Color(0.08f, 0.06f, 0.03f);
            _tabTfLabel.color = tf ? new Color(0.08f, 0.06f, 0.03f) : Paper;
            if (_phoneLabel != null) _phoneLabel.text = _story != null && _story.PhoneRinging ? UiText.ThePhoneRinging : UiText.ThePhone;
            RefreshChip();
        }

        /// <summary>What the front shows (tests and captures): mode|title|the buttons.</summary>
        public string FrontText => _title == null ? "" : Mode + "|" + _title.text + "|" + (Mode == FrontMode.TomorrowsFiles
            ? UiText.Play + "|" + (_phoneLabel != null ? _phoneLabel.text : "") + "|" + UiText.WithFriends + "|" + UiText.Settings
            : UiText.Play + "|" + UiText.WardenRoom + "|" + UiText.CaseFiles + "|" + UiText.Settings);

        // ---------------------------------------------------------------- navigation

        public void OpenPlay() => Show("play", _play, views != null ? views.board : null);
        public void OpenCases() => Show("cases", _cases, views != null ? views.cabinet : null);
        public void OpenSettings() => Show("settings", _settings, null);
        public void OpenFriends()
        {
            if (_friendsPanel != null) _friendsPanel.PreferStory = Mode == FrontMode.TomorrowsFiles;
            Show("friends", _friends, views != null ? views.board : null);
        }

        /// <summary>The Warden Room: through a quick fade into the staff locker room next door.</summary>
        public void OpenWardenRoom()
        {
            if (Current == "warden") return;
            Show("warden", _warden, null);
            _wardenRoom.Open();
            StartCoroutine(FadeCut(() =>
            {
                if (stage == null || stage.view == null || views == null) return;
                if (officeCamera != null)
                {
                    _baseFov = officeCamera.fieldOfView;
                    officeCamera.fieldOfView = stage.fieldOfView;
                }
                float aspect = officeCamera != null ? officeCamera.aspect : 16f / 9f;
                views.Cut(stage.view, stage.ViewRotation(aspect));
            }));
        }

        /// <summary>Black for a moment, the change happens in the dark, then the new room fades up (never a glide through walls).</summary>
        private System.Collections.IEnumerator FadeCut(Action inTheDark)
        {
            _fade.raycastTarget = true;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.16f) { _fade.color = new Color(0, 0, 0, t); yield return null; }
            _fade.color = Color.black;
            inTheDark();
            yield return null;
            for (float t = 1; t > 0f; t -= Time.unscaledDeltaTime / 0.4f) { _fade.color = new Color(0, 0, 0, t); yield return null; }
            _fade.color = new Color(0, 0, 0, 0);
            _fade.raycastTarget = false;
        }

        /// <summary>The lobby muffles the office: the storm and the room sound as if from behind a door.</summary>
        public void Muffle(bool on) => _muffleTarget = on ? 1100f : 22000f;

        public void Back()
        {
            Sound(paper);
            if (Current == "friends" && _friendsPanel != null) _friendsPanel.OnBack();
            bool fromWarden = Current == "warden";
            if (fromWarden) _wardenRoom.Close();
            Muffle(false);
            Current = "home";
            RefreshFront();
            _play.SetActive(false);
            _cases.SetActive(false);
            _settings.SetActive(false);
            _friends.SetActive(false);
            _warden.SetActive(false);
            foreach (var g in _extra) g.SetActive(false);
            _home.alpha = 1f;
            _home.blocksRaycasts = true;
            if (fromWarden && isActiveAndEnabled)
                StartCoroutine(FadeCut(() =>
                {
                    if (officeCamera != null) officeCamera.fieldOfView = _baseFov;
                    if (views != null) views.Cut(views.home);
                }));
            else if (views != null) views.Home();
        }

        private void Show(string name, GameObject panel, Transform view)
        {
            Sound(paper);
            Current = name;
            _home.alpha = 0f;
            _home.blocksRaycasts = false;
            _play.SetActive(false);
            _cases.SetActive(false);
            _settings.SetActive(false);
            _friends.SetActive(false);
            _warden.SetActive(false);
            foreach (var g in _extra) g.SetActive(false);
            panel.SetActive(true);
            _safe.Refresh((RectTransform)panel.transform);
            if (view != null && views != null) views.Show(view);
        }

        /// <summary>A screen built by another office part (OfficeStory): the menu's panel look, hidden by BACK like the rest.</summary>
        public RectTransform MakePanel(string name, string heading, string sub)
        {
            var p = Panel(name, heading, sub);
            _extra.Add(p.gameObject);
            p.gameObject.SetActive(false);
            return p;
        }

        /// <summary>Show one of those screens (and move the eyes to a view).</summary>
        public void ShowPanel(string name, GameObject panel, Transform view) => Show(name, panel, view);

        private void GoOnline()
        {
            OpenFriends();
            _friendsPanel.RunLaunchFlags();
        }

        /// <summary>Solo: into the ward alone.</summary>
        public void GoSolo() => Go(0);

        /// <summary>With the night shift: three AI wardens come in with you.</summary>
        public void GoTeam() => Go(3);

        /// <summary>The tutorial: one Law, step by step, the Matron asleep until the lesson needs her.</summary>
        public void GoTutorial() => Go(0, GameMode.Tutorial);

        private void Go(int teammates, GameMode mode = GameMode.Solo)
        {
            if (_going) return;
            _going = true;
            Sound(paper);
            GameSession.Mode = mode;
            GameSession.Teammates = teammates;
            SceneFlow.Go(MapKeys.Playable, "Saltmarsh Sanatorium  ·  ward wing  ·  2 a.m.");
        }

        private void LateUpdate()
        {
            _safe.Tick();                                                 // a cutout moved (the phone turned round)
            if (_muffle == null) return;
            float cut = Mathf.Lerp(_muffle.cutoffFrequency, _muffleTarget, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 3f));
            if (Mathf.Abs(cut - _muffle.cutoffFrequency) > 1f) _muffle.cutoffFrequency = cut;
            bool want = _muffleTarget < 20000f || cut < 20000f;
            if (_muffle.enabled != want) _muffle.enabled = want;
        }

        public void Sound(AudioClip c)
        {
            if (ui != null && c != null) ui.PlayOneShot(c, 1f);
        }

        // ---------------------------------------------------------------- settings host

        public void ApplyVisualSettings(GameSettings s)
        {
            HollowLaws.Game.Presentation.PlayerBrightness.Apply(s.brightness);
            AudioListener.volume = s.volume;
            HollowLaws.Game.Audio.Voice.VoiceSettings.Apply(s);
        }

        public void CloseSettings(GameSettings s)
        {
            s.Save();
            ApplyVisualSettings(s);
            Back();
        }

        // ---------------------------------------------------------------- building

        private void Build()
        {
            var go = new GameObject("OfficeUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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

            BuildHome();
            _play = BuildPlay();
            _cases = BuildCases();
            _settings = SettingsPanel.Build(this, _canvas, _s);
            _safe.Add((RectTransform)_settings.transform);
            var friends = Panel("Friends", "With friends", "UP TO FIVE WARDENS  ·  ROOM CODE OR QUICK MATCH");
            _friendsPanel = FriendsPanel.Attach(this, friends);
            _friends = friends.gameObject;
            _friends.SetActive(false);
            if (stage == null) stage = WardenStage.Find();
            var warden = Panel("Warden", "Warden Room", "STAFF LOCKERS  ·  THE NIGHT ROTA", 0f);
            _wardenRoom = WardenRoom.Attach(this, warden, stage);
            _warden = warden.gameObject;
            _warden.SetActive(false);
            _story = OfficeStory.Attach(this);
            var fade = Ui.Img("Fade", _canvas, null, new Color(0, 0, 0, 0), stretch: true);
            _fade = fade.GetComponent<Image>();
            if (officeCamera != null)
            {
                _muffle = officeCamera.GetComponent<AudioLowPassFilter>();
                if (_muffle == null) _muffle = officeCamera.gameObject.AddComponent<AudioLowPassFilter>();
                _muffle.cutoffFrequency = 22000f;
                _muffle.lowpassResonanceQ = 1f;
                _muffle.enabled = false;
            }
            _play.SetActive(false);
            _cases.SetActive(false);
            _settings.SetActive(false);
            RefreshFront();
        }

        private void BuildHome()
        {
            var root = new GameObject("Home", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            root.SetParent(_canvas, false);
            Ui.Stretch(root);
            _home = root.GetComponent<CanvasGroup>();

            _title = Ui.Label("Title", root, fontBold, UiText.TitleHollowLaws, 104, TextAnchor.MiddleLeft, Paper);
            Ui.Anchor((RectTransform)_title.transform, new Vector2(0, 1), new Vector2(520, -110), new Vector2(960, 120));
            _title.horizontalOverflow = HorizontalWrapMode.Wrap;            // TOMORROW'S FILES is longer: shrink, never spill
            _title.verticalOverflow = VerticalWrapMode.Truncate;
            _title.resizeTextForBestFit = true; _title.resizeTextMinSize = 64; _title.resizeTextMaxSize = 104;
            _subtitle = Ui.Label("Subtitle", root, font, UiText.SubHollowLaws, 28, TextAnchor.MiddleLeft, WardenHud.Amber);
            Ui.Anchor((RectTransform)_subtitle.transform, new Vector2(0, 1), new Vector2(520, -186), new Vector2(960, 40));
            // a soft drop shadow keeps the title readable over the room without a box behind it
            foreach (var t in new[] { _title, _subtitle }) t.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3, -3);

            // the switch: which game the office is for tonight
            _tabHl = Tab(root, UiText.ModeHollowLaws, new Vector2(40 + 170, -262), 340, () => { Sound(click); SetMode(FrontMode.HollowLaws); }, out _tabHlLabel);
            _tabTf = Tab(root, UiText.ModeTomorrow, new Vector2(40 + 340 + 14 + 190, -262), 380, () => { Sound(click); SetMode(FrontMode.TomorrowsFiles); }, out _tabTfLabel);

            float y = 190;
            _hlButtons = Group(root, "HollowLawsButtons");
            Big(_hlButtons, UiText.Play, true, new Vector2(-300, y), OpenPlay);
            Big(_hlButtons, UiText.WardenRoom, false, new Vector2(-300, y - 130), OpenWardenRoom);
            Big(_hlButtons, UiText.CaseFiles, false, new Vector2(-300, y - 260), OpenCases);
            Big(_hlButtons, UiText.Settings, false, new Vector2(-300, y - 390), OpenSettings);
            _tfButtons = Group(root, "TomorrowsFilesButtons");
            Big(_tfButtons, UiText.Play, true, new Vector2(-300, y), () => _story.OpenDrawer());   // BEGIN / CONTINUE are in the drawer
            _phoneLabel = Big(_tfButtons, UiText.ThePhone, false, new Vector2(-300, y - 130), () => _story.OpenPhone());
            Big(_tfButtons, UiText.WithFriends, false, new Vector2(-300, y - 260), OpenFriends);
            Big(_tfButtons, UiText.Settings, false, new Vector2(-300, y - 390), OpenSettings);

            // who you are tonight, top right: tap it to change
            var chip = Ui.Img("Profile", root, RoundedSprite, new Color(0.03f, 0.035f, 0.04f, 0.72f), sliced: true);
            Ui.Anchor(chip, new Vector2(1, 1), new Vector2(-300, -96), new Vector2(460, 100));
            var bar = Ui.Img("Bar", chip, null, WardenHud.Amber);
            bar.anchorMin = new Vector2(0, 0.18f); bar.anchorMax = new Vector2(0, 0.82f);
            bar.offsetMin = new Vector2(18, 0); bar.offsetMax = new Vector2(22, 0);
            _chipName = Ui.Label("Name", chip, fontBold, "", 36, TextAnchor.LowerLeft, Paper);
            var nrt = (RectTransform)_chipName.transform;
            nrt.anchorMin = new Vector2(0, 0.45f); nrt.anchorMax = new Vector2(1, 1);
            nrt.offsetMin = new Vector2(40, 0); nrt.offsetMax = new Vector2(-16, -10);
            _chipRole = Ui.Label("Role", chip, font, "", 22, TextAnchor.UpperLeft, WardenHud.Amber);
            var rrt = (RectTransform)_chipRole.transform;
            rrt.anchorMin = new Vector2(0, 0); rrt.anchorMax = new Vector2(1, 0.45f);
            rrt.offsetMin = new Vector2(40, 10); rrt.offsetMax = new Vector2(-16, 0);
            Ui.AddButton(chip, OpenWardenRoom);
            RefreshChip();

            // the headphones icon and the hint side by side (the hint used to start under the icon)
            var hp = Ui.Img("Headphones", root, icHeadphones, new Color(1, 1, 1, 0.55f));
            Ui.Anchor(hp, new Vector2(0, 0), new Vector2(80, 70), new Vector2(44, 44));
            _hint = Ui.Label("Hint", root, font, UiText.HintHollowLaws, 24, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.5f));
            Ui.Anchor((RectTransform)_hint.transform, new Vector2(0, 0), new Vector2(124 + 530, 70), new Vector2(1060, 40));
            DevHarrowEntry(root);
            _safe.Add(root);
        }

        private static RectTransform Group(RectTransform parent, string name)
        {
            var g = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            g.SetParent(parent, false);
            Ui.Stretch(g);                                               // no graphic: SafeEdges insets it off a cutout
            return g;
        }

        private Image Tab(RectTransform parent, string text, Vector2 pos, float w, Action onClick, out Text label)
        {
            var b = Ui.Img("Mode_" + text, parent, RoundedSprite, new Color(0.04f, 0.045f, 0.05f, 0.72f), sliced: true);
            Ui.Anchor(b, new Vector2(0, 1), pos, new Vector2(w, 64));
            label = Ui.Label("Label", b, fontBold, text, 28, TextAnchor.MiddleCenter, Paper);
            Ui.Stretch((RectTransform)label.transform);
            Ui.AddButton(b, onClick);
            return b.GetComponent<Image>();
        }

        /// <summary>Development builds (and the editor) that carry the Harrow Court greybox (Tomorrow's Files P2): two
        /// small links bottom right that walk straight into it (tomorrow / today). Release builds compile them out.</summary>
        private void DevHarrowEntry(RectTransform root)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!Debug.isDebugBuild) return;
            bool has = false;
            foreach (var loc in UnityEngine.AddressableAssets.Addressables.ResourceLocators)
                if (loc.Locate(MapKeys.HarrowTomorrow, null, out _)) { has = true; break; }
            if (!has) return;
            int i = 0;
            foreach (var state in new[] { "tomorrow", "today" })
            {
                var b = Ui.Img("DevHarrow_" + state, root, RoundedSprite, new Color(0.04f, 0.045f, 0.05f, 0.72f), sliced: true);
                Ui.Anchor(b, new Vector2(1, 0), new Vector2(-190, 70 + 70 * i++), new Vector2(320, 56));
                var l = Ui.Label("Label", b, font, string.Format(UiText.DevHarrow, state.ToUpperInvariant()), 24, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));
                Ui.Stretch((RectTransform)l.transform);
                string s = state;
                Ui.AddButton(b, () =>
                {
                    if (_going) return;
                    _going = true;
                    Sound(paper);
                    SceneFlow.Go(MapKeys.Harrow(s), s == "today" ? "Harrow Court  ·  Thursday  ·  15:00" : "Harrow Court  ·  Thursday  ·  23:52");
                });
            }
#endif
        }

        private Text Big(RectTransform parent, string text, bool primary, Vector2 pos, Action onClick)
        {
            var b = Ui.Img(text, parent, RoundedSprite, primary ? WardenHud.Amber : new Color(0.04f, 0.045f, 0.05f, 0.72f), sliced: true);
            Ui.Anchor(b, new Vector2(1, 0.5f), pos, new Vector2(460, 104));
            var l = Ui.Label("Label", b, fontBold, text, 42, TextAnchor.MiddleCenter, primary ? new Color(0.08f, 0.06f, 0.03f) : Paper);
            Ui.Stretch((RectTransform)l.transform);
            l.horizontalOverflow = HorizontalWrapMode.Wrap;                 // "THE PHONE · RINGING" fits the button
            l.resizeTextForBestFit = true; l.resizeTextMinSize = 28; l.resizeTextMaxSize = 42;
            Ui.AddButton(b, onClick);
            return l;
        }

        /// <summary>The home screen's "on shift" chip: your name and which Warden you are.</summary>
        private void RefreshChip()
        {
            if (_chipName == null) return;
            var p = PlayerProfile.Load();
            _chipName.text = p.name.ToUpperInvariant();
            string story = Mode == FrontMode.TomorrowsFiles && _story != null ? _story.ChipLine() : "";
            _chipRole.text = story.Length > 0 ? story : string.Format(UiText.ChipOnShift, HollowLaws.Net.WardenLooks.Titles[p.character]);
        }

        private RectTransform Panel(string name, string heading, string sub, float shadeAlpha = 0.5f)
        {
            var shade = Ui.Img(name, _canvas, null, new Color(0, 0, 0, shadeAlpha), stretch: true);
            shade.GetComponent<Image>().raycastTarget = true;
            var back = Ui.Img("Back", shade, DiscSprite, WardenHud.Glass);
            Ui.Anchor(back, new Vector2(0, 1), new Vector2(90, -90), new Vector2(96, 96));
            Ui.Img("Icon", back, icBack, WardenHud.Line, inset: 0.26f);
            Ui.AddButton(back, Back);
            var h = Ui.Label("Heading", shade, fontBold, heading, 64, TextAnchor.MiddleLeft, Paper);
            Ui.Anchor((RectTransform)h.transform, new Vector2(0, 1), new Vector2(620, -90), new Vector2(900, 80));
            var s = Ui.Label("Sub", shade, font, sub, 28, TextAnchor.MiddleLeft, WardenHud.Amber);
            Ui.Anchor((RectTransform)s.transform, new Vector2(0, 1), new Vector2(620, -150), new Vector2(900, 40));
            _safe.Add(shade);                                            // the back arrow and heading move off a cutout
            return shade;
        }

        private GameObject BuildPlay()
        {
            var p = Panel("Play", "How do you go in?", "CASE 01  ·  SALTMARSH SANATORIUM  ·  THE MATRON");
            ModeCard(p, 0, "SOLO", "You go in alone.\nIf she takes you, you wake\nat the door. Twice.", null, GoSolo);
            ModeCard(p, 1, "NIGHT SHIFT", "Three wardens go in\nwith you (AI). They search,\ntalk and pull you up.", null, GoTeam);
            ModeCard(p, 2, "TUTORIAL", "Learn how Laws work:\none Law, step by step,\nwhile she sleeps.", null, GoTutorial);
            ModeCard(p, 3, "FRIENDS", "Up to five of you,\nwith a room code or\nquick match.", null, OpenFriends, "ONLINE");
            return p.gameObject;
        }

        private void ModeCard(RectTransform parent, int i, string name, string body, string locked, Action go, string goLabel = "GO IN")
        {
            const float w = 400, gap = 30;
            float x = (i - 1.5f) * (w + gap);
            var c = Ui.Img(name, parent, RoundedSprite, Card, sliced: true);
            Ui.Anchor(c, new Vector2(0.5f, 0.45f), new Vector2(x, 0), new Vector2(w, 520));
            var t = Ui.Label("Name", c, fontBold, name, 46, TextAnchor.UpperLeft, locked == null ? Paper : new Color(1, 1, 1, 0.45f));
            Ui.Anchor((RectTransform)t.transform, new Vector2(0, 1), new Vector2(200, -70), new Vector2(340, 60));
            var b = Ui.Label("Body", c, font, body, 28, TextAnchor.UpperLeft, new Color(1, 1, 1, locked == null ? 0.8f : 0.4f));
            Ui.Anchor((RectTransform)b.transform, new Vector2(0, 1), new Vector2(200, -170), new Vector2(340, 120));
            b.lineSpacing = 1.15f;
            if (locked == null)
            {
                var btn = Ui.Img("Go", c, RoundedSprite, WardenHud.Amber, sliced: true);
                Ui.Anchor(btn, new Vector2(0.5f, 0), new Vector2(0, 80), new Vector2(w - 60, 96));
                var l = Ui.Label("Label", btn, fontBold, goLabel, 40, TextAnchor.MiddleCenter, new Color(0.08f, 0.06f, 0.03f));
                Ui.Stretch((RectTransform)l.transform);
                Ui.AddButton(btn, go);
                Ui.AddButton(c, go);
            }
            else
            {
                var lk = Ui.Img("Lock", c, icLock, new Color(1, 1, 1, 0.4f));
                Ui.Anchor(lk, new Vector2(0, 0), new Vector2(58, 80), new Vector2(36, 36));
                var l = Ui.Label("Locked", c, fontBold, locked, 24, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.45f));
                Ui.Anchor((RectTransform)l.transform, new Vector2(0, 0), new Vector2(230, 80), new Vector2(300, 40));
            }
        }

        private GameObject BuildCases()
        {
            var p = Panel("Cases", "Case files", "EVERY ENTITY OBEYS ITS LAWS. FIND THEM.");
            CaseRow(p, 0, "CASE 01", "Saltmarsh Sanatorium", "Ward wing, 1979. Night staff stopped answering the phone. Something still does the rounds.", true);
            CaseRow(p, 1, "CASE 02", "Sealed", "Close case 01 first.", false);
            CaseRow(p, 2, "CASE 03", "Sealed", "", false);
            return p.gameObject;
        }

        private void CaseRow(RectTransform parent, int i, string number, string title, string body, bool open)
        {
            var c = Ui.Img(number, parent, RoundedSprite, open ? new Color(0.86f, 0.82f, 0.72f, 0.96f) : Card, sliced: true);
            Ui.Anchor(c, new Vector2(0.5f, 0.5f), new Vector2(0, 150 - i * 190), new Vector2(1300, 160));
            var ink = open ? new Color(0.1f, 0.08f, 0.06f) : new Color(1, 1, 1, 0.4f);
            var n = Ui.Label("Number", c, fontBold, number, 30, TextAnchor.MiddleLeft, open ? new Color(0.62f, 0.12f, 0.1f) : ink);
            Ui.Anchor((RectTransform)n.transform, new Vector2(0, 1), new Vector2(150, -40), new Vector2(240, 40));
            var t = Ui.Label("Title", c, fontBold, title, 44, TextAnchor.MiddleLeft, ink);
            Ui.Anchor((RectTransform)t.transform, new Vector2(0, 1), new Vector2(560, -40), new Vector2(760, 56));
            var b = Ui.Label("Body", c, font, body, 26, TextAnchor.UpperLeft, ink);
            Ui.Anchor((RectTransform)b.transform, new Vector2(0, 1), new Vector2(560, -100), new Vector2(760, 60));
            b.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (open)
            {
                var btn = Ui.Img("Open", c, RoundedSprite, new Color(0.1f, 0.08f, 0.06f), sliced: true);
                Ui.Anchor(btn, new Vector2(1, 0.5f), new Vector2(-160, 0), new Vector2(240, 90));
                var l = Ui.Label("Label", btn, fontBold, "OPEN", 36, TextAnchor.MiddleCenter, Paper);
                Ui.Stretch((RectTransform)l.transform);
                Ui.AddButton(btn, OpenPlay);
            }
            else
            {
                var lk = Ui.Img("Lock", c, icLock, new Color(1, 1, 1, 0.4f));
                Ui.Anchor(lk, new Vector2(1, 0.5f), new Vector2(-100, 0), new Vector2(48, 48));
            }
        }
    }
}
