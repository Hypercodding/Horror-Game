using System;
using System.Collections;
using System.Collections.Generic;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Game.Story;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Story;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Office
{
    /// <summary>
    /// The office as the story's home (research/31 §4.4, §8, P3), over the menu's screens:
    ///   the cabinet asks which drawer (CASE FILES or TOMORROW'S FILES); the drawer lists the case files (the file photo,
    ///   the dated stamp, the status, and BEGIN / CONTINUE / REPLAY FROM TODAY); the desk phone rings for story calls
    ///   (pick up: a subtitled call; the machine keeps the voicemails); the evening paper's headline follows the outcome;
    ///   and coming home from a stage the office shows what came back (the evidence on the board after Tomorrow, the paper,
    ///   the photo and the voicemail after the Deadline). Rules from HollowLaws.Sim.Story (CaseFiles, CaseDesk); text
    ///   from data/scenarios/*_text.yaml. Presentation and navigation only.
    /// </summary>
    public sealed class OfficeStory : MonoBehaviour
    {
        private static readonly Color Paper = new Color(0.89f, 0.86f, 0.78f);
        private static readonly Color Ink = new Color(0.1f, 0.08f, 0.06f);
        private static readonly Color Manila = new Color(0.86f, 0.74f, 0.52f, 0.98f);
        private static readonly Color Stamp = new Color(0.66f, 0.16f, 0.12f);
        private static readonly Color Card = new Color(0.06f, 0.065f, 0.07f, 0.92f);

        private OfficeMenu _menu;
        private Content _content;
        private DeskLog _log;
        private DeskPhone _phone;
        private DeskNewspaper _paper;
        private BoardEvidence _board;

        private GameObject _cabinet, _drawer, _phonePanel, _paperPanel, _home;
        private RectTransform _drawerList, _phoneBody, _paperBody, _homeBody;
        private Text _callWho, _callLine, _callHint;
        private RectTransform _callView;
        private List<CallLineDef> _playing;
        private int _lineIndex;
        private string _drawerNote = "";

        /// <summary>What the screens show (tests and the -tomorrowtest run read them).</summary>
        public string DrawerText { get; private set; } = "";
        public string PhoneText { get; private set; } = "";
        public string PaperText { get; private set; } = "";
        public string HomeText { get; private set; } = "";
        public string CallLine => _callLine != null && _callView.gameObject.activeSelf ? _callWho.text + ": " + _callLine.text : "";
        public bool PhoneRinging => _phone != null ? _phone.Ringing : RingingCall().HasValue;
        public bool CallPlaying => _callView != null && _callView.gameObject.activeSelf;
        public DeskPhone Phone => _phone;
        public DeskNewspaper PaperProp => _paper;
        public BoardEvidence Board => _board;

        /// <summary>A call's or voicemail's line is shown (kind "call" or "voicemail"): OfficeCallAudio plays its sound (P7).</summary>
        public event Action<string, CallLineDef> LineShown;
        /// <summary>The call or voicemail ended (hung up, or its last line passed).</summary>
        public event Action CallEnded;
        private string _playingKind = "call";

        public static OfficeStory Attach(OfficeMenu menu)
        {
            var s = menu.gameObject.AddComponent<OfficeStory>();
            s._menu = menu;
            s.Build();
            menu.gameObject.AddComponent<OfficeCallAudio>().story = s;
            return s;
        }

        private CaseDef Case1
        {
            get
            {
                foreach (var c in CaseFiles.InOrder(_content.Scenarios.Values)) return c;
                return null;
            }
        }

        private StoryTextDef TextOf(string caseId) => _content.StoryTexts.TryGetValue(caseId, out var t) ? t : null;

        // ---------------------------------------------------------------- building

        private void Build()
        {
            _content = SimContent.Load();
            _log = StorySaves.LoadDesk();
            _phone = FindAnyObjectByType<DeskPhone>();
            _paper = FindAnyObjectByType<DeskNewspaper>();
            foreach (var h in FindObjectsByType<OfficeHotspot>(FindObjectsSortMode.None))
                if (h.kind == OfficeHotspot.Kind.Board && _board == null) _board = h.gameObject.AddComponent<BoardEvidence>();

            // the cabinet: which drawer?
            var cab = _menu.MakePanel("Cabinet", "The case cabinet", "TWO DRAWERS  ·  ONE OF THEM WAS NOT HERE YESTERDAY");
            DrawerCard(cab, -1, "CASE FILES", "Hollow Laws. Entities and the Laws they obey.", false, _menu.OpenCases);
            DrawerCard(cab, 1, "TOMORROW'S FILES", "Folders dated tomorrow. Deaths that have not happened yet.", true, OpenDrawer);
            _cabinet = cab.gameObject;

            var dr = _menu.MakePanel("Drawer", "Tomorrow's Files", "THE BOTTOM DRAWER  ·  EVERY FOLDER IS DATED TOMORROW");
            _drawerList = new GameObject("Files", typeof(RectTransform)).GetComponent<RectTransform>();
            _drawerList.SetParent(dr, false);
            Ui.Stretch(_drawerList);
            _drawer = dr.gameObject;

            var ph = _menu.MakePanel("Phone", "The desk phone", "BLACK BAKELITE  ·  A LINE NOBODY GAVE YOU");
            _phoneBody = new GameObject("Body", typeof(RectTransform)).GetComponent<RectTransform>();
            _phoneBody.SetParent(ph, false);
            Ui.Stretch(_phoneBody);
            _callView = Ui.Img("Call", ph, _menu.RoundedSprite, new Color(0, 0, 0, 0.82f), sliced: true);
            Ui.Anchor(_callView, new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(1400, 420));
            _callWho = Ui.Label("Who", _callView, _menu.fontBold, "", 30, TextAnchor.UpperCenter, WardenHud.Amber);
            Ui.Anchor((RectTransform)_callWho.transform, new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(1300, 44));
            _callLine = Ui.Label("Line", _callView, _menu.font, "", 40, TextAnchor.MiddleCenter, Paper);
            Ui.Anchor((RectTransform)_callLine.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(1260, 220));
            _callLine.horizontalOverflow = HorizontalWrapMode.Wrap;
            _callHint = Ui.Label("Hint", _callView, _menu.font, "", 22, TextAnchor.LowerCenter, new Color(1, 1, 1, 0.5f));
            Ui.Anchor((RectTransform)_callHint.transform, new Vector2(0.5f, 0f), new Vector2(0, 36), new Vector2(1300, 30));
            Ui.AddButton(_callView, NextLine);
            _callView.gameObject.SetActive(false);
            _phonePanel = ph.gameObject;

            var pp = _menu.MakePanel("Paper", "The evening paper", "ON THE DESK  ·  STILL WARM FROM THE PRESS");
            _paperBody = new GameObject("Body", typeof(RectTransform)).GetComponent<RectTransform>();
            _paperBody.SetParent(pp, false);
            Ui.Stretch(_paperBody);
            _paperPanel = pp.gameObject;

            var home = _menu.MakePanel("StoryHome", "", "");
            _homeBody = new GameObject("Body", typeof(RectTransform)).GetComponent<RectTransform>();
            _homeBody.SetParent(home, false);
            Ui.Stretch(_homeBody);
            _home = home.gameObject;

            foreach (var g in new[] { _cabinet, _drawer, _phonePanel, _paperPanel, _home }) g.SetActive(false);
            StorySaves.Saved += OnSaved;
            RefreshProps();
        }

        private void OnDestroy() => StorySaves.Saved -= OnSaved;
        private void OnSaved(CaseProgress p) => RefreshProps();

        private void DrawerCard(RectTransform parent, int side, string name, string body, bool primary, Action go)
        {
            var c = Ui.Img(name, parent, _menu.RoundedSprite, primary ? Manila : Card, sliced: true);
            Ui.Anchor(c, new Vector2(0.5f, 0.45f), new Vector2(side * 330, 0), new Vector2(600, 460));
            var ink = primary ? Ink : Paper;
            var t = Ui.Label("Name", c, _menu.fontBold, name, 48, TextAnchor.UpperLeft, primary ? Stamp : Paper);
            Ui.Anchor((RectTransform)t.transform, new Vector2(0, 1), new Vector2(300, -80), new Vector2(520, 60));
            var b = Ui.Label("Body", c, _menu.font, body, 30, TextAnchor.UpperLeft, ink);
            Ui.Anchor((RectTransform)b.transform, new Vector2(0, 1), new Vector2(300, -190), new Vector2(520, 140));
            b.horizontalOverflow = HorizontalWrapMode.Wrap;
            Button(c, "OPEN", primary, new Vector2(0, -150), new Vector2(520, 96), go, new Vector2(0.5f, 0.5f));
            Ui.AddButton(c, go);
        }

        private RectTransform Button(RectTransform parent, string text, bool primary, Vector2 pos, Vector2 size, Action go, Vector2? anchor = null)
        {
            var b = Ui.Img(text, parent, _menu.RoundedSprite, primary ? WardenHud.Amber : new Color(0.1f, 0.08f, 0.06f, 0.94f), sliced: true);
            Ui.Anchor(b, anchor ?? new Vector2(0.5f, 0.5f), pos, size);
            var l = Ui.Label("Label", b, _menu.fontBold, text, 34, TextAnchor.MiddleCenter, primary ? Ink : Paper);
            Ui.Stretch((RectTransform)l.transform);
            Ui.AddButton(b, go);
            return b;
        }

        private static void Clear(RectTransform r)
        {
            for (int i = r.childCount - 1; i >= 0; i--) Destroy(r.GetChild(i).gameObject);
        }

        // ---------------------------------------------------------------- the props on the desk

        private DeskCall? RingingCall()
        {
            var c = Case1;
            if (c == null) return null;
            return CaseDesk.Ringing(c, TextOf(c.Id), StorySaves.Load(c.Id), _log ?? new DeskLog());
        }

        /// <summary>Read the saves again (the -tomorrowtest run erases them after the office is up).</summary>
        public void Reload()
        {
            _log = StorySaves.LoadDesk();
            RefreshProps();
        }

        /// <summary>The phone rings while a call waits; the paper prints the latest outcome's headline; the board pins the evidence.</summary>
        public void RefreshProps()
        {
            var c = Case1;
            if (c == null) return;
            var save = StorySaves.Load(c.Id);
            if (_phone != null) _phone.Ring(RingingCall().HasValue);
            var paper = CaseDesk.Paper(c, TextOf(c.Id), save);
            if (_paper != null) _paper.Show(paper != null ? paper.Headline : "");
            if (_board != null)
            {
                var pins = new List<(string, bool)>();
                if (save != null)
                    foreach (var clue in c.Clues)
                        if (save.Clues.Contains(clue.Id)) pins.Add((clue.Text, clue.Key));
                _board.Pin(pins);
            }
        }

        // ---------------------------------------------------------------- the cabinet and the drawer

        public void OpenCabinet() => _menu.ShowPanel("cabinet", _cabinet, _menu.views != null ? _menu.views.cabinet : null);

        public void OpenDrawer()
        {
            _menu.ShowPanel("drawer", _drawer, _menu.views != null ? _menu.views.cabinet : null);
            BuildDrawer();
        }

        private void BuildDrawer()
        {
            Clear(_drawerList);
            var sb = new System.Text.StringBuilder();
            var cases = CaseFiles.InOrder(_content.Scenarios.Values);
            int row = 0;
            foreach (var c in cases)
            {
                bool open = CaseFiles.Unlocked(c, cases, StorySaves.Load);
                FileRow(row++, c, open, sb);
            }
            for (int n = cases.Count + 1; row < 3; n++) SealedRow(row++, n);           // the drawer's later folders, sealed
            if (_drawerNote.Length > 0)
            {
                var note = Ui.Label("Note", _drawerList, _menu.font, _drawerNote, 28, TextAnchor.MiddleCenter, WardenHud.Amber);
                Ui.Anchor((RectTransform)note.transform, new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(1400, 40));
                sb.Append("note: ").Append(_drawerNote);
            }
            DrawerText = sb.ToString();
        }

        private void FileRow(int i, CaseDef c, bool open, System.Text.StringBuilder sb)
        {
            var save = StorySaves.Load(c.Id);
            var status = CaseFiles.Status(save);
            var r = Ui.Img("File" + c.CaseNumber, _drawerList, _menu.RoundedSprite, open ? Manila : Card, sliced: true);
            Ui.Anchor(r, new Vector2(0.5f, 0.5f), new Vector2(0, 170 - i * 250), new Vector2(1500, 230));
            // the file photo: the scene as tomorrow's photographer left it (greybox: the photo's id until P6 shoots them)
            var photo = Ui.Img("Photo", r, null, new Color(0.08f, 0.08f, 0.08f, 1f));
            Ui.Anchor(photo, new Vector2(0, 0.5f), new Vector2(150, 0), new Vector2(220, 170));
            var paper = CaseDesk.Paper(c, TextOf(c.Id), save);
            string photoId = paper != null ? paper.Photo : "photo." + c.Id.Replace("scenario.", "") + ".scene";
            var pl = Ui.Label("PhotoId", photo, _menu.font, PhotoLabel(photoId), 18, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.45f));
            Ui.Stretch((RectTransform)pl.transform);
            pl.horizontalOverflow = HorizontalWrapMode.Wrap;
            var head = Ui.Label("Case", r, _menu.fontBold, $"CASE {c.CaseNumber:00}  ·  {c.Name.ToUpperInvariant()}", 38, TextAnchor.UpperLeft, Ink);
            Ui.Anchor((RectTransform)head.transform, new Vector2(0, 1), new Vector2(720, -36), new Vector2(760, 50));
            var stamp = Ui.Label("Dated", r, _menu.fontBold, "DATED  THURSDAY  ·  TOMORROW", 26, TextAnchor.UpperLeft, Stamp);
            Ui.Anchor((RectTransform)stamp.transform, new Vector2(0, 1), new Vector2(720, -92), new Vector2(760, 36));
            string statusLine = CaseFiles.StatusText(status);
            if (save != null && save.OutcomeId != null && paper != null) statusLine += "  ·  “" + paper.Headline + "”";
            if (save != null && save.Files.Count > 1) statusLine += $"  ·  {save.Files.Count} OUTCOMES ON FILE";
            var st = Ui.Label("Status", r, _menu.font, statusLine, 24, TextAnchor.UpperLeft, Ink);
            Ui.Anchor((RectTransform)st.transform, new Vector2(0, 1), new Vector2(720, -140), new Vector2(760, 64));
            st.horizontalOverflow = HorizontalWrapMode.Wrap;
            sb.Append(c.Id).Append('|').Append(CaseFiles.StatusText(status));
            var actions = CaseFiles.Actions(save);
            for (int k = 0; k < actions.Count; k++)
            {
                var a = actions[k];
                string caseId = c.Id;
                Button(r, CaseFiles.Label(a), k == 0, new Vector2(-190, 52 - k * 100), new Vector2(330, 86), () => Begin(caseId, a), new Vector2(1, 0.5f));
                sb.Append('|').Append(CaseFiles.Label(a));
            }
            sb.Append('\n');
        }

        private void SealedRow(int i, int number)
        {
            var r = Ui.Img("Sealed" + number, _drawerList, _menu.RoundedSprite, Card, sliced: true);
            Ui.Anchor(r, new Vector2(0.5f, 0.5f), new Vector2(0, 170 - i * 250), new Vector2(1500, 230));
            var head = Ui.Label("Case", r, _menu.fontBold, $"CASE {number:00}  ·  SEALED", 38, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.4f));
            Ui.Anchor((RectTransform)head.transform, new Vector2(0, 0.5f), new Vector2(720, 0), new Vector2(760, 50));
            if (_menu.icLock != null)
            {
                var lk = Ui.Img("Lock", r, _menu.icLock, new Color(1, 1, 1, 0.4f));
                Ui.Anchor(lk, new Vector2(1, 0.5f), new Vector2(-100, 0), new Vector2(48, 48));
            }
        }

        private static string PhotoLabel(string id) => id.Replace("photo.", "").Replace('.', ' ').Replace('_', ' ').ToUpperInvariant();

        /// <summary>Open a file with an action (solo). The opening call comes first: the phone rings until it is answered.</summary>
        public void Begin(string caseId, FileAction action)
        {
            CaseDef c = null;
            foreach (var x in _content.Scenarios.Values) if (x.Id == caseId) c = x;
            if (c == null) return;
            if (CaseDesk.OpeningPending(c, TextOf(c.Id), StorySaves.Load(c.Id), _log))
            {
                _drawerNote = "The phone on the desk is ringing.";
                BuildDrawer();
                OpenPhone();
                return;
            }
            _drawerNote = "";
            if (_phone != null) _phone.Ring(false);
            StorySession.BeginSolo(caseId, action);
        }

        // ---------------------------------------------------------------- the phone

        public void OpenPhone()
        {
            _menu.ShowPanel("phone", _phonePanel, _menu.views != null ? (_menu.views.desk != null ? _menu.views.desk : _menu.views.home) : null);
            _callView.gameObject.SetActive(false);
            _phoneBody.gameObject.SetActive(true);
            BuildPhone();
        }

        private void BuildPhone()
        {
            Clear(_phoneBody);
            var c = Case1;
            var sb = new System.Text.StringBuilder();
            var ring = RingingCall();
            if (ring.HasValue)
            {
                var call = ring.Value;
                var who = Ui.Label("Ringing", _phoneBody, _menu.fontBold, "RINGING  ·  " + call.Call.From.ToUpperInvariant(), 46, TextAnchor.MiddleCenter, Paper);
                Ui.Anchor((RectTransform)who.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1400, 60));
                Button(_phoneBody, call.Outcome != null ? "PLAY THE MESSAGE" : "PICK UP", true, new Vector2(0, 40), new Vector2(520, 110), () => Play(call));
                sb.Append("ringing ").Append(call.Call.Id);
            }
            else
            {
                var none = Ui.Label("Quiet", _phoneBody, _menu.font, "The line is quiet.", 34, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));
                Ui.Anchor((RectTransform)none.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1400, 50));
                sb.Append("quiet");
            }
            if (c != null)
            {
                var msgs = CaseDesk.Messages(c, TextOf(c.Id), StorySaves.Load(c.Id), _log);
                var head = Ui.Label("Machine", _phoneBody, _menu.fontBold, $"THE MACHINE  ·  {msgs.Count} MESSAGE{(msgs.Count == 1 ? "" : "S")}", 26, TextAnchor.MiddleLeft, WardenHud.Amber);
                Ui.Anchor((RectTransform)head.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(1200, 40));
                for (int i = 0; i < msgs.Count && i < 4; i++)
                {
                    var m = msgs[i];
                    var row = Ui.Img("Msg" + i, _phoneBody, _menu.RoundedSprite, Card, sliced: true);
                    Ui.Anchor(row, new Vector2(0.5f, 0.5f), new Vector2(0, -140 - i * 84), new Vector2(1200, 74));
                    var t = Ui.Label("From", row, _menu.font, (m.Call.Kind == "call" ? "CALL  ·  " : "VOICEMAIL  ·  ") + m.Call.From, 28, TextAnchor.MiddleLeft, Paper);
                    Ui.Anchor((RectTransform)t.transform, new Vector2(0, 0.5f), new Vector2(430, 0), new Vector2(800, 50));
                    var mm = m;
                    Button(row, "PLAY", false, new Vector2(-110, 0), new Vector2(180, 60), () => Play(mm), new Vector2(1, 0.5f));
                    sb.Append("|msg ").Append(m.Call.Id);
                }
            }
            PhoneText = sb.ToString();
        }

        /// <summary>Pick up the ringing call (tests and the PICK UP button). False when nothing rings.</summary>
        public bool PickUp()
        {
            var r = RingingCall();
            if (!r.HasValue) return false;
            if (!_phonePanel.activeSelf) OpenPhone();
            Play(r.Value);
            return true;
        }

        /// <summary>Pick up / play: the call's lines as subtitles, one by one (tap for the next); heard at once.</summary>
        public void Play(DeskCall call)
        {
            _log.MarkHeard(call.Key);
            StorySaves.SaveDesk(_log);
            if (_phone != null) _phone.Ring(RingingCall().HasValue);
            _playing = call.Call.Lines;
            _playingKind = call.Call.Kind;
            _lineIndex = -1;
            _callView.gameObject.SetActive(true);
            _phoneBody.gameObject.SetActive(false);    // the call alone on screen: no list under the subtitles (owner QA 2026-10-17)
            _menu.Sound(_menu.click);
            StopAllCoroutines();
            StartCoroutine(AutoAdvance());
            NextLine();
        }

        private IEnumerator AutoAdvance()
        {
            while (_callView.gameObject.activeSelf)
            {
                int at = _lineIndex;
                yield return new WaitForSecondsRealtime(4.5f);
                if (_lineIndex == at && _callView.gameObject.activeSelf) NextLine();
            }
        }

        public void NextLine()
        {
            if (_playing == null) return;
            _lineIndex++;
            if (_lineIndex >= _playing.Count)
            {
                _callView.gameObject.SetActive(false);
                _phoneBody.gameObject.SetActive(true);
                _playing = null;
                CallEnded?.Invoke();
                BuildPhone();
                if (_drawerNote.Length > 0) { _drawerNote = ""; }
                return;
            }
            var l = _playing[_lineIndex];
            _callWho.text = string.IsNullOrEmpty(l.Who) ? "" : l.Who.ToUpperInvariant();
            _callLine.text = l.Text;
            _callHint.text = _lineIndex + 1 < _playing.Count ? "tap for more" : "tap to hang up";
            LineShown?.Invoke(_playingKind, l);
        }

        // ---------------------------------------------------------------- the paper

        public void OpenPaper()
        {
            _menu.ShowPanel("paper", _paperPanel, _menu.views != null ? (_menu.views.desk != null ? _menu.views.desk : _menu.views.home) : null);
            Clear(_paperBody);
            var c = Case1;
            var p = c != null ? CaseDesk.Paper(c, TextOf(c.Id), StorySaves.Load(c.Id)) : null;
            NewsPage(_paperBody, p, new Vector2(0, -20));
            PaperText = p != null ? p.Headline : "";
        }

        private void NewsPage(RectTransform parent, HollowLaws.Sim.Story.DeskPaper p, Vector2 at)
        {
            var page = Ui.Img("Page", parent, _menu.RoundedSprite, new Color(0.9f, 0.87f, 0.8f, 0.98f), sliced: true);
            Ui.Anchor(page, new Vector2(0.5f, 0.5f), at, new Vector2(1180, 640));
            var mast = Ui.Label("Masthead", page, _menu.fontBold, "THE EVENING POST", 34, TextAnchor.UpperCenter, Ink);
            Ui.Anchor((RectTransform)mast.transform, new Vector2(0.5f, 1f), new Vector2(0, -34), new Vector2(1100, 44));
            var rule = Ui.Img("Rule", page, null, Ink);
            Ui.Anchor(rule, new Vector2(0.5f, 1f), new Vector2(0, -74), new Vector2(1100, 3));
            if (p == null)
            {
                var none = Ui.Label("None", page, _menu.font, "Nothing in it yet that matters to you.", 34, TextAnchor.MiddleCenter, new Color(0.1f, 0.08f, 0.06f, 0.6f));
                Ui.Stretch((RectTransform)none.transform);
                return;
            }
            var head = Ui.Label("Headline", page, _menu.fontBold, p.Headline, 60, TextAnchor.UpperLeft, Ink);
            Ui.Anchor((RectTransform)head.transform, new Vector2(0.5f, 1f), new Vector2(0, -160), new Vector2(1100, 150));
            head.horizontalOverflow = HorizontalWrapMode.Wrap;
            head.verticalOverflow = VerticalWrapMode.Truncate;
            head.resizeTextForBestFit = true; head.resizeTextMinSize = 32; head.resizeTextMaxSize = 60;
            var photo = Ui.Img("Photo", page, null, new Color(0.12f, 0.12f, 0.12f));
            Ui.Anchor(photo, new Vector2(0, 0), new Vector2(230, 190), new Vector2(380, 280));
            var pid = Ui.Label("PhotoId", photo, _menu.font, PhotoLabel(p.Photo), 20, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.5f));
            Ui.Stretch((RectTransform)pid.transform);
            pid.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (!string.IsNullOrEmpty(p.Caption))
            {
                var cap = Ui.Label("Caption", page, _menu.font, p.Caption, 20, TextAnchor.UpperLeft, Ink);
                Ui.Anchor((RectTransform)cap.transform, new Vector2(0, 0), new Vector2(230, 30), new Vector2(380, 40));
                cap.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            var body = Ui.Label("Body", page, _menu.font, (string.IsNullOrEmpty(p.Sub) ? "" : p.Sub + "\n\n") + (p.Body ?? ""), 26, TextAnchor.UpperLeft, Ink);
            Ui.Anchor((RectTransform)body.transform, new Vector2(1, 0), new Vector2(-370, 190), new Vector2(660, 320));
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Truncate;
            body.resizeTextForBestFit = true; body.resizeTextMinSize = 16; body.resizeTextMaxSize = 26;
        }

        // ---------------------------------------------------------------- coming home

        /// <summary>The office opened after a stage: show what came back. True when it took over the screen.</summary>
        public bool OnArrive()
        {
            RefreshProps();
            var reason = StorySession.Home;
            var p = StorySession.HomeProgress;
            StorySession.Home = StorySession.HomeReason.None;
            if (reason == StorySession.HomeReason.None || p == null) return false;
            CaseDef c = null;
            foreach (var x in _content.Scenarios.Values) if (x.Id == p.CaseId) c = x;
            if (c == null) return false;
            _menu.ShowPanel("storyhome", _home, reason == StorySession.HomeReason.AfterTomorrow && _menu.views != null ? _menu.views.board : null);
            Clear(_homeBody);
            var heading = _home.transform.Find("Heading")?.GetComponent<Text>();
            var sub = _home.transform.Find("Sub")?.GetComponent<Text>();
            bool online = StorySession.Online;
            var sb = new System.Text.StringBuilder();
            if (reason == StorySession.HomeReason.AfterTomorrow)
            {
                if (heading != null) heading.text = "What you brought back";
                if (sub != null) sub.text = $"CASE {c.CaseNumber:00}  ·  TOMORROW'S EVIDENCE  ·  ON THE BOARD";
                int i = 0;
                foreach (var clue in c.Clues)
                {
                    if (!p.Clues.Contains(clue.Id)) continue;
                    var card = Ui.Img("Clue" + i, _homeBody, _menu.RoundedSprite, clue.Key ? Manila : new Color(0.86f, 0.82f, 0.72f, 0.96f), sliced: true);
                    Ui.Anchor(card, new Vector2(0.5f, 0.5f), new Vector2(-662 + (i % 6) * 265, 270 - (i / 6) * 165), new Vector2(250, 155));
                    var t = Ui.Label("Text", card, _menu.font, (clue.Key ? "KEY  ·  " : "") + clue.Text, 19, TextAnchor.UpperLeft, Ink);
                    Ui.Stretch((RectTransform)t.transform);
                    ((RectTransform)t.transform).offsetMin = new Vector2(18, 14); ((RectTransform)t.transform).offsetMax = new Vector2(-18, -14);
                    t.horizontalOverflow = HorizontalWrapMode.Wrap;
                    t.verticalOverflow = VerticalWrapMode.Truncate;
                    t.resizeTextForBestFit = true; t.resizeTextMinSize = 14; t.resizeTextMaxSize = 19;
                    sb.Append(clue.Id).Append('\n');
                    i++;
                }
                if (i == 0)
                {
                    var none = Ui.Label("None", _homeBody, _menu.font, "You came back with nothing. Tomorrow is still waiting.", 34, TextAnchor.MiddleCenter, Paper);
                    Ui.Anchor((RectTransform)none.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1400, 60));
                }
                // what the evidence says (each truth with a clue in the file)
                var truths = new List<string>();
                foreach (var t in c.Truths)
                    foreach (var clue in c.Clues)
                        if (p.Clues.Contains(clue.Id) && clue.Reveals.Contains(t.Id)) { truths.Add("·  " + t.Text); break; }
                var tt = Ui.Label("Truths", _homeBody, _menu.font, string.Join("\n", truths), 26, TextAnchor.UpperLeft, WardenHud.Amber);
                Ui.Anchor((RectTransform)tt.transform, new Vector2(0.5f, 0.5f), new Vector2(-260, -300), new Vector2(1050, 200));
                tt.horizontalOverflow = HorizontalWrapMode.Wrap;
                tt.verticalOverflow = VerticalWrapMode.Truncate;
                tt.resizeTextForBestFit = true; tt.resizeTextMinSize = 16; tt.resizeTextMaxSize = 26;
                if (online) Button(_homeBody, "BACK TO THE LOBBY", true, new Vector2(620, -300), new Vector2(420, 100), ToLobby);
                else
                {
                    Button(_homeBody, "INTO TODAY", true, new Vector2(620, -255), new Vector2(380, 90), () => Begin(c.Id, FileAction.Continue));
                    Button(_homeBody, "LATER", false, new Vector2(620, -365), new Vector2(380, 80), _menu.Back);
                }
                sb.Insert(0, "evidence\n");
            }
            else
            {
                var paper = CaseDesk.Paper(c, TextOf(c.Id), p);
                if (heading != null) heading.text = "The morning after";
                if (sub != null) sub.text = $"CASE {c.CaseNumber:00}  ·  WHAT TOMORROW SAYS NOW";
                NewsPage(_homeBody, paper, new Vector2(-230, -40));
                var o = p.OutcomeId != null ? CaseDesk.FindOutcome(c, p.OutcomeId) : null;
                var sum = Ui.Label("Summary", _homeBody, _menu.font, o != null ? o.Summary : "", 26, TextAnchor.UpperLeft, Paper);
                Ui.Anchor((RectTransform)sum.transform, new Vector2(0.5f, 0.5f), new Vector2(680, 160), new Vector2(500, 260));
                sum.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (RingingCall().HasValue) Button(_homeBody, "THE PHONE IS RINGING", true, new Vector2(620, -60), new Vector2(520, 100), OpenPhone);
                if (online) Button(_homeBody, "BACK TO THE LOBBY", false, new Vector2(620, -190), new Vector2(520, 90), ToLobby);
                else Button(_homeBody, "THE DRAWER", false, new Vector2(620, -190), new Vector2(520, 90), OpenDrawer);
                sb.Append("consequence\n").Append(paper != null ? paper.Headline : "").Append('\n').Append(o?.Id);
            }
            HomeText = sb.ToString();
            // device tests (-online join CODE -online-ready): no hands on this phone, back to the lobby to get ready
            if (online && HollowLaws.Game.Perf.LaunchOptions.Has("-online-ready")) Invoke(nameof(ToLobby), 8f);
            return true;
        }

        private void ToLobby()
        {
            _menu.OpenFriends();
            _menu.Friends.ResumeRoom();
        }
    }
}
