using System.Linq;
using System.Collections.Generic;
using HollowLaws.Game.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// The to-do list (top left, always visible, ticks off as you go) and the map (a button by Settings opens a full-screen
    /// floor plan drawn from the sim's rooms: visited rooms lit, the rest dim, an arrow for you). The Matron is never on
    /// the map: knowing where she is would kill the fear. Owner request 2026-10-13: "add map and list of what to do".
    /// </summary>
    public sealed class HudPanels : MonoBehaviour
    {
        public WardenHud hud;
        public SimRunner runner;
        public Transform player;
        public MonoBehaviour objectivesSource;        // an IObjectives
        public Sprite icMap, icPlayer, icCheck, icClose;

        public static bool AnyOpen { get; private set; }

        private IObjectives _obj;
        private Text _header;
        private readonly List<(Image tick, Text title, Text progress)> _rows = new List<(Image, Text, Text)>();
        private int _shownVersion = -1;
        private GameObject _map;
        private RectTransform _mapArea, _arrow;
        private readonly List<(Image img, int index)> _roomFills = new List<(Image, int)>();
        private int _mapFloor = -1;
        private float _scale;
        private Vector2 _origin;

        private void Start()
        {
            _obj = objectivesSource as IObjectives;
            StartCoroutine(BuildWhenReady());
        }

        private System.Collections.IEnumerator BuildWhenReady()
        {
            while (hud == null || hud.Canvas == null) yield return null;   // the HUD builds its canvas in Start
            BuildObjectives();
            hud.RoundButton("Map", hud.Canvas, new Vector2(1, 1), new Vector2(-196, -80), 96, icMap, OpenMap);
        }

        // ---------------------------------------------------------------- objectives

        private void BuildObjectives()
        {
            if (_obj == null) return;
            var card = Ui.Img("Objectives", hud.Canvas, hud.RoundedSprite, new Color(0.04f, 0.05f, 0.06f, 0.45f), sliced: true);
            card.anchorMin = card.anchorMax = new Vector2(0, 1);
            card.pivot = new Vector2(0, 1);
            card.anchoredPosition = new Vector2(36, -30);
            card.sizeDelta = new Vector2(450, 64 + 46 * _obj.Count);
            _objGroup = card.gameObject.AddComponent<CanvasGroup>();
            _objGroup.blocksRaycasts = false;
            _showObjectivesUntil = Time.time + 10f;
            _header = Ui.Label("Header", card, hud.font, _obj.Header, 22, TextAnchor.MiddleLeft, WardenHud.Amber);
            Ui.Anchor((RectTransform)_header.transform, new Vector2(0, 1), new Vector2(215, -30), new Vector2(370, 30));
            for (int i = 0; i < _obj.Count; i++)
            {
                float y = -74 - 46 * i;
                var tickBg = Ui.Img("Tick" + i, card, hud.ThinRingSprite, new Color(1, 1, 1, 0.6f));
                Ui.Anchor(tickBg, new Vector2(0, 1), new Vector2(46, y), new Vector2(28, 28));
                var tick = Ui.Img("Check", tickBg, icCheck, WardenHud.Amber, inset: 0.12f).GetComponent<Image>();
                var title = Ui.Label("Title" + i, card, hud.font, _obj.Title(i), 28, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.92f));
                Ui.Anchor((RectTransform)title.transform, new Vector2(0, 1), new Vector2(234, y), new Vector2(300, 40));
                var progress = Ui.Label("Progress" + i, card, hud.font, "", 26, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.55f));
                Ui.Anchor((RectTransform)progress.transform, new Vector2(1, 1), new Vector2(-60, y), new Vector2(100, 40));
                _rows.Add((tick, title, progress));
            }
        }

        private CanvasGroup _objGroup;
        private float _showObjectivesUntil;

        private void Update()
        {
            // the list clears off the screen when nothing changes (owner: an always-on list clutters the view); it comes
            // back for 8 s whenever an objective moves on, and while the case board or the map is open
            if (_objGroup != null)
            {
                bool want = Time.time < _showObjectivesUntil || HollowLaws.Game.Case.CaseBoard.Open || AnyOpen;
                _objGroup.alpha = Mathf.MoveTowards(_objGroup.alpha, want ? 1f : 0f, Time.deltaTime * (want ? 4f : 0.8f));
            }
            if (_obj != null && _rows.Count > 0 && _obj.Version != _shownVersion)
            {
                if (_shownVersion >= 0) _showObjectivesUntil = Time.time + 8f;
                _shownVersion = _obj.Version;
                for (int i = 0; i < _rows.Count; i++)
                {
                    bool done = _obj.Done(i);
                    _rows[i].tick.enabled = done;
                    _rows[i].title.color = done ? new Color(1, 1, 1, 0.45f) : new Color(1, 1, 1, 0.92f);
                    _rows[i].progress.text = _obj.Progress(i);
                }
            }
            if (_map != null && _map.activeSelf) UpdateMap();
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
