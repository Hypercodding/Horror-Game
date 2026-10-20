using System;
using System.Collections.Generic;
using HollowLaws.Game.Online;
using HollowLaws.Game.Player;
using HollowLaws.Net;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Office
{
    /// <summary>
    /// The office's FRIENDS screens (research/12 §4 rules 1, 4, 5), built in code like the rest of the office, all on one
    /// backdrop (the office blurred and darkened under a stuttering bulb, the storm muffled): three ways in (create a room,
    /// join with a code, quick match), a join screen that checks the code as you type and explains every failure with a
    /// one-tap "create instead" where it helps, a waiting screen, and the lobby (owner: "LOBBY IS SUPER BORING"): the room
    /// code big with SHARE, a row of five seat cards (each Warden's portrait from the locker room, name, HOST / YOU, a
    /// ready lamp, ping; empty seats show the AI Warden who will fill in as a silhouette), READY for guests, START for the
    /// host. Presentation only: <see cref="NetService"/> and NetMatchDriver do the work.
    /// </summary>
    public sealed class FriendsPanel : MonoBehaviour
    {
        private static readonly Color Paper = new Color(0.89f, 0.86f, 0.78f);
        private static readonly Color Ink = new Color(0.08f, 0.06f, 0.03f);
        private static readonly Color Dim = new Color(1, 1, 1, 0.55f);
        private static readonly Color CardColor = new Color(0.045f, 0.05f, 0.055f, 0.9f);
        private const int Seats = 5;

        private OfficeMenu _menu;
        private LobbyBackdrop _backdrop;
        private Text _heading, _sub;
        private RectTransform _home, _join, _busy, _lobby;
        private Text _homeStatus, _joinError, _busyText, _code, _region, _lobbyStatus, _devHint, _primaryLabel, _aiNote;
        private InputField _input;
        private RectTransform _joinButton, _createInstead, _primary, _share, _spinner, _aiSwitch;
        private Text _aiSwitchLabel, _modeLabel;
        private RectTransform _modeSwitch;
        private HollowLaws.Net.RoomMode _lastMode;
        private bool _modeShownOnce;
        private Image _aiSwitchLamp;
        private readonly SeatCard[] _cards = new SeatCard[Seats];
        private readonly List<int> _humanBodies = new List<int>();
        private readonly List<TeamLooks.Bot> _bots = new List<TeamLooks.Bot>();
        private string _from = "home";
        private float _nextRefresh;
        private int _lastCountdown = -1, _lastAi = -1;
        private bool _lastAllReady, _lastMaster;

        /// <summary>home, join, busy or lobby (tests read it).</summary>
        public string View { get; private set; } = "home";
        /// <summary>The message under the buttons (tests read it).</summary>
        public string Status => View == "join" ? _joinError.text : View == "lobby" ? _lobbyStatus.text : _homeStatus.text;
        /// <summary>The lobby's seat cards (tests read them).</summary>
        public IReadOnlyList<SeatCard> Cards => _cards;
        public LobbyBackdrop Backdrop => _backdrop;

        public static FriendsPanel Attach(OfficeMenu menu, RectTransform panel)
        {
            var f = panel.gameObject.AddComponent<FriendsPanel>();
            f._menu = menu;
            f.Build(panel);
            return f;
        }

        private void OnEnable()
        {
            if (_backdrop == null) return;
            _backdrop.Open(_menu.officeCamera);
            _menu.Muffle(true);
        }

        private void OnDisable()
        {
            if (_backdrop != null) _backdrop.Close();
            if (_menu != null && _menu.stage != null) _menu.stage.ReleasePortraits();
        }

        // ---------------------------------------------------------------- building

        private void Build(RectTransform panel)
        {
            var buzz = _menu.incidents != null ? _menu.incidents.buzzClip : null;
            _backdrop = LobbyBackdrop.Build(panel, _menu.ui, buzz);
            var h = panel.Find("Heading");
            var s = panel.Find("Sub");
            _heading = h != null ? h.GetComponent<Text>() : null;
            _sub = s != null ? s.GetComponent<Text>() : null;

            // ---- three ways in
            _home = View_(panel, "Home");
            WayIn(_home, -1, "CREATE ROOM", "Open a room and send\nthe code to your crew.", true, Create);
            WayIn(_home, 0, "JOIN WITH CODE", "A friend sent you a code?\nType it in.", false, () => Show("join"));
            WayIn(_home, 1, "QUICK MATCH", "Wardens near you. AI fills\nthe empty places.", false, QuickMatch);
            _homeStatus = Label(_home, "", 30, new Vector2(0, -300), new Vector2(1300, 120), WardenHud.Amber);

            // ---- join with a code
            _join = View_(panel, "Join");
            var jcard = Ui.Img("Card", _join, _menu.RoundedSprite, CardColor, sliced: true);
            Ui.Anchor(jcard, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(980, 560));
            Label(jcard, "ROOM CODE", 24, new Vector2(0, 220), new Vector2(800, 34), WardenHud.Amber).font = _menu.fontBold;
            var box = Ui.Img("Code", jcard, _menu.RoundedSprite, new Color(0, 0, 0, 0.7f), sliced: true);
            Ui.Anchor(box, new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(760, 130));
            box.GetComponent<Image>().raycastTarget = true;
            var edge = Ui.Img("Edge", box, null, new Color(WardenHud.Amber.r, WardenHud.Amber.g, WardenHud.Amber.b, 0.85f));
            edge.anchorMin = new Vector2(0, 0); edge.anchorMax = new Vector2(1, 0);
            edge.offsetMin = new Vector2(20, 0); edge.offsetMax = new Vector2(-20, 3);
            var text = Ui.Label("Text", box, _menu.fontBold, "", 70, TextAnchor.MiddleCenter, Paper);
            Ui.Stretch((RectTransform)text.transform);
            text.supportRichText = false;
            var hint = Ui.Label("Placeholder", box, _menu.font, "EU-K7Q9F", 70, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.18f));
            Ui.Stretch((RectTransform)hint.transform);
            _input = box.gameObject.AddComponent<InputField>();
            _input.textComponent = text;
            _input.placeholder = hint;
            _input.characterLimit = 40;
            _input.lineType = InputField.LineType.SingleLine;
            _input.caretColor = WardenHud.Amber;
            _input.onValidateInput += (str, i, c) => char.ToUpperInvariant(c);
            _input.onValueChanged.AddListener(_ => Validate(false));
            _input.onEndEdit.AddListener(_ => Validate(true));
            _joinError = Label(jcard, "", 28, new Vector2(0, 10), new Vector2(880, 70), WardenHud.Amber);
            _joinButton = Button(jcard, "JOIN", true, new Vector2(0, -100), new Vector2(460, 104), Join).rect;
            _createInstead = Button(jcard, "CREATE A ROOM INSTEAD", false, new Vector2(0, -215), new Vector2(620, 90), Create).rect;
            _createInstead.gameObject.SetActive(false);

            // ---- waiting
            _busy = View_(panel, "Busy");
            _spinner = Ui.Img("Spinner", _busy, HudSprites.Disc(128, 0.06f), WardenHud.Amber);
            Ui.Anchor(_spinner, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(110, 110));
            var sImg = _spinner.GetComponent<Image>();
            sImg.type = Image.Type.Filled; sImg.fillMethod = Image.FillMethod.Radial360; sImg.fillAmount = 0.28f;
            _busyText = Label(_busy, "", 44, new Vector2(0, 30), new Vector2(1300, 80), Paper);
            Button(_busy, "CANCEL", false, new Vector2(0, -110), new Vector2(360, 96), Cancel);

            // ---- the lobby
            _lobby = View_(panel, "Lobby");
            var codeBlock = new GameObject("RoomCode", typeof(RectTransform)).GetComponent<RectTransform>();
            codeBlock.SetParent(_lobby, false);
            Ui.Anchor(codeBlock, new Vector2(1, 1), new Vector2(-420, -120), new Vector2(720, 170));
            var codeLabel = Ui.Label("Label", codeBlock, _menu.fontBold, "ROOM CODE", 22, TextAnchor.UpperLeft, WardenHud.Amber);
            Ui.Anchor((RectTransform)codeLabel.transform, new Vector2(0, 1), new Vector2(150, -20), new Vector2(300, 30));
            _code = Ui.Label("Code", codeBlock, _menu.fontBold, "", 84, TextAnchor.MiddleLeft, Paper);
            Ui.Anchor((RectTransform)_code.transform, new Vector2(0, 0.5f), new Vector2(230, -6), new Vector2(460, 100));
            _code.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -3);
            _region = Ui.Label("Region", codeBlock, _menu.font, "", 22, TextAnchor.LowerLeft, Dim);
            Ui.Anchor((RectTransform)_region.transform, new Vector2(0, 0), new Vector2(230, 18), new Vector2(460, 30));
            _share = Button(codeBlock, "SHARE", false, new Vector2(210, -6), new Vector2(220, 90), Share).rect;
            _share.anchorMin = _share.anchorMax = new Vector2(0.5f, 0.5f);

            var row = new GameObject("Seats", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(_lobby, false);
            Ui.Anchor(row, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(Seats * SeatCard.Width + (Seats - 1) * 26f, SeatCard.Height));
            for (int i = 0; i < Seats; i++)
            {
                _cards[i] = new SeatCard(row, i, _menu, () => ChangeMyLook());
                _cards[i].Root.anchoredPosition = new Vector2((i - (Seats - 1) * 0.5f) * (SeatCard.Width + 26f), 0f);
            }

            _lobbyStatus = Label(_lobby, "", 30, new Vector2(0, -325), new Vector2(1500, 50), Paper);
            _aiNote = Label(_lobby, "", 24, new Vector2(0, -365), new Vector2(1500, 36), Dim);
            Button(_lobby, "LEAVE", false, new Vector2(-260, -440), new Vector2(300, 96), Leave);
            // the host's switch: AI Wardens in the empty seats (owner 2026-10-15: friends rooms start without; guests see it)
            var ai = Button(_lobby, "AI WARDENS: OFF", false, new Vector2(-660, -440), new Vector2(440, 96), ToggleAiFill);
            _aiSwitch = ai.rect;
            _aiSwitchLabel = ai.label;
            _aiSwitchLabel.fontSize = 30;
            ((RectTransform)_aiSwitchLabel.transform).offsetMin = new Vector2(56, 0);
            _aiSwitchLamp = Ui.Img("Lamp", _aiSwitch, HudSprites.Disc(64, 0f), new Color(1, 1, 1, 0.25f)).GetComponent<Image>();
            Ui.Anchor((RectTransform)_aiSwitchLamp.transform, new Vector2(0, 0.5f), new Vector2(44, 0), new Vector2(22, 22));
            // the host's mode switch (protocol 4): Hollow Laws, or Tomorrow's Files case N (Tomorrow / Today); guests see it
            var mode = Button(_lobby, "HOLLOW LAWS", false, new Vector2(-480, 345), new Vector2(760, 70), CycleMode);
            _modeSwitch = mode.rect;
            _modeLabel = mode.label;
            _modeLabel.fontSize = 26;
            var primary = Button(_lobby, "READY", true, new Vector2(150, -440), new Vector2(460, 104), Primary);
            _primary = primary.rect;
            _primaryLabel = primary.label;

            Button(_lobby, "HOW TO PLAY", false, new Vector2(640, -440), new Vector2(320, 96), () => ShowHowTo(0));
            BuildModal(panel);

            _devHint = Ui.Label("DevRooms", panel, _menu.font, "", 20, TextAnchor.LowerLeft, new Color(1, 1, 1, 0.4f));
            Ui.Anchor((RectTransform)_devHint.transform, new Vector2(0, 0), new Vector2(560, 110), new Vector2(1000, 180));
            Show("home");
        }

        private RectTransform View_(RectTransform parent, string name)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            Ui.Stretch(r);
            return r;
        }

        /// <summary>One way in: a card like the PLAY screen's mode cards.</summary>
        private void WayIn(RectTransform parent, int i, string title, string body, bool primary, Action go)
        {
            const float w = 440, gap = 34;
            var c = Ui.Img(title, parent, _menu.RoundedSprite, CardColor, sliced: true);
            Ui.Anchor(c, new Vector2(0.5f, 0.5f), new Vector2(i * (w + gap), 20), new Vector2(w, 400));
            var bar = Ui.Img("Bar", c, null, primary ? WardenHud.Amber : new Color(1, 1, 1, 0.12f));
            bar.anchorMin = new Vector2(0, 1); bar.anchorMax = new Vector2(1, 1);
            bar.offsetMin = new Vector2(30, -6); bar.offsetMax = new Vector2(-30, -2);
            var t = Ui.Label("Title", c, _menu.fontBold, title, 42, TextAnchor.UpperLeft, Paper);
            Ui.Anchor((RectTransform)t.transform, new Vector2(0, 1), new Vector2(220, -70), new Vector2(380, 56));
            var b = Ui.Label("Body", c, _menu.font, body, 28, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.75f));
            Ui.Anchor((RectTransform)b.transform, new Vector2(0, 1), new Vector2(220, -150), new Vector2(380, 100));
            b.lineSpacing = 1.12f;
            var btn = Ui.Img("Go", c, _menu.RoundedSprite, primary ? WardenHud.Amber : new Color(0.02f, 0.022f, 0.026f, 0.9f), sliced: true);
            Ui.Anchor(btn, new Vector2(0.5f, 0), new Vector2(0, 74), new Vector2(w - 60, 92));
            if (!primary) Ui.Stretch(Ui.Img("Ring", btn, HudSprites.RoundedOutline(96, 28, 2.5f), new Color(1, 1, 1, 0.22f), sliced: true));
            var l = Ui.Label("Label", btn, _menu.fontBold, primary ? "OPEN A ROOM" : i == 0 ? "ENTER CODE" : "FIND WARDENS", 36, TextAnchor.MiddleCenter, primary ? Ink : Paper);
            Ui.Stretch((RectTransform)l.transform);
            Ui.AddButton(btn, go);
            Ui.AddButton(c, go);
        }

        private Text Label(RectTransform parent, string text, int size, Vector2 pos, Vector2 box, Color color)
        {
            var l = Ui.Label("Label", parent, _menu.font, text, size, TextAnchor.MiddleCenter, color);
            Ui.Anchor((RectTransform)l.transform, new Vector2(0.5f, 0.5f), pos, box);
            l.horizontalOverflow = HorizontalWrapMode.Wrap;
            return l;
        }

        private (RectTransform rect, Text label) Button(RectTransform parent, string text, bool primary, Vector2 pos, Vector2 size, Action onClick)
        {
            var b = Ui.Img(text, parent, _menu.RoundedSprite, primary ? WardenHud.Amber : new Color(0.04f, 0.045f, 0.05f, 0.9f), sliced: true);
            Ui.Anchor(b, new Vector2(0.5f, 0.5f), pos, size);
            if (!primary)
            {
                var ring = Ui.Img("Ring", b, HudSprites.RoundedOutline(96, 28, 2.5f), new Color(1, 1, 1, 0.22f), sliced: true);
                Ui.Stretch(ring);
            }
            var l = Ui.Label("Label", b, _menu.fontBold, text, 38, TextAnchor.MiddleCenter, primary ? Ink : Paper);
            Ui.Stretch((RectTransform)l.transform);
            Ui.AddButton(b, onClick);
            return (b, l);
        }

        private static void Enable(RectTransform button, bool on)
        {
            var b = button.GetComponent<UnityEngine.UI.Button>();
            if (b != null) b.interactable = on;
            if (!button.TryGetComponent<CanvasGroup>(out var g)) g = button.gameObject.AddComponent<CanvasGroup>();   // not ??: Unity's fake null
            g.alpha = on ? 1f : 0.4f;
        }

        private void Show(string view)
        {
            if (view != "lobby" && _modal != null) CloseCard();
            if (View != "busy" && view == "busy") _from = View;
            View = view;
            _home.gameObject.SetActive(view == "home");
            _join.gameObject.SetActive(view == "join");
            _busy.gameObject.SetActive(view == "busy");
            _lobby.gameObject.SetActive(view == "lobby");
            if (view == "home" && !NetService.OnlineAvailable)
                _homeStatus.text = JoinFailureText.Message(JoinFailure.OnlineUnavailable);
            if (view == "join") { _createInstead.gameObject.SetActive(false); Validate(false); }
            if (_heading != null)
            {
                _heading.text = view == "lobby" ? "The night crew" : view == "join" ? "Join a room" : "With friends";
                _sub.text = view == "lobby" ? "WAITING ROOM  ·  UP TO FIVE WARDENS" : "UP TO FIVE WARDENS  ·  ROOM CODE OR QUICK MATCH";
            }
            if (view != "lobby" && _menu.stage != null) _menu.stage.ReleasePortraits();
            _lastCountdown = -2; _lastAi = -1;
            RefreshDevHint();
        }

        private void RefreshDevHint()
        {
            var svc = NetService.Instance;
            if (svc == null || svc.Rig == null || View == "lobby") { _devHint.text = ""; return; }
            var sb = new System.Text.StringBuilder("LOOPBACK (dev): codes to try\n");
            foreach (var (label, code) in svc.DevRooms) sb.Append(code).Append("   ").Append(label).Append('\n');
            _devHint.text = sb.ToString();
        }

        // ---------------------------------------------------------------- actions

        private NetService Service() => NetService.Ensure();

        public void Create()
        {
            if (!Available()) return;
            Service().Create();
            Busy("Opening a room…");
        }

        public void QuickMatch()
        {
            if (!Available()) return;
            Service().StartQuickPlay();
            Busy("Looking for Wardens near you…");
        }

        /// <summary>Type a code (tests and the paste path).</summary>
        public void TypeCode(string code) => _input.text = code;

        public void Join()
        {
            if (!Available()) return;
            if (View != "join") Show("join");          // an invite link or paste lands here too: answers show on this screen
            var err = RoomCode.TryParse(_input.text, out var code);
            if (err != RoomCodeError.None) { Validate(true); return; }
            Service().Join(code);
            Busy("Joining " + code + "…");
        }

        private bool Available()
        {
            if (NetService.OnlineAvailable) return true;
            Show("home");
            _homeStatus.text = JoinFailureText.Message(JoinFailure.OnlineUnavailable);
            return false;
        }

        private void Busy(string text)
        {
            _busyText.text = text;
            Show("busy");
        }

        private void Cancel()
        {
            Service().Reset();
            Show(_from == "join" ? "join" : "home");
        }

        public void Leave()
        {
            if (NetService.Instance != null) NetService.Instance.Reset();
            Show("home");
            _homeStatus.text = "";
        }

        /// <summary>Back in the office with a room still open (after a case): show its lobby, or wait for the host.</summary>
        public void ResumeRoom()
        {
            var d = NetService.Instance != null ? NetService.Instance.Driver : null;
            if (d == null) return;
            if (d.Phase == NetPhase.Lobby) ShowLobby(d);
            else if (d.Phase == NetPhase.Playing) Busy("Back to the lobby… the host starts the next case.");
        }

        /// <summary>The office's back arrow: leave any room we are waiting in.</summary>
        public void OnBack()
        {
            var d = NetService.Instance != null ? NetService.Instance.Driver : null;
            if (d != null && (d.Phase == NetPhase.Lobby || d.Phase == NetPhase.Joining || d.Phase == NetPhase.Playing)) NetService.Instance.Reset();
            Show("home");
        }

        private void Share()
        {
            var room = NetService.Instance?.Session?.Room ?? default;
            if (!room.IsValid) return;
            // the native share sheet comes with the invite links (Day 34); until then the link goes to the clipboard
            GUIUtility.systemCopyBuffer = room.InviteLink;
            _lobbyStatus.text = "Invite link copied: paste it to your crew.";
            _statusHoldUntil = Time.unscaledTime + 4f;
        }

        private float _statusHoldUntil;

        private void Primary()
        {
            var d = NetService.Instance?.Driver;
            if (d == null) return;
            if (d.Session.IsMaster) { if (d.AllReady) d.StartMatch(); }
            else d.SetReady(!d.LocalReady);
            _lastCountdown = -2;
        }

        /// <summary>Tapping your own seat: the next Warden body (saved, and everyone sees it).</summary>
        public void ChangeMyLook()
        {
            var d = NetService.Instance?.Driver;
            if (d == null || d.Phase != NetPhase.Lobby) return;
            var p = PlayerProfile.Load();
            p.character = (p.character + 1) % WardenLooks.Characters;
            p.Save();                                                        // NetService passes it to the room
        }

        private void Validate(bool final)
        {
            var text = _input.text ?? "";
            var err = RoomCode.TryParse(text, out _);
            bool ok = err == RoomCodeError.None;
            Enable(_joinButton, ok);
            // while typing, only complain once it is long enough to be a code
            if (ok || (!final && text.Trim().Length < 7)) _joinError.text = ok ? "Looks right." : "";
            else _joinError.text = RoomCode.Explain(err);
        }

        // ---------------------------------------------------------------- dev launch flags (-online ...)

        /// <summary>Act on "-online create | join CODE | quick" (the office opens the Friends screens first).</summary>
        public void RunLaunchFlags()
        {
            var what = HollowLaws.Game.Perf.LaunchOptions.Value("-online");
            Debug.Log("[Net] launch flag -online " + what);
            switch (what)
            {
                case "create": Create(); break;
                case "quick": QuickMatch(); break;
                case "join":
                    Show("join");
                    TypeCode(HollowLaws.Game.Perf.LaunchOptions.Value("-online", 1) ?? "");
                    Join();
                    break;
            }
        }

        private void AutoFlags(NetMatchDriver d)
        {
            if (d.Phase != NetPhase.Lobby) return;
            if (!d.Session.IsMaster && !d.LocalReady && HollowLaws.Game.Perf.LaunchOptions.Has("-online-ready")) d.SetReady(true);
            var n = HollowLaws.Game.Perf.LaunchOptions.Int("-online-start");
            if (n.HasValue && d.Session.IsMaster && d.Lobby.Count >= n.Value && d.AllReady) d.StartMatch();
        }

        // ---------------------------------------------------------------- following the driver

        private void Update()
        {
            if (View == "busy") _spinner.localRotation = Quaternion.Euler(0, 0, -Time.unscaledTime * 240f);
            if (View == "lobby") foreach (var c in _cards) c.Tick();
            var svc = NetService.Instance;
            var d = svc != null ? svc.Driver : null;
            if (d == null) return;
            if (View == "lobby") AutoFlags(d);
            if (View == "busy")
            {
                if (d.Phase == NetPhase.Lobby) ShowLobby(d);
                else if (d.Phase == NetPhase.Failed) ShowFailure(d.LastJoin);
            }
            else if (View == "lobby")
            {
                if (d.Phase == NetPhase.Failed) ShowFailure(d.LastJoin);
                else if (Time.unscaledTime >= _nextRefresh) RefreshLobby(d);
            }
        }

        /// <summary>Set by the front screen: WITH FRIENDS from the Tomorrow's Files tab opens a story room (owner QA
        /// 2026-10-20: "multiplayer is not active on the new game": the room opened on Hollow Laws and the switch was
        /// easy to miss).</summary>
        public bool PreferStory { get; set; }
        private string _storyAppliedRoom;

        private void ShowLobby(NetMatchDriver d)
        {
            // a host's new room from the story tab starts on the story's next stage (once per room; the host can still cycle)
            string room = d.Session.Room.ToString();
            if (PreferStory && d.Session.IsMaster && !d.Session.IsQuickPlayRoom && !d.Mode.IsStory && _storyAppliedRoom != room)
            {
                _storyAppliedRoom = room;
                var choices = HollowLaws.Game.Story.StoryLobby.Choices();
                if (choices.Count > 1) { d.SetMode(choices[1]); _modeShownOnce = false; }
            }
            Show("lobby");
            _lobbyStatus.text = "";
            _code.text = d.Session.Room.ToString();
            _region.text = "Friends type it under JOIN WITH CODE";
            RefreshLobby(d);
            // first things first, while everyone gathers (never once the case runs): voice chat, then how a case works
            if (!d.Session.IsQuickPlayRoom && !VoiceConsent.Asked) ShowVoiceCard();
            else if (PlayerPrefs.GetInt(HollowLaws.Game.Case.HowToPlay.SeenKey, 0) == 0) ShowHowTo(0);
        }

        // ---------------------------------------------------------------- lobby cards (voice chat, how to play)

        private RectTransform _modal;
        private Text _modalTitle, _modalBody, _modalPage, _modalYes, _modalNo;
        private System.Action _onYes, _onNo;

        /// <summary>The card showing over the lobby: "voice", "howto0".."howto2", or "" (tests read it).</summary>
        public string Card { get; private set; } = "";

        private void BuildModal(RectTransform panel)
        {
            _modal = Ui.Img("LobbyCard", panel, null, new Color(0, 0, 0, 0.72f), stretch: true);
            _modal.GetComponent<Image>().raycastTarget = true;
            var card = Ui.Img("Card", _modal, _menu.RoundedSprite, CardColor, sliced: true);
            Ui.Anchor(card, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1160, 620));
            var bar = Ui.Img("Bar", card, null, WardenHud.Amber);
            bar.anchorMin = new Vector2(0, 1); bar.anchorMax = new Vector2(1, 1);
            bar.offsetMin = new Vector2(40, -6); bar.offsetMax = new Vector2(-40, -2);
            _modalTitle = Ui.Label("Title", card, _menu.fontBold, "", 46, TextAnchor.UpperLeft, Paper);
            Ui.Anchor((RectTransform)_modalTitle.transform, new Vector2(0, 1), new Vector2(580, -80), new Vector2(1040, 64));
            _modalBody = Ui.Label("Body", card, _menu.font, "", 32, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.85f));
            Ui.Anchor((RectTransform)_modalBody.transform, new Vector2(0, 1), new Vector2(580, -280), new Vector2(1040, 300));
            _modalBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _modalBody.lineSpacing = 1.15f;
            _modalPage = Ui.Label("Page", card, _menu.font, "", 24, TextAnchor.LowerLeft, Dim);
            Ui.Anchor((RectTransform)_modalPage.transform, new Vector2(0, 0), new Vector2(240, 70), new Vector2(400, 40));
            var no = Button(card, "NOT NOW", false, new Vector2(140, -230), new Vector2(320, 96), () => _onNo?.Invoke());
            var yes = Button(card, "ALLOW", true, new Vector2(410, -230), new Vector2(320, 96), () => _onYes?.Invoke());
            _modalNo = no.label; _modalYes = yes.label;
            _modal.gameObject.SetActive(false);
        }

        private void OpenCard(string card, string title, string body, string page, string yes, string no, System.Action onYes, System.Action onNo)
        {
            Card = card;
            _modalTitle.text = title; _modalBody.text = body; _modalPage.text = page;
            _modalYes.text = yes; _modalNo.text = no;
            _onYes = onYes; _onNo = onNo;
            _modal.SetAsLastSibling();
            _modal.gameObject.SetActive(true);
        }

        private void CloseCard()
        {
            Card = "";
            _modal.gameObject.SetActive(false);
        }

        /// <summary>Our own word before the system's: what voice chat is, and that nothing is recorded. Only ALLOW asks the OS.</summary>
        public void ShowVoiceCard()
        {
            OpenCard("voice", "VOICE CHAT",
                "Your crew hears you, close by and through the walls.\nThe Matron hears loud voices: whisper when she is near.\nNothing is recorded or kept.\n\nAllow the microphone? You can change this in Settings.",
                "", "ALLOW", "NOT NOW",
                () => { CloseCard(); VoiceConsent.Allow(ok => AfterVoice()); },
                () => { CloseCard(); VoiceConsent.Decline(); AfterVoice(); });
        }

        private void AfterVoice()
        {
            if (PlayerPrefs.GetInt(HollowLaws.Game.Case.HowToPlay.SeenKey, 0) == 0 && View == "lobby") ShowHowTo(0);
        }

        /// <summary>How a case works, three cards, in the lobby (online the match never stops for it).</summary>
        public void ShowHowTo(int page)
        {
            PlayerPrefs.SetInt(HollowLaws.Game.Case.HowToPlay.SeenKey, 1);
            PlayerPrefs.Save();
            var titles = HollowLaws.Game.Case.HowToPlay.Titles;
            var steps = HollowLaws.Game.Case.HowToPlay.Steps;
            bool last = page >= titles.Length - 1;
            OpenCard("howto" + page, titles[page],
                $"{page * 2 + 1}.  {steps[page * 2]}\n\n{page * 2 + 2}.  {steps[page * 2 + 1]}",
                $"HOW A CASE WORKS  ·  {page + 1} / {titles.Length}", last ? "GOT IT" : "NEXT", "CLOSE",
                () => { if (last) CloseCard(); else ShowHowTo(page + 1); },
                CloseCard);
        }

        /// <summary>Five times a second: the seats, the status and the button. Nothing here allocates unless something changed.</summary>
        private void RefreshLobby(NetMatchDriver d)
        {
            _nextRefresh = Time.unscaledTime + 0.2f;
            var stage = _menu.stage;
            int people = Mathf.Min(d.Lobby.Count, Seats);
            _humanBodies.Clear();
            for (int i = 0; i < people; i++) _humanBodies.Add(d.Lobby[i].Look.Character);
            int ai = d.AiSeatsAtStart(people);
            TeamLooks.AssignBots(_humanBodies, ai, _bots);
            for (int i = 0; i < Seats; i++)
            {
                var card = _cards[i];
                if (i < people)
                {
                    var e = d.Lobby[i];
                    Texture pic = null;
                    if (stage != null)
                    {
                        var rt = stage.PortraitOf(e.Look.Character, e.Look.Tint, false, out bool ready);
                        pic = ready ? rt : null;
                    }
                    bool host = e.PeerId == d.Session.MasterPeerId;
                    card.ShowPerson(e.Name, e.Look.Character, host, e.PeerId == d.Session.LocalPeerId, e.Ready || host, e.PingMs, pic);
                }
                else if (i - people < _bots.Count)
                {
                    var b = _bots[i - people];
                    Texture pic = null;
                    if (stage != null)
                    {
                        var rt = stage.PortraitOf(b.Character, 0, true, out bool ready);
                        pic = ready ? rt : null;
                    }
                    card.ShowAi(TeamLooks.BotNames[b.Name], b.Character, pic);
                }
                else card.ShowOpen();
            }

            RefreshMode(d);
            bool master = d.Session.IsMaster;
            int countdown = d.QuickPlayCountdown >= 0 ? Mathf.CeilToInt(d.QuickPlayCountdown) : -1;
            bool hold = Time.unscaledTime < _statusHoldUntil;
            bool story = d.Mode.IsStory;                                // story rooms refuse late joiners (the copy must say so)
            if (countdown == _lastCountdown && ai == _lastAi && d.AllReady == _lastAllReady && master == _lastMaster && d.LocalReady == _lastLocalReady && hold == _lastHold
                && d.AiFill == _lastAiFill && people == _lastPeople && story == _lastStory) return;
            _lastStory = story;
            _lastHold = hold;
            _lastAiFill = d.AiFill;
            _lastPeople = people;
            bool quick = d.Session.IsQuickPlayRoom;
            _aiSwitch.gameObject.SetActive(!quick);
            _aiSwitchLabel.text = d.AiFill ? "AI WARDENS: ON" : "AI WARDENS: OFF";
            _aiSwitchLamp.color = d.AiFill ? WardenHud.Amber : new Color(1, 1, 1, 0.25f);
            Enable(_aiSwitch, master);                                  // guests see the host's choice, read-only
            _lastCountdown = countdown; _lastAi = ai; _lastAllReady = d.AllReady; _lastMaster = master; _lastLocalReady = d.LocalReady;
            _code.text = d.Session.Room.ToString();
            if (!d.AiFill)
                _aiNote.text = $"Friends only: {people} Warden{(people == 1 ? "" : "s")}. No AI; anyone who leaves is gone for the case."
                               + (master ? "" : "  (The host's choice.)");
            else
                _aiNote.text = ai > 0
                    ? string.Format(story ? UiText.LobbyAiFillStory : UiText.LobbyAiFill, ai, ai > 1 ? "s" : "", ai > 1 ? "" : "s")
                    : story ? UiText.LobbyFullCrewStory : UiText.LobbyFullCrew;
            if (countdown >= 0)
            {
                if (!hold) _lobbyStatus.text = $"Going in in {countdown}…";
                _primary.gameObject.SetActive(false);
                return;
            }
            _primary.gameObject.SetActive(true);
            if (master)
            {
                _primaryLabel.text = "START";
                Enable(_primary, d.AllReady);
                if (!hold) _lobbyStatus.text = d.AllReady ? "Everyone is ready." : "Waiting for everyone to be ready…";
            }
            else
            {
                _primaryLabel.text = d.LocalReady ? "NOT READY" : "READY";
                Enable(_primary, true);
                if (!hold) _lobbyStatus.text = d.LocalReady ? "You're ready. The host starts when everyone is." : "Tap READY when you are. The host starts when everyone is.";
            }
        }

        private bool _lastLocalReady, _lastHold, _lastAiFill, _lastStory;
        private int _lastPeople = -1;

        /// <summary>What the room plays, on the switch and on every seat card (only when it changed).</summary>
        private void RefreshMode(NetMatchDriver d)
        {
            var mode = d.Mode;
            bool quick = d.Session.IsQuickPlayRoom;
            if (_modeSwitch.gameObject.activeSelf == quick) _modeSwitch.gameObject.SetActive(!quick);
            Enable(_modeSwitch, d.Session.IsMaster);
            if (_modeShownOnce && mode.SameAs(_lastMode)) return;
            _modeShownOnce = true;
            _lastMode = mode;
            _modeLabel.text = "PLAYING:  " + mode.Label + (d.Session.IsMaster ? "" : "   (the host's choice)");
            string seat = mode.IsStory ? "TOMORROW'S FILES · " + mode.CaseNumber + " · " + (mode.Stage == HollowLaws.Sim.Story.Stage.Tomorrow ? "TOMORROW" : "TODAY") : "";
            foreach (var c in _cards) c.ShowMode(seat);
        }

        /// <summary>The room's mode as shown (tests and screenshots).</summary>
        public string ModeText => _modeLabel != null ? _modeLabel.text : "";

        /// <summary>The host's mode switch: Hollow Laws -> Tomorrow's Files case 1 (its next stage by the host's save) ->
        /// the other stage -> Hollow Laws. Later cases join the cycle once unlocked.</summary>
        public void CycleMode()
        {
            var d = NetService.Instance?.Driver;
            if (d == null || !d.Session.IsMaster || d.Phase != NetPhase.Lobby || d.Session.IsQuickPlayRoom) return;
            d.SetMode(HollowLaws.Game.Story.StoryLobby.Next(d.Mode));
            _modeShownOnce = false;
            RefreshLobby(d);
        }

        /// <summary>The host's lobby switch (tests call it too).</summary>
        public void ToggleAiFill()
        {
            var d = NetService.Instance?.Driver;
            if (d == null || !d.Session.IsMaster || d.Phase != NetPhase.Lobby || d.Session.IsQuickPlayRoom) return;
            d.SetAiFill(!d.AiFill);
            _lastCountdown = -2;
            RefreshLobby(d);
        }

        /// <summary>What the lobby says about AI (tests and screenshots read it).</summary>
        public string AiNote => _aiNote != null ? _aiNote.text : "";
        public string AiSwitchText => _aiSwitchLabel != null ? _aiSwitchLabel.text : "";

        private void ShowFailure(JoinResult r)
        {
            string msg = JoinFailureText.Title(r.Failure) + ".  " + JoinFailureText.Message(r.Failure, r.Detail);
            if (_from == "join" || View == "join")
            {
                Show("join");
                _joinError.text = msg;
                _createInstead.gameObject.SetActive(JoinFailureText.OffersCreateInstead(r.Failure));
            }
            else
            {
                Show("home");
                _homeStatus.text = msg;
            }
            // a failed attempt leaves a used connection behind: make a fresh one for the next try
            NetService.Instance?.Reset();
        }
    }
}
