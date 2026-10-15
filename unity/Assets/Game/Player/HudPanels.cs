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
        private Text _tabTasks, _tabCrew, _header, _nextLong;
        private bool _pinned, _crewTab;
        private float _showUntil;
        // the NEXT ribbon
        private CanvasGroup _ribbonGroup;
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

        private System.Collections.IEnumerator BuildWhenReady()
        {
            while (hud == null || hud.Canvas == null) yield return null;   // the HUD builds its canvas in Start
            BuildPanel();
            BuildRibbon();
            hud.RoundButton("Map", hud.Canvas, new Vector2(1, 1), new Vector2(-196, -80), 96, icMap, OpenMap);
        }

        // ---------------------------------------------------------------- the case panel

        private const float CardW = 560f, RowH = 46f, CrewRowH = 52f, TopY = -86f;

        private void BuildPanel()
        {
            if (_obj == null) return;
            hud.RoundButton("Tasks", hud.Canvas, new Vector2(0, 1), new Vector2(80, -80), 96, HudSprites.Checklist(128), TogglePanel);

            _card = Ui.Img("CasePanel", hud.Canvas, hud.RoundedSprite, new Color(0.04f, 0.05f, 0.06f, 0.74f), sliced: true);
            _card.anchorMin = _card.anchorMax = new Vector2(0, 1);
            _card.pivot = new Vector2(0, 1);
            _card.anchoredPosition = new Vector2(146, -30);
            _cardGroup = _card.gameObject.AddComponent<CanvasGroup>();
            _cardGroup.alpha = 0f;
            _cardGroup.blocksRaycasts = false;
            // touches on the open panel are its own (registered); when it only shows itself for a moment, they pass
            _hitArea = Ui.Img("Hit", _card, null, new Color(0, 0, 0, 0), stretch: true);
            hud.RegisterButton(_hitArea);
            _hitArea.gameObject.SetActive(false);

            // tabs
            _tabTasks = Tab("TASKS", 26f, () => SetTab(false));
            _tabCrew = Tab(_crew != null ? "CREW" : "", 166f, () => SetTab(true));
            _tabLine = Ui.Img("TabLine", _card, null, WardenHud.Amber);
            _tabLine.anchorMin = _tabLine.anchorMax = new Vector2(0, 1);
            _tabLine.pivot = new Vector2(0, 0.5f);
            _tabLine.sizeDelta = new Vector2(96, 3);
            _header = Ui.Label("Header", _card, hud.font, _obj.Header, 20, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.4f));
            Ui.Anchor((RectTransform)_header.transform, new Vector2(1, 1), new Vector2(-150, -34), new Vector2(270, 30));

            // TASKS: the list, the next step, how to play
            _tasksPage = Page("Tasks");
            for (int i = 0; i < _obj.Count; i++)
            {
                float y = TopY - RowH * i;
                var tickBg = Ui.Img("Tick" + i, _tasksPage, hud.ThinRingSprite, new Color(1, 1, 1, 0.6f));
                Ui.Anchor(tickBg, new Vector2(0, 1), new Vector2(42, y), new Vector2(28, 28));
                var tick = Ui.Img("Check", tickBg, icCheck, WardenHud.Amber, inset: 0.12f).GetComponent<Image>();
                var title = Ui.Label("Title" + i, _tasksPage, hud.font, _obj.Title(i), 28, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.92f));
                Ui.Anchor((RectTransform)title.transform, new Vector2(0, 1), new Vector2(230, y), new Vector2(320, 40));
                var progress = Ui.Label("Progress" + i, _tasksPage, hud.font, "", 26, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.55f));
                Ui.Anchor((RectTransform)progress.transform, new Vector2(1, 1), new Vector2(-62, y), new Vector2(100, 40));
                _rows.Add((tick, title, progress));
            }
            float ny = TopY - RowH * _obj.Count - 6f;
            if (_next != null)
            {
                var nextHead = Ui.Label("NextHead", _tasksPage, hud.font, "NEXT", 22, TextAnchor.UpperLeft, WardenHud.Amber);
                Ui.Anchor((RectTransform)nextHead.transform, new Vector2(0, 1), new Vector2(84, ny - 4), new Vector2(120, 30));
                _nextLong = Ui.Label("Next", _tasksPage, hud.font, "", 24, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.88f));
                Ui.Anchor((RectTransform)_nextLong.transform, new Vector2(0, 1), new Vector2(278, ny - 92), new Vector2(500, 120));
                _nextLong.horizontalOverflow = HorizontalWrapMode.Wrap;
                _nextLong.verticalOverflow = VerticalWrapMode.Truncate;
                _nextLong.lineSpacing = 1.05f;
                _howTo = Ui.Img("HowToPlay", _tasksPage, hud.RoundedSprite, new Color(1, 1, 1, 0.08f), sliced: true);
                Ui.Anchor(_howTo, new Vector2(0, 1), new Vector2(148, ny - 184), new Vector2(240, 54));
                var how = Ui.Label("Label", _howTo, hud.font, "How to play", 24, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.8f));
                Ui.Stretch((RectTransform)how.transform);
                Ui.AddButton(_howTo, HowToPlay);
            }

            // CREW: everyone on the case
            _crewPage = Page("Crew");
            for (int i = 0; i < HollowLaws.Sim.Match.MaxPlayers; i++)
            {
                float y = TopY - CrewRowH * i;
                var dot = Ui.Img("Dot" + i, _crewPage, hud.DiscSprite, Color.white).GetComponent<Image>();
                Ui.Anchor((RectTransform)dot.transform, new Vector2(0, 1), new Vector2(42, y), new Vector2(20, 20));
                var name = Ui.Label("Name" + i, _crewPage, hud.font, "", 28, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.92f));
                Ui.Anchor((RectTransform)name.transform, new Vector2(0, 1), new Vector2(200, y), new Vector2(280, 40));
                var tag = Ui.Label("Tag" + i, _crewPage, hud.font, "", 20, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.45f));
                Ui.Anchor((RectTransform)tag.transform, new Vector2(0, 1), new Vector2(375, y), new Vector2(70, 30));
                var state = Ui.Label("State" + i, _crewPage, hud.font, "", 22, TextAnchor.MiddleRight, Color.white);
                Ui.Anchor((RectTransform)state.transform, new Vector2(1, 1), new Vector2(-104, y), new Vector2(190, 36));
                _crewRows.Add((dot, name, tag, state));
                dot.gameObject.SetActive(false); name.gameObject.SetActive(false); tag.gameObject.SetActive(false); state.gameObject.SetActive(false);
            }
            SetTab(false);
            _showUntil = Time.time + 10f;                                   // at the start: what the case is about
        }

        private Text Tab(string text, float x, System.Action onClick)
        {
            var r = Ui.Img("Tab_" + text, _card, null, new Color(0, 0, 0, 0));
            Ui.Anchor(r, new Vector2(0, 1), new Vector2(x + 60, -34), new Vector2(130, 50));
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
            _tabLine.anchoredPosition = new Vector2(_crewTab ? 166f : 26f, -58f);
            _shownCrewCount = -1;
            Resize();
        }

        private void Resize()
        {
            float h;
            if (_crewTab) { int n = _crew != null ? Mathf.Min(_crew.CrewCount, _crewRows.Count) : 0; h = -TopY + CrewRowH * Mathf.Max(1, n) - 14f; }
            else h = -TopY + RowH * _obj.Count + (_next != null ? 216f : 0f) - 14f;
            _card.sizeDelta = new Vector2(CardW, h);
        }

        private void HowToPlay()
        {
            var brief = FindAnyObjectByType<HollowLaws.Game.Case.CaseBriefing>();
            if (brief != null) { _pinned = false; brief.Show(); }
        }

        private void BuildRibbon()
        {
            if (_next == null) return;
            var bar = Ui.Img("NextStep", hud.Canvas, hud.RoundedSprite, new Color(0.03f, 0.035f, 0.04f, 0.72f), sliced: true);
            Ui.Anchor(bar, new Vector2(0.5f, 1f), new Vector2(0, -100), new Vector2(1060, 64));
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
        }

        private void Update()
        {
            UpdatePanel();
            UpdateRibbon();
            if (_map != null && _map.activeSelf) UpdateMap();
        }

        private void UpdatePanel()
        {
            if (_card == null) return;
            // TASKS: only real progress changes the list; it comes up for 8 s whenever an objective moves on
            if (_obj.Version != _shownVersion)
            {
                if (_shownVersion >= 0 && !_pinned) { _showUntil = Time.time + 8f; if (_crewTab) SetTab(false); }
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
                if (_nextLong != null) _nextLong.text = _next.StepShown ? _next.StepLong : "";
            }
            // CREW: someone dropped out, came back or left: the crew comes up for 6 s
            if (_crew != null)
            {
                if (_crew.CrewAlerts != _shownAlerts)
                {
                    _shownAlerts = _crew.CrewAlerts;
                    if (!_pinned) { _showUntil = Time.time + 6f; if (!_crewTab) SetTab(true); }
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
                        string tag = you ? "YOU" : ai ? "AI" : "";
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
            bool want = (_pinned || Time.time < _showUntil || HollowLaws.Game.Case.CaseBoard.Open || AnyOpen) && !HollowLaws.Game.Case.CaseBriefing.Open;
            _cardGroup.alpha = Mathf.MoveTowards(_cardGroup.alpha, want ? 1f : 0f, Time.deltaTime * (want ? 4f : 0.8f));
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
            Ui.Anchor(close, new Vector2(1, 1), new Vector2(-80, -80), new Vector2(96, 96));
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
