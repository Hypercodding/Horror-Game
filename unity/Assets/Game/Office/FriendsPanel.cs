using System;
using HollowLaws.Game.Online;
using HollowLaws.Game.Player;
using HollowLaws.Net;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Office
{
    /// <summary>
    /// The office's FRIENDS screens (research/12 §4 rules 1, 4, 5), built in code like the rest of the office:
    /// create a room (shows its region code, SHARE copies the invite link), join with a code (checked as you type,
    /// every failure explained with a one-tap "create instead" where it helps), quick match (best region; AI after
    /// ~5 s), and a lobby with who is in and ready. Presentation only: <see cref="NetService"/> and NetMatchDriver do
    /// the work. Without an online transport it says so instead of failing.
    /// </summary>
    public sealed class FriendsPanel : MonoBehaviour
    {
        private static readonly Color Paper = new Color(0.89f, 0.86f, 0.78f);
        private static readonly Color Dim = new Color(1, 1, 1, 0.55f);

        private OfficeMenu _menu;
        private RectTransform _home, _join, _busy, _lobby;
        private Text _homeStatus, _joinError, _busyText, _code, _lobbyStatus, _devHint, _primaryLabel;
        private InputField _input;
        private RectTransform _joinButton, _createInstead, _primary, _share;
        private readonly Text[] _rows = new Text[5];
        private string _from = "home";
        private float _nextRefresh;

        /// <summary>home, join, busy or lobby (tests read it).</summary>
        public string View { get; private set; } = "home";
        /// <summary>The message under the buttons (tests read it).</summary>
        public string Status => View == "join" ? _joinError.text : View == "lobby" ? _lobbyStatus.text : _homeStatus.text;

        public static FriendsPanel Attach(OfficeMenu menu, RectTransform panel)
        {
            var f = panel.gameObject.AddComponent<FriendsPanel>();
            f._menu = menu;
            f.Build(panel);
            return f;
        }

        // ---------------------------------------------------------------- building

        private void Build(RectTransform panel)
        {
            _home = View_(panel, "Home");
            Button(_home, "CREATE ROOM", true, new Vector2(0, 170), new Vector2(560, 110), Create);
            Button(_home, "JOIN WITH CODE", false, new Vector2(0, 40), new Vector2(560, 110), () => Show("join"));
            Button(_home, "QUICK MATCH", false, new Vector2(0, -90), new Vector2(560, 110), QuickMatch);
            _homeStatus = Label(_home, "", 30, new Vector2(0, -230), new Vector2(1300, 120), WardenHud.Amber);

            _join = View_(panel, "Join");
            var box = Ui.Img("Code", _join, _menu.RoundedSprite, new Color(0, 0, 0, 0.65f), sliced: true);
            Ui.Anchor(box, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(760, 130));
            box.GetComponent<Image>().raycastTarget = true;
            var text = Ui.Label("Text", box, _menu.fontBold, "", 64, TextAnchor.MiddleCenter, Paper);
            Ui.Stretch((RectTransform)text.transform);
            text.supportRichText = false;
            var hint = Ui.Label("Placeholder", box, _menu.font, "EU-K7Q9F", 64, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.22f));
            Ui.Stretch((RectTransform)hint.transform);
            _input = box.gameObject.AddComponent<InputField>();
            _input.textComponent = text;
            _input.placeholder = hint;
            _input.characterLimit = 40;
            _input.lineType = InputField.LineType.SingleLine;
            _input.onValidateInput += (s, i, c) => char.ToUpperInvariant(c);
            _input.onValueChanged.AddListener(_ => Validate(false));
            _input.onEndEdit.AddListener(_ => Validate(true));
            _joinError = Label(_join, "", 30, new Vector2(0, 60), new Vector2(1300, 70), WardenHud.Amber);
            _joinButton = Button(_join, "JOIN", true, new Vector2(0, -60), new Vector2(460, 104), Join).rect;
            _createInstead = Button(_join, "CREATE A ROOM INSTEAD", false, new Vector2(0, -190), new Vector2(620, 96), Create).rect;
            _createInstead.gameObject.SetActive(false);

            _busy = View_(panel, "Busy");
            _busyText = Label(_busy, "", 44, new Vector2(0, 60), new Vector2(1300, 80), Paper);
            Button(_busy, "CANCEL", false, new Vector2(0, -90), new Vector2(360, 96), Cancel);

            _lobby = View_(panel, "Lobby");
            _code = Label(_lobby, "", 96, new Vector2(-120, 250), new Vector2(760, 120), Paper);
            _code.font = _menu.fontBold;
            Label(_lobby, "ROOM CODE  ·  friends type it under JOIN WITH CODE", 24, new Vector2(-120, 178), new Vector2(900, 40), Dim);
            _share = Button(_lobby, "SHARE", false, new Vector2(470, 250), new Vector2(260, 96), Share).rect;
            for (int i = 0; i < _rows.Length; i++)
            {
                var row = Ui.Img("Row" + i, _lobby, _menu.RoundedSprite, new Color(0.06f, 0.065f, 0.07f, 0.85f), sliced: true);
                Ui.Anchor(row, new Vector2(0.5f, 0.5f), new Vector2(0, 95 - i * 68), new Vector2(980, 60));
                _rows[i] = Ui.Label("Text", row, _menu.font, "", 30, TextAnchor.MiddleLeft, Paper);
                var rt = (RectTransform)_rows[i].transform;
                Ui.Stretch(rt);
                rt.offsetMin = new Vector2(30, 0);
            }
            _lobbyStatus = Label(_lobby, "", 30, new Vector2(0, -255), new Vector2(1300, 60), WardenHud.Amber);
            var primary = Button(_lobby, "READY", true, new Vector2(150, -360), new Vector2(460, 104), Primary);
            _primary = primary.rect;
            _primaryLabel = primary.label;
            Button(_lobby, "LEAVE", false, new Vector2(-300, -360), new Vector2(320, 96), Leave);

            _devHint = Ui.Label("DevRooms", panel, _menu.font, "", 22, TextAnchor.LowerLeft, new Color(1, 1, 1, 0.45f));
            Ui.Anchor((RectTransform)_devHint.transform, new Vector2(0, 0), new Vector2(560, 120), new Vector2(1000, 200));
            Show("home");
        }

        private RectTransform View_(RectTransform parent, string name)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            Ui.Stretch(r);
            return r;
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
            var b = Ui.Img(text, parent, _menu.RoundedSprite, primary ? WardenHud.Amber : new Color(0.04f, 0.045f, 0.05f, 0.85f), sliced: true);
            Ui.Anchor(b, new Vector2(0.5f, 0.5f), pos, size);
            var l = Ui.Label("Label", b, _menu.fontBold, text, 38, TextAnchor.MiddleCenter, primary ? new Color(0.08f, 0.06f, 0.03f) : Paper);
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
            if (View != "busy" && view == "busy") _from = View;
            View = view;
            _home.gameObject.SetActive(view == "home");
            _join.gameObject.SetActive(view == "join");
            _busy.gameObject.SetActive(view == "busy");
            _lobby.gameObject.SetActive(view == "lobby");
            if (view == "home" && !NetService.OnlineAvailable)
                _homeStatus.text = JoinFailureText.Message(JoinFailure.OnlineUnavailable);
            if (view == "join") { _createInstead.gameObject.SetActive(false); Validate(false); }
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

        /// <summary>The office's back arrow: leave any room we are waiting in.</summary>
        public void OnBack()
        {
            var d = NetService.Instance != null ? NetService.Instance.Driver : null;
            if (d != null && (d.Phase == NetPhase.Lobby || d.Phase == NetPhase.Joining)) NetService.Instance.Reset();
            Show("home");
        }

        private void Share()
        {
            var room = NetService.Instance?.Session?.Room ?? default;
            if (!room.IsValid) return;
            // the native share sheet comes with the invite links (Day 34); until then the link goes to the clipboard
            GUIUtility.systemCopyBuffer = room.InviteLink;
            _lobbyStatus.text = "Invite link copied: paste it to your friends.";
        }

        private void Primary()
        {
            var d = NetService.Instance?.Driver;
            if (d == null) return;
            if (d.Session.IsMaster) { if (d.AllReady) d.StartMatch(); }
            else d.SetReady(!d.LocalReady);
        }

        private void Validate(bool final)
        {
            var text = _input.text ?? "";
            var err = RoomCode.TryParse(text, out _);
            bool ok = err == RoomCodeError.None;
            Enable(_joinButton, ok);
            // while typing, only complain once it is long enough to be a code
            if (ok || (!final && text.Trim().Length < 7)) _joinError.text = "";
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

        private void ShowLobby(NetMatchDriver d)
        {
            Show("lobby");
            _code.text = d.Session.Room.ToString();
            _lobbyStatus.text = "";
            RefreshLobby(d);
        }

        private void RefreshLobby(NetMatchDriver d)
        {
            _nextRefresh = Time.unscaledTime + 0.2f;
            _code.text = d.Session.Room.ToString();
            for (int i = 0; i < _rows.Length; i++)
            {
                bool used = i < d.Lobby.Count;
                _rows[i].transform.parent.gameObject.SetActive(used);
                if (!used) continue;
                var e = d.Lobby[i];
                string tag = e.PeerId == d.Session.MasterPeerId ? "   HOST" : e.Ready ? "   READY" : "   not ready";
                _rows[i].text = e.Name + (e.PeerId == d.Session.LocalPeerId ? "  (you)" : "") + tag;
            }
            bool master = d.Session.IsMaster;
            if (d.QuickPlayCountdown >= 0)
            {
                _lobbyStatus.text = $"Starting in {Mathf.CeilToInt(d.QuickPlayCountdown)}… AI Wardens fill the empty places; friends who arrive later take theirs.";
                _primary.gameObject.SetActive(false);
                return;
            }
            _primary.gameObject.SetActive(true);
            if (master)
            {
                _primaryLabel.text = "START";
                Enable(_primary, d.AllReady);
                int ai = Math.Max(0, d.Settings.TeamSize - d.Lobby.Count);
                if (_lobbyStatus.text.Length == 0 || _lobbyStatus.text.StartsWith("Waiting") || _lobbyStatus.text.StartsWith("Everyone"))
                    _lobbyStatus.text = d.AllReady ? $"Everyone is ready.{(ai > 0 ? $" {ai} AI Warden{(ai > 1 ? "s" : "")} will fill in." : "")}" : "Waiting for everyone to be ready…";
            }
            else
            {
                _primaryLabel.text = d.LocalReady ? "NOT READY" : "READY";
                Enable(_primary, true);
                if (_lobbyStatus.text.Length == 0 || _lobbyStatus.text.StartsWith("The host")) _lobbyStatus.text = "The host starts when everyone is ready.";
            }
        }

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
