using System.Linq;
using System.Collections.Generic;
using HollowLaws.Game.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// The case panel and the map. Owner requests: "add map and list of what to do" (2026-10-13); "there should be an
    /// option to see the list at any time", "a small panel with all teammates' names showing active and inactive ones",
    /// "it's very hard to get what I have to do" (2026-10-15).
    ///   - a checklist button (top left, always there) opens the case panel: TASKS (the to-do list, the NEXT step in
    ///     plain words, How to play) and CREW (every Warden, their colour, AI or not, OK / hurt / down / lost connection /
    ///     away / left / got out). It never covers the view unless you open it; it comes up by itself for a few seconds
    ///     when an objective moves on (TASKS) or someone drops out, comes back or leaves (CREW).
    ///   - a NEXT ribbon at the top for a few seconds whenever the next step changes.
    ///   - the map (a button by Settings): a full-screen floor plan drawn from the sim's rooms, visited rooms lit, an
    ///     arrow for you. The Matron is never on the map: knowing where she is would kill the fear.
    /// Text is only set when something changed: no per-frame allocations.
    /// </summary>
    public sealed class HudPanels : MonoBehaviour
    {
        public WardenHud hud;
        public SimRunner runner;
        public Transform player;
        public MonoBehaviour objectivesSource;        // an IObjectives (and, in a case, INextStep; an ICrew beside it)
        public Sprite icMap, icPlayer, icCheck, icClose;

        public static bool AnyOpen { get; private set; }

        private IObjectives _obj;
        private INextStep _next;
        private ICrew _crew;
        private readonly List<(Image tick, Text title, Text progress)> _rows = new List<(Image, Text, Text)>();
        private readonly List<(Image dot, Text name, Text tag, Text state)> _crewRows = new List<(Image, Text, Text, Text)>();
        private int _shownVersion = -1, _shownStep = -1, _shownCrew = int.MinValue, _shownAlerts, _shownCrewCount = -1;
        private GameObject _map;
        private RectTransform _mapArea, _arrow;
        private readonly List<(Image img, int index)> _roomFills = new List<(Image, int)>();
        private int _mapFloor = -1;
        private float _scale;
        private Vector2 _origin;

        // the case panel
        private RectTransform _card, _tasksPage, _crewPage, _hitArea, _tabLine, _howTo;
        private CanvasGroup _cardGroup;
        private Text _tabTasks, _tabCrew, _nextHead, _nextLong;
        private bool _pinned, _crewTab;
        private float _showUntil;
        // the NEXT ribbon
        private CanvasGroup _ribbonGroup;
        private RectTransform _ribbonBar;
        private Text _ribbon;
        private float _ribbonUntil;
        private int _ribbonStep = -1;

        /// <summary>The case panel is open by the player's choice (tests read it).</summary>
        public bool PanelPinned => _pinned;
        /// <summary>The panel shows the crew (else the tasks).</summary>
        public bool CrewTab => _crewTab;
        /// <summary>What the NEXT ribbon says, and the fuller line in the task list (tests read them).</summary>
        public string NextStepShown => _ribbon != null ? _ribbon.text : "";
        public string NextStepLong => _nextLong != null ? _nextLong.text : "";
        public float RibbonAlpha => _ribbonGroup != null ? _ribbonGroup.alpha : 0f;
        /// <summary>A crew row as shown: "name|tag|state" (tests and screenshots).</summary>
        public string CrewRowText(int i) => i < _crewRows.Count && _crewRows[i].name.gameObject.activeSelf ? _crewRows[i].name.text + "|" + _crewRows[i].tag.text + "|" + _crewRows[i].state.text : "";
        public int CrewRowsShown { get { int n = 0; foreach (var r in _crewRows) if (r.name.gameObject.activeSelf) n++; return n; } }
        public float PanelAlpha => _cardGroup != null ? _cardGroup.alpha : 0f;

        private void Start()
        {
            _obj = objectivesSource as IObjectives;
            _next = objectivesSource as INextStep;
            _crew = objectivesSource != null ? objectivesSource.GetComponent<ICrew>() : null;
            StartCoroutine(BuildWhenReady());
        }

        private void OnDestroy() => HudLayout.PanelShown = Rect.zero;

        private System.Collections.IEnumerator BuildWhenReady()
        {
            while (hud == null || hud.Canvas == null) yield return null;   // the HUD builds its canvas in Start
            BuildPanel();
            BuildRibbon();
            hud.RoundButton("Map", hud.Canvas, new Vector2(1, 1), new Vector2(-196, -80), 96, icMap, OpenMap);
        }

        // ---------------------------------------------------------------- the case panel

        // card-local layout (canvas units, measured down from the card's top-left corner). Compact (owner QA 2026-10-16:
        // the panel covered a third of the screen) but every body line is at least 22 px on a 2400x1080 phone.
        private const float Pad = 22f, TabsTop = 8f, TabsH = 46f, RowsTop = 66f, RowH = 40f, CrewRowH = 46f, NextGap = 8f;
        private const float NextMaxH = 3 * 29f;          // three lines of the next step at most

        /// <summary>Puts r at (x, y) down from the card's top-left, w by h.</summary>
        private static void At(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
        }

        private void BuildPanel()
        {
            if (_obj == null) return;
            hud.RoundButton("Tasks", hud.Canvas, new Vector2(0, 1), new Vector2(80, -80), 96, HudSprites.Checklist(128), TogglePanel);

            _card = Ui.Img("CasePanel", hud.Canvas, hud.RoundedSprite, new Color(0.04f, 0.05f, 0.06f, 0.78f), sliced: true);
            _card.anchorMin = _card.anchorMax = Vector2.zero;            // placed by HudLayout.Panel (bottom-left origin)
            _card.pivot = new Vector2(0, 1);
            _cardGroup = _card.gameObject.AddComponent<CanvasGroup>();
            _cardGroup.alpha = 0f;
            _cardGroup.blocksRaycasts = false;
            // touches on the open panel are its own (registered); when it only shows itself for a moment, they pass
            _hitArea = Ui.Img("Hit", _card, null, new Color(0, 0, 0, 0), stretch: true);
            hud.RegisterButton(_hitArea);
            _hitArea.gameObject.SetActive(false);

            // tabs, and How to play on the same row (it sat on the sprint chevron at the panel's foot)
            _tabTasks = Tab("TASKS", Pad, 92f, () => SetTab(false));
            _tabCrew = Tab(_crew != null ? "CREW" : "", Pad + 112f, 84f, () => SetTab(true));
            _tabLine = Ui.Img("TabLine", _card, null, WardenHud.Amber);
            _howTo = Ui.Img("HowToPlay", _card, hud.RoundedSprite, new Color(1, 1, 1, 0.1f), sliced: true);
            At(_howTo, HudLayout.PanelW - Pad + 8f - 164f, TabsTop + 2f, 164f, 42f);
            var how = Ui.Label("Label", _howTo, hud.font, "How to play", 22, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.85f));
            Ui.Stretch((RectTransform)how.transform);
            Ui.AddButton(_howTo, HowToPlay);

            // TASKS: the list and the next step
            _tasksPage = Page("Tasks");
            for (int i = 0; i < _obj.Count; i++)
            {
                float y = RowsTop + RowH * i;
                var tickBg = Ui.Img("Tick" + i, _tasksPage, hud.ThinRingSprite, new Color(1, 1, 1, 0.6f));
                At(tickBg, Pad, y + 7f, 26f, 26f);
                var tick = Ui.Img("Check", tickBg, icCheck, WardenHud.Amber, inset: 0.12f).GetComponent<Image>();
                var title = Ui.Label("Title" + i, _tasksPage, hud.font, _obj.Title(i), 26, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.92f));
                At((RectTransform)title.transform, Pad + 40f, y, 330f, RowH);
                var progress = Ui.Label("Progress" + i, _tasksPage, hud.font, "", 24, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.6f));
                At((RectTransform)progress.transform, HudLayout.PanelW - Pad - 90f, y, 90f, RowH);
                _rows.Add((tick, title, progress));
            }
            if (_next != null)
            {
                float ny = RowsTop + RowH * _obj.Count + NextGap;
                _nextHead = Ui.Label("NextHead", _tasksPage, hud.font, "NEXT", 22, TextAnchor.UpperLeft, WardenHud.Amber);
                At((RectTransform)_nextHead.transform, Pad, ny + 2f, 64f, 30f);
                _nextLong = Ui.Label("Next", _tasksPage, hud.font, "", 24, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.88f));
                At((RectTransform)_nextLong.transform, Pad + 70f, ny, HudLayout.PanelW - 2f * Pad - 70f, NextMaxH);
                _nextLong.horizontalOverflow = HorizontalWrapMode.Wrap;
                _nextLong.verticalOverflow = VerticalWrapMode.Truncate;
                _nextHead.gameObject.SetActive(false);
                _nextLong.gameObject.SetActive(false);
            }

            // CREW: everyone on the case
            _crewPage = Page("Crew");
            for (int i = 0; i < HollowLaws.Sim.Match.MaxPlayers; i++)
            {
                float y = RowsTop + CrewRowH * i;
                var dot = Ui.Img("Dot" + i, _crewPage, hud.DiscSprite, Color.white).GetComponent<Image>();
                At((RectTransform)dot.transform, Pad + 3f, y + 13f, 20f, 20f);
                var name = Ui.Label("Name" + i, _crewPage, hud.font, "", 26, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.92f));
                At((RectTransform)name.transform, Pad + 40f, y, 210f, CrewRowH);
                var tag = Ui.Label("Tag" + i, _crewPage, hud.font, "", 22, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.5f));
                At((RectTransform)tag.transform, Pad + 256f, y, 56f, CrewRowH);
                var state = Ui.Label("State" + i, _crewPage, hud.font, "", 22, TextAnchor.MiddleRight, Color.white);
                At((RectTransform)state.transform, HudLayout.PanelW - Pad - 170f, y, 170f, CrewRowH);
                _crewRows.Add((dot, name, tag, state));
                dot.gameObject.SetActive(false); name.gameObject.SetActive(false); tag.gameObject.SetActive(false); state.gameObject.SetActive(false);
            }
            SetTab(false);
            // no show at the start: the briefing explains the case, then the NEXT ribbon says the first step
        }

        private Text Tab(string text, float x, float w, System.Action onClick)
        {
            var r = Ui.Img("Tab_" + text, _card, null, new Color(0, 0, 0, 0));
            At(r, x, TabsTop, w, TabsH);
            var t = Ui.Label("Label", r, hud.font, text, 24, TextAnchor.MiddleLeft, Color.white);
            Ui.Stretch((RectTransform)t.transform);
            if (text.Length > 0) Ui.AddButton(r, () => onClick());
            return t;
        }

        private RectTransform Page(string name)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(_card, false);
            Ui.Stretch(r);
            return r;
        }

        /// <summary>The checklist button: open the case panel and keep it open, or close it.</summary>
        public void TogglePanel()
        {
            _pinned = !_pinned;
            if (_pinned) SetTab(_crewTab);
            else _showUntil = 0f;
        }

        public void SetTab(bool crew)
        {
            if (_card == null) return;
            _crewTab = crew && _crew != null;
            _tasksPage.gameObject.SetActive(!_crewTab);
            _crewPage.gameObject.SetActive(_crewTab);
            _tabTasks.color = !_crewTab ? Color.white : new Color(1, 1, 1, 0.45f);
            _tabCrew.color = _crewTab ? Color.white : new Color(1, 1, 1, 0.45f);
            At(_tabLine, _crewTab ? Pad + 112f : Pad, TabsTop + TabsH - 2f, _crewTab ? 54f : 66f, 3f);
            _shownCrewCount = -1;
            Resize();
        }

        /// <summary>Height for what the page shows: the rows, and the next step only when there is one (the tutorial has none:
        /// its own card guides you, so an empty NEXT heading is never left hanging).</summary>
        private void Resize()
        {
            float h;
            if (_crewTab) { int n = _crew != null ? Mathf.Min(_crew.CrewCount, _crewRows.Count) : 0; h = RowsTop + CrewRowH * Mathf.Max(1, n) + 12f; }
            else
            {
                h = RowsTop + RowH * _obj.Count + 10f;
                if (_nextLong != null && _nextLong.gameObject.activeSelf)
                    h += NextGap + Mathf.Min(NextMaxH, Mathf.Max(29f, _nextLong.preferredHeight)) + 6f;
            }
            _card.sizeDelta = new Vector2(HudLayout.PanelW, h);
            PlaceCard();
        }

        /// <summary>The card where HudLayout says: under the checklist button, clear of the stick and its sprint chevron,
        /// right of a camera cutout. Only writes when it moved.</summary>
        private void PlaceCard()
        {
            var at = HudLayout.Panel(HudLayout.Current, _card.sizeDelta.y);
            var pos = new Vector2(at.xMin, at.yMax);
            if ((_card.anchoredPosition - pos).sqrMagnitude > 0.25f) _card.anchoredPosition = pos;
            HudLayout.PanelShown = _cardGroup.alpha > 0.02f ? at : Rect.zero;
        }

        /// <summary>The panel's rect on the canvas (bottom-left origin), for tests.</summary>
        public Rect PanelRect => _card != null ? HudLayout.Panel(HudLayout.Current, _card.sizeDelta.y) : Rect.zero;
        /// <summary>The NEXT heading shows (tests).</summary>
        public bool NextHeadingShown => _nextHead != null && _nextHead.gameObject.activeSelf;

        private void HowToPlay()
        {
            var brief = FindAnyObjectByType<HollowLaws.Game.Case.CaseBriefing>();
            if (brief != null) { _pinned = false; brief.Show(); }
        }

        private void BuildRibbon()
        {
            if (_next == null) return;
            var bar = Ui.Img("NextStep", hud.Canvas, hud.RoundedSprite, new Color(0.03f, 0.035f, 0.04f, 0.72f), sliced: true);
            Ui.Anchor(bar, new Vector2(0.5f, 1f), new Vector2(0, -HudLayout.RibbonY), new Vector2(1060, HudLayout.RibbonH));
            _ribbonBar = bar;
            _ribbonGroup = bar.gameObject.AddComponent<CanvasGroup>();
            _ribbonGroup.alpha = 0f;
            _ribbonGroup.blocksRaycasts = false;
            var head = Ui.Label("Head", bar, hud.font, "NEXT", 22, TextAnchor.MiddleLeft, WardenHud.Amber);
            Ui.Anchor((RectTransform)head.transform, new Vector2(0, 0.5f), new Vector2(64, 0), new Vector2(90, 40));
            _ribbon = Ui.Label("Text", bar, hud.font, "", 26, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.92f));
            var rt = (RectTransform)_ribbon.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(112, 0); rt.offsetMax = new Vector2(-24, 0);
            _ribbon.horizontalOverflow = HorizontalWrapMode.Wrap;
            _ribbon.resizeTextForBestFit = true; _ribbon.resizeTextMinSize = 22; _ribbon.resizeTextMaxSize = 26;   // narrower beside a cutout
        }

        private void Update()
        {
            UpdatePanel();
            UpdateRibbon();
            if (_map != null && _map.activeSelf) UpdateMap();
        }

        /// <summary>How long the panel shows itself when an objective moves on or someone drops out (then it closes itself).</summary>
        public const float AutoShowS = 5f;

        private void UpdatePanel()
        {
            if (_card == null) return;
            bool tutorial = HollowLaws.Game.Case.TutorialGuide.Active;
            // TASKS: only real progress changes the list; it comes up for a few seconds whenever an objective moves on (not
            // in the tutorial: its card already says what to do, and the panel kept covering a third of the screen)
            if (_obj.Version != _shownVersion)
            {
                if (_shownVersion >= 0 && !_pinned && !tutorial) { _showUntil = Time.time + AutoShowS; if (_crewTab) SetTab(false); }
                _shownVersion = _obj.Version;
                for (int i = 0; i < _rows.Count; i++)
                {
                    bool done = _obj.Done(i);
                    _rows[i].tick.enabled = done;
                    _rows[i].title.color = done ? new Color(1, 1, 1, 0.45f) : new Color(1, 1, 1, 0.92f);
                    _rows[i].progress.text = _obj.Progress(i);
                }
            }
            if (_next != null && _next.StepKey != _shownStep)
            {
                _shownStep = _next.StepKey;
                if (_nextLong != null)
                {
                    string text = _next.StepShown ? _next.StepLong : "";
                    _nextLong.text = text;
                    bool has = text.Length > 0;
                    _nextHead.gameObject.SetActive(has);
                    _nextLong.gameObject.SetActive(has);
                    if (!_crewTab) Resize();
                }
            }
            // CREW: someone dropped out, came back or left: the crew comes up for 6 s
            if (_crew != null)
            {
                if (_crew.CrewAlerts != _shownAlerts)
                {
                    _shownAlerts = _crew.CrewAlerts;
                    if (!_pinned && !tutorial) { _showUntil = Time.time + AutoShowS; if (!_crewTab) SetTab(true); }
                }
                int key = _crew.CrewKey;
                int count = Mathf.Min(_crew.CrewCount, _crewRows.Count);
                if (key != _shownCrew || count != _shownCrewCount)
                {
                    _shownCrew = key;
                    if (count != _shownCrewCount) { _shownCrewCount = count; Resize(); }
                    for (int i = 0; i < _crewRows.Count; i++)
                    {
                        var r = _crewRows[i];
                        bool on = i < count;
                        if (r.name.gameObject.activeSelf != on)
                        {
                            r.dot.gameObject.SetActive(on); r.name.gameObject.SetActive(on); r.tag.gameObject.SetActive(on); r.state.gameObject.SetActive(on);
                        }
                        if (!on) continue;
                        _crew.CrewRow(i, out var name, out var dot, out var state, out var stateColor, out bool ai, out bool you);
                        if (!ReferenceEquals(r.name.text, name)) r.name.text = name;
                        string tag = you ? (_crew.LocalMicOff ? "YOU · MIC OFF" : "YOU") : ai ? "AI" : "";
                        if (!ReferenceEquals(r.tag.text, tag)) r.tag.text = tag;
                        if (!ReferenceEquals(r.state.text, state)) r.state.text = state;
                        r.state.color = stateColor;
                        bool gone = state == "LEFT" || state == "GONE QUIET";
                        r.dot.color = gone ? new Color(dot.r, dot.g, dot.b, 0.3f) : dot;
                        r.name.color = gone ? new Color(1, 1, 1, 0.4f) : new Color(1, 1, 1, 0.92f);
                    }
                }
            }
            // the panel clears off the screen when nothing changes (owner: an always-on list clutters the view)
            // (never over the briefing or a clue held up to read: a show held back by them runs its full time after)
            bool held = HollowLaws.Game.Case.CaseBriefing.Open || HollowLaws.Game.Case.ClueInspect.Open;
            if (held && Time.time < _showUntil) _showUntil = Time.time + AutoShowS;
            bool want = (_pinned || Time.time < _showUntil || HollowLaws.Game.Case.CaseBoard.Open || AnyOpen) && !held;
            _cardGroup.alpha = Mathf.MoveTowards(_cardGroup.alpha, want ? 1f : 0f, Time.deltaTime * (want ? 4f : 1.5f));
            PlaceCard();
            _cardGroup.blocksRaycasts = _pinned;
            if (_hitArea.gameObject.activeSelf != _pinned) _hitArea.gameObject.SetActive(_pinned);
        }

        private void UpdateRibbon()
        {
            if (_ribbonGroup == null) return;
            if (_next.StepKey != _ribbonStep)
            {
                _ribbonStep = _next.StepKey;
                if (_next.StepShown && !ReferenceEquals(_ribbon.text, _next.StepShort))
                {
                    _ribbon.text = _next.StepShort;
                    _ribbonUntil = Time.time + 7f;
                }
            }
            // never over the briefing, the board or the open task list (which says it in full)
            bool briefing = HollowLaws.Game.Case.CaseBriefing.Open;
            if (briefing) _ribbonUntil = Mathf.Max(_ribbonUntil, Time.time + 7f);      // once the briefing closes, say it
            if (_cardGroup != null && _cardGroup.alpha > 0.05f && Time.time < _ribbonUntil) _ribbonUntil = Time.time + 4f;   // and after the panel goes
            bool blocked = briefing || HollowLaws.Game.Case.CaseBoard.Open || AnyOpen || _pinned || (_cardGroup != null && _cardGroup.alpha > 0.05f) || !_next.StepShown;   // never beside the panel
            bool want = !blocked && Time.time < _ribbonUntil;
            if (want || _ribbonGroup.alpha > 0f)
                HudLayout.Apply(_ribbonBar, HudLayout.FitTop(HudLayout.Current, HudLayout.RibbonY, HudLayout.RibbonH, 1060f, HudLayout.PanelShown), HudLayout.Current);
            _ribbonGroup.alpha = Mathf.MoveTowards(_ribbonGroup.alpha, want ? 1f : 0f, Time.deltaTime * (want ? 3f : 1.2f));
        }

        // ---------------------------------------------------------------- map

        private void OpenMap()
        {
            int floor = player != null ? Mathf.RoundToInt(player.position.y / SimSpace.FloorHeight) : 0;
            if (_map != null && floor != _mapFloor) { Destroy(_map); _map = null; _roomFills.Clear(); }
            _mapFloor = floor;
            if (_map == null) BuildMap();
            if (_map == null) return;
            _map.SetActive(true);
            AnyOpen = true;
            UpdateMap();
        }

        private void CloseMap()
        {
            _map.SetActive(false);
            AnyOpen = false;
        }

        private void BuildMap()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null) return;
            var shade = Ui.Img("Map", hud.Canvas, null, new Color(0.012f, 0.014f, 0.017f, 0.985f), stretch: true);   // solid: the map is its own screen
            shade.GetComponent<Image>().raycastTarget = true;
            _map = shade.gameObject;
            bool floors = m.Map.Rooms.Any(r => r.Floor != 0);
            var title = Ui.Label("Title", shade, hud.font, m.Map.Def.Name + (floors ? (_mapFloor == 0 ? "  ·  ground floor" : "  ·  first floor") : ""), 44, TextAnchor.MiddleLeft, Color.white);
            Ui.Anchor((RectTransform)title.transform, new Vector2(0, 1), new Vector2(380, -70), new Vector2(640, 60));
            var close = Ui.Img("Close", shade, hud.DiscSprite, WardenHud.Glass);
            Ui.Anchor(close, new Vector2(1, 1), new Vector2(-80 - HudLayout.Current.SafeRight, -80), new Vector2(96, 96));   // off a cutout
            Ui.Img("Ring", close, hud.RingSprite, new Color(1, 1, 1, 0.55f), stretch: true);
            Ui.Img("Icon", close, icClose, WardenHud.Line, inset: 0.3f);
            Ui.AddButton(close, CloseMap);

            // fit the floor plan into the screen, north up (sim Y = Unity Z)
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var r in m.Map.Rooms.Where(r => r.Floor == _mapFloor))
            {
                var rc = r.Def.Rect;
                minX = Mathf.Min(minX, rc[0]); minY = Mathf.Min(minY, rc[1]);
                maxX = Mathf.Max(maxX, rc[0] + rc[2]); maxY = Mathf.Max(maxY, rc[1] + rc[3]);
            }
            _mapArea = new GameObject("Plan", typeof(RectTransform)).GetComponent<RectTransform>();
            _mapArea.SetParent(shade, false);
            Ui.Anchor(_mapArea, new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(1400, 820));
            _scale = Mathf.Min(1400f / (maxX - minX), 820f / (maxY - minY)) * 0.92f;
            _origin = new Vector2((minX + maxX) / 2f, (minY + maxY) / 2f);

            foreach (var r in m.Map.Rooms.Where(r => r.Floor == _mapFloor))
            {
                var rc = r.Def.Rect;
                var room = Ui.Img(r.Def.Id, _mapArea, hud.RoundedSprite, new Color(1, 1, 1, 0.07f), sliced: true);
                room.anchorMin = room.anchorMax = new Vector2(0.5f, 0.5f);
                room.anchoredPosition = ToPlan(rc[0] + rc[2] / 2f, rc[1] + rc[3] / 2f);
                room.sizeDelta = new Vector2(rc[2] * _scale - 6f, rc[3] * _scale - 6f);
                room.GetComponent<Image>().pixelsPerUnitMultiplier = 3f;
                _roomFills.Add((room.GetComponent<Image>(), r.Index));
                var label = Ui.Label("Name", room, hud.font, r.Def.Name, 22, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.7f));
                Ui.Stretch((RectTransform)label.transform);
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            foreach (var d in m.Map.Doors.Where(d => !d.Backstage && (d.A.Floor == _mapFloor || d.B.Floor == _mapFloor)))
            {
                var door = Ui.Img(d.Def.Id, _mapArea, hud.RoundedSprite, WardenHud.Amber, sliced: true);
                door.anchorMin = door.anchorMax = new Vector2(0.5f, 0.5f);
                door.anchoredPosition = ToPlan(d.Def.Pos[0], d.Def.Pos[1]);
                door.sizeDelta = new Vector2(14, 14);
            }
            _arrow = Ui.Img("You", _mapArea, icPlayer, WardenHud.Amber);
            _arrow.anchorMin = _arrow.anchorMax = new Vector2(0.5f, 0.5f);
            _arrow.sizeDelta = new Vector2(44, 44);
            var legend = Ui.Label("Legend", shade, hud.font, "Lit rooms: explored     Amber: doors     Arrow: you", 24, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.5f));
            Ui.Anchor((RectTransform)legend.transform, new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(1200, 40));
            _map.SetActive(false);
        }

        private Vector2 ToPlan(float x, float y) => new Vector2((x - _origin.x) * _scale, (y - _origin.y) * _scale);

        private void UpdateMap()
        {
            if (player == null || _arrow == null) return;
            var here = SimSpace.ToSim(player.position);
            _arrow.anchoredPosition = ToPlan(here.X, here.Y);
            _arrow.localRotation = Quaternion.Euler(0, 0, -player.eulerAngles.y);
            foreach (var (img, index) in _roomFills)
                img.color = _obj != null && _obj.Visited(index) ? new Color(0.91f, 0.84f, 0.7f, 0.22f) : new Color(1, 1, 1, 0.05f);
        }
    }
}
