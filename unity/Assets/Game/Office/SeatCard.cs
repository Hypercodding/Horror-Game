using System;
using HollowLaws.Game.Player;
using HollowLaws.Net;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Office
{
    /// <summary>
    /// One seat in the lobby: the Warden's portrait (rendered once by the locker room's camera), their name and role, a
    /// HOST or YOU tag, a ready light and their ping. An empty seat shows the AI Warden who will fill it as a dark
    /// silhouette; the fifth seat beyond the AI team is simply open. Texts change only when what they show changes
    /// (refreshing five times a second allocates nothing).
    /// </summary>
    public sealed class SeatCard
    {
        public const float Width = 300f, Height = 560f;

        private static readonly Color Paper = new Color(0.89f, 0.86f, 0.78f);
        private static readonly Color Faint = new Color(1f, 1f, 1f, 0.45f);
        private static readonly Color ReadyColor = new Color(0.55f, 0.9f, 0.6f);
        private static readonly Color WaitColor = new Color(0.94f, 0.42f, 0.32f);
        private static readonly Color CardColor = new Color(0.045f, 0.05f, 0.055f, 0.94f);
        private static readonly Color EmptyColor = new Color(0.03f, 0.035f, 0.04f, 0.55f);

        public readonly RectTransform Root;
        private readonly Image _card, _frame, _light, _glow;
        private readonly RawImage _portrait;
        private readonly Text _name, _role, _state, _ping, _host, _you, _initial, _change, _mode;
        private readonly RectTransform _hostTag, _youTag, _status;
        private readonly Image[] _bars = new Image[4];

        /// <summary>What it shows now: "person", "ai", "open" (tests).</summary>
        public string Kind { get; private set; } = "";
        public string ShownName => _name.text;
        public bool ShowsPortrait => _portrait.enabled && _portrait.texture != null;

        private string _lastName, _lastRole, _lastState;
        private int _lastPing = -2;
        private bool _lastReady, _lastHost, _lastYou;

        public SeatCard(RectTransform parent, int index, OfficeMenu menu, Action onTap)
        {
            Root = Ui.Img("Seat" + index, parent, menu.RoundedSprite, CardColor, sliced: true);
            _card = Root.GetComponent<Image>();
            Ui.Anchor(Root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, Height));

            // the portrait well, with the picture fading into the card at the bottom
            var well = Ui.Img("Well", Root, menu.RoundedSprite, new Color(0f, 0f, 0f, 1f), sliced: true);
            well.anchorMin = new Vector2(0f, 1f); well.anchorMax = new Vector2(1f, 1f);
            well.pivot = new Vector2(0.5f, 1f);
            well.anchoredPosition = new Vector2(0f, -10f);
            well.sizeDelta = new Vector2(-20f, 350f);
            well.gameObject.AddComponent<RectMask2D>();
            _initial = Ui.Label("Initial", well, menu.fontBold, "", 140, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.08f));
            Ui.Stretch((RectTransform)_initial.transform);
            _portrait = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            _portrait.transform.SetParent(well, false);
            Ui.Stretch((RectTransform)_portrait.transform);
            _portrait.raycastTarget = false;
            // a 256 x 320 portrait in a 280 x 350 well: same shape, no stretching
            var fade = Ui.Img("Fade", well, HudSprites.Ramp(64, false, 1.5f), CardColor);
            fade.anchorMin = Vector2.zero; fade.anchorMax = new Vector2(1f, 0.32f);
            fade.offsetMin = fade.offsetMax = Vector2.zero;
            _change = Ui.Label("Change", well, menu.font, "TAP TO CHANGE", 18, TextAnchor.LowerCenter, new Color(1f, 1f, 1f, 0.55f));
            var crt = (RectTransform)_change.transform;
            crt.anchorMin = new Vector2(0f, 0f); crt.anchorMax = new Vector2(1f, 0f);
            crt.anchoredPosition = new Vector2(0f, 26f); crt.sizeDelta = new Vector2(0f, 26f);

            _hostTag = Tag(well, menu, "HOST", WardenHud.Amber, new Color(0.08f, 0.06f, 0.03f), new Vector2(0f, 1f), new Vector2(14f, -14f), out _host);
            _youTag = Tag(well, menu, "YOU", new Color(0f, 0f, 0f, 0.6f), Paper, new Vector2(1f, 1f), new Vector2(-14f, -14f), out _you);

            _name = Line(Root, menu.fontBold, 36, Paper, -372f, 46f);
            _role = Line(Root, menu.font, 21, new Color(WardenHud.Amber.r, WardenHud.Amber.g, WardenHud.Amber.b, 0.85f), -420f, 28f);
            _mode = Line(Root, menu.font, 17, Faint, -452f, 24f);          // what the room plays: guests see the host's choice

            // the status row: a lamp and its word on the left, the ping on the right
            _status = new GameObject("Status", typeof(RectTransform)).GetComponent<RectTransform>();
            _status.SetParent(Root, false);
            _status.anchorMin = new Vector2(0f, 0f); _status.anchorMax = new Vector2(1f, 0f);
            _status.pivot = new Vector2(0.5f, 0f);
            _status.anchoredPosition = new Vector2(0f, 18f);
            _status.sizeDelta = new Vector2(-36f, 56f);
            var rule = Ui.Img("Rule", _status, null, new Color(1f, 1f, 1f, 0.08f));
            rule.anchorMin = new Vector2(0f, 1f); rule.anchorMax = new Vector2(1f, 1f);
            rule.offsetMin = new Vector2(0f, 4f); rule.offsetMax = new Vector2(0f, 6f);
            _glow = Ui.Img("Glow", _status, HudSprites.SoftDot(64), new Color(1f, 1f, 1f, 0.4f)).GetComponent<Image>();
            _glow.rectTransform.anchorMin = _glow.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _glow.rectTransform.anchoredPosition = new Vector2(12f, 0f);
            _glow.rectTransform.sizeDelta = new Vector2(64f, 64f);
            _light = Ui.Img("Light", _status, menu.DiscSprite, Color.white).GetComponent<Image>();
            _light.rectTransform.anchorMin = _light.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _light.rectTransform.anchoredPosition = new Vector2(12f, 0f);
            _light.rectTransform.sizeDelta = new Vector2(18f, 18f);
            _state = Ui.Label("State", _status, menu.fontBold, "", 22, TextAnchor.MiddleLeft, Paper);
            var srt = (RectTransform)_state.transform;
            srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(0.62f, 1f);
            srt.offsetMin = new Vector2(34f, 0f); srt.offsetMax = Vector2.zero;
            _ping = Ui.Label("Ping", _status, menu.font, "", 20, TextAnchor.MiddleRight, Faint);
            var prt = (RectTransform)_ping.transform;
            prt.anchorMin = new Vector2(0.55f, 0f); prt.anchorMax = new Vector2(1f, 1f);
            prt.offsetMin = Vector2.zero; prt.offsetMax = new Vector2(-40f, 0f);
            for (int i = 0; i < _bars.Length; i++)
            {
                var bar = Ui.Img("Bar" + i, _status, null, Faint);
                bar.anchorMin = bar.anchorMax = new Vector2(1f, 0.5f);
                bar.pivot = new Vector2(0.5f, 0f);
                bar.anchoredPosition = new Vector2(-28f + i * 8f, -11f);
                bar.sizeDelta = new Vector2(5f, 7f + i * 5f);
                _bars[i] = bar.GetComponent<Image>();
            }

            _frame = Ui.Img("Frame", Root, HudSprites.RoundedOutline(96, 28, 3f), new Color(1f, 1f, 1f, 0f), sliced: true).GetComponent<Image>();
            Ui.Stretch(_frame.rectTransform);
            if (onTap != null) { Ui.AddButton(Root, onTap); Root.GetComponent<Button>().transition = Selectable.Transition.None; }
        }

        private static Text Line(RectTransform parent, Font font, int size, Color color, float y, float h)
        {
            var t = Ui.Label("Line", parent, font, "", size, TextAnchor.MiddleCenter, color);
            var rt = (RectTransform)t.transform;
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(-24f, h);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        private static RectTransform Tag(RectTransform parent, OfficeMenu menu, string text, Color bg, Color ink, Vector2 corner, Vector2 offset, out Text label)
        {
            var tag = Ui.Img(text, parent, menu.RoundedSprite, bg, sliced: true);
            tag.anchorMin = tag.anchorMax = corner;
            tag.pivot = corner;
            tag.anchoredPosition = offset;
            tag.sizeDelta = new Vector2(text.Length * 17f + 34f, 38f);
            label = Ui.Label("Label", tag, menu.fontBold, text, 22, TextAnchor.MiddleCenter, ink);
            Ui.Stretch((RectTransform)label.transform);
            return tag;
        }

        /// <summary>The room's mode under the role ("TOMORROW'S FILES · CASE 1 · TODAY"); empty for Hollow Laws.</summary>
        public void ShowMode(string mode) => Set(_mode, mode ?? "");
        public string ModeShown => _mode.text;

        private static void Set(Text t, string s) { if (!ReferenceEquals(t.text, s) && t.text != s) t.text = s; }

        /// <summary>A person in the room.</summary>
        public void ShowPerson(string name, int character, bool host, bool you, bool ready, int pingMs, Texture portrait)
        {
            if (Kind != "person") { Kind = "person"; _card.color = CardColor; _portrait.color = Color.white; _lastName = null; _lastPing = -2; }
            if (!ReferenceEquals(_lastName, name)) { _lastName = name; Set(_name, name.ToUpperInvariant()); Set(_initial, name.Substring(0, 1).ToUpperInvariant()); }
            string role = WardenLooks.Titles[WardenLooks.ClampCharacter(character)];
            if (!ReferenceEquals(_lastRole, role)) { _lastRole = role; Set(_role, role); }
            SetPortrait(portrait);
            if (host != _lastHost || you != _lastYou || ready != _lastReady || _lastState == null)
            {
                _lastHost = host; _lastYou = you; _lastReady = ready;
                _hostTag.gameObject.SetActive(host);
                _youTag.gameObject.SetActive(you);
                _change.gameObject.SetActive(you);
                _frame.color = you ? new Color(WardenHud.Amber.r, WardenHud.Amber.g, WardenHud.Amber.b, 0.85f) : new Color(1f, 1f, 1f, 0.1f);
                string state = host ? "HOSTING" : ready ? "READY" : "NOT READY";
                _lastState = state;
                Set(_state, state);
                var c = host || ready ? ReadyColor : WaitColor;
                if (host) c = WardenHud.Amber;
                _light.color = c;
                _glow.color = new Color(c.r, c.g, c.b, 0.45f);
                _state.color = host || ready ? Paper : new Color(1f, 1f, 1f, 0.6f);
            }
            SetPing(pingMs);
            _status.gameObject.SetActive(true);
        }

        /// <summary>Every frame: a seat that is not ready breathes its lamp slowly.</summary>
        public void Tick()
        {
            if (Kind != "person" || _lastReady || _lastHost) return;
            float a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.2f);
            var g = _glow.color; g.a = 0.42f * a; _glow.color = g;
        }

        /// <summary>An AI Warden will fill this seat at the start: their silhouette and name.</summary>
        public void ShowAi(string name, int character, Texture silhouette)
        {
            if (Kind != "ai") { Kind = "ai"; _card.color = EmptyColor; _portrait.color = new Color(0.7f, 0.8f, 0.9f, 1f); _lastState = null; _lastName = null; }
            if (!ReferenceEquals(_lastName, name)) { _lastName = name; Set(_name, name.ToUpperInvariant()); Set(_initial, ""); }
            Set(_role, "AI WARDEN  ·  FILLS IN");
            _lastRole = null;
            SetPortrait(silhouette);
            _hostTag.gameObject.SetActive(false);
            _youTag.gameObject.SetActive(false);
            _change.gameObject.SetActive(false);
            _frame.color = new Color(1f, 1f, 1f, 0.05f);
            _status.gameObject.SetActive(false);
            _name.color = new Color(1f, 1f, 1f, 0.55f);
        }

        /// <summary>No AI for this seat (the AI team is four): a friend can still take it.</summary>
        public void ShowOpen()
        {
            if (Kind == "open") return;
            Kind = "open";
            _card.color = new Color(0.03f, 0.035f, 0.04f, 0.32f);
            Set(_name, "OPEN SEAT");
            Set(_role, "A FRIEND CAN STILL JOIN");
            Set(_initial, "+");
            _lastName = null; _lastRole = null; _lastState = null;
            SetPortrait(null);
            _hostTag.gameObject.SetActive(false);
            _youTag.gameObject.SetActive(false);
            _change.gameObject.SetActive(false);
            _frame.color = new Color(1f, 1f, 1f, 0.05f);
            _status.gameObject.SetActive(false);
            _name.color = new Color(1f, 1f, 1f, 0.35f);
        }

        private void SetPortrait(Texture t)
        {
            bool on = t != null;
            if (_portrait.texture != t) _portrait.texture = t;
            if (_portrait.enabled != on) _portrait.enabled = on;
            if (Kind == "person") _name.color = Paper;
        }

        private void SetPing(int ms)
        {
            int bucket = ms < 0 ? -1 : Mathf.Min(ms / 10, 99);
            if (bucket == _lastPing) return;
            _lastPing = bucket;
            Set(_ping, PingText(ms));
            int bars = ms < 0 ? 0 : ms < 80 ? 4 : ms < 150 ? 3 : ms < 250 ? 2 : 1;
            var c = ms < 0 ? Faint : ms < 150 ? new Color(0.85f, 0.9f, 0.85f, 0.9f) : ms < 250 ? WardenHud.Amber : WaitColor;
            for (int i = 0; i < _bars.Length; i++) _bars[i].color = i < bars ? c : new Color(1f, 1f, 1f, 0.15f);
        }

        private static readonly string[] PingTexts = new string[100];

        /// <summary>"60 ms", cached per 10 ms (no string per refresh).</summary>
        private static string PingText(int ms)
        {
            if (ms < 0) return "—";
            int b = Mathf.Min(ms / 10, 99);
            return PingTexts[b] ??= (b >= 99 ? "990+ ms" : (b * 10) + " ms");
        }
    }
}
