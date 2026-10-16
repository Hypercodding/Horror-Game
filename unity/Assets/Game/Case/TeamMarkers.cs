using HollowLaws.Game.Player;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using HollowLaws.Sim;
using HollowLaws.Sim.Model;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// What a team knows about its own (owner QA 2026-10-14):
    ///   a fallen teammate shows through walls: a red ring on the body with their name, the metres and the seconds they
    ///   have left; off screen, a red arrow at the edge points the way;
    ///   a teammate you can see has their name over their head (faces alone do not tell Mara from Eli in the dark),
    ///   people and AI alike (the AI marked "AI"), online and off;
    ///   beside a fallen teammate, "PULLING MARA UP" with a ring that fills over the four seconds it takes (the sim does
    ///   the revive; you only have to stay).
    /// </summary>
    public sealed class TeamMarkers : MonoBehaviour
    {
        public SimRunner runner;
        public WardenHud hud;
        public Camera playerCamera;

        private const int Max = 4;
        private readonly RectTransform[] _ring = new RectTransform[Max], _arrow = new RectTransform[Max], _tag = new RectTransform[Max];
        private readonly Text[] _label = new Text[Max], _arrowLabel = new Text[Max], _tagText = new Text[Max];
        private readonly int[] _shownKey = new int[Max];
        private RectTransform _revive;
        private Image _reviveFill;
        private Text _reviveText;
        private string _reviveName = "";
        private readonly System.Collections.Generic.Dictionary<string, string> _upper = new System.Collections.Generic.Dictionary<string, string>();
        private readonly System.Collections.Generic.Dictionary<string, string> _upperAi = new System.Collections.Generic.Dictionary<string, string>();
        private int _namesFor = -1;
        /// <summary>Fallen teammates marked this frame (a ring on screen or an arrow at the edge; tests read it).</summary>
        public int DownedMarkers { get; private set; }
        /// <summary>An off-screen downed teammate's edge label: shown, its words, upright against the HUD (tests).</summary>
        public bool ArrowLabel(int k, out string text, out bool upright)
        {
            text = ""; upright = false;
            if (k >= Max || _arrowLabel[k] == null || !_arrowLabel[k].gameObject.activeInHierarchy) return false;
            text = _arrowLabel[k].text;
            upright = Quaternion.Angle(_arrowLabel[k].transform.localRotation, Quaternion.identity) < 0.5f;
            return true;
        }
        /// <summary>The name tags shown this frame (tests read them).</summary>
        public string TagText(int k) => k < Max && _tag[k] != null && _tag[k].gameObject.activeSelf ? _tagText[k].text : "";
        private static readonly Color Red = new Color(0.86f, 0.16f, 0.12f, 1f);

        private void LateUpdate()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null || hud == null || hud.Canvas == null || playerCamera == null) return;
            if (_ring[0] == null) Build();
            int seats = runner.Net != null ? runner.Net.SlotsVersion : 0;
            if (seats != _namesFor) { _namesFor = seats; _upper.Clear(); _upperAi.Clear(); }   // a friend's name arrived or changed
            var me = m.PlayerById(runner.LocalPlayerId);
            int down = 0, tags = 0;
            HollowLaws.Sim.Model.Player helping = null;
            foreach (var p in m.Players)
            {
                // every other Warden, AI or person (owner 2026-10-15: "unable to see partner name": people were skipped);
                // one who is away or has left is out of play: nothing to mark
                if (p.Id == runner.LocalPlayerId || p.Away || p.Life == LifeState.Left) continue;
                if (p.Life == LifeState.Downed)
                {
                    bool beside = me != null && me.Active && HollowLaws.Sim.Core.Vec2.Distance(me.Pos, p.Pos) < 1.5f;
                    if (beside) helping = p;                                    // the revive banner says it all; no marker under it
                    else if (down < Max) Downed(down++, m, p);
                }
                else if (p.Active && p.HiddenIn == null && tags < Max) NameTag(tags++, m, p);
            }
            DownedMarkers = down + (helping != null ? 1 : 0);
            for (int k = down; k < Max; k++) { _ring[k].gameObject.SetActive(false); _arrow[k].gameObject.SetActive(false); _arrowLabel[k].gameObject.SetActive(false); }
            for (int k = tags; k < Max; k++) _tag[k].gameObject.SetActive(false);
            Revive(m, helping);
        }

        private Vector3 BodyAt(HollowLaws.Sim.Model.Player p) =>
            TeammateView.TryShownPosition(p.Id, out var at) ? at : SimSpace.ToUnity(p.Pos);

        private void Downed(int k, Match m, HollowLaws.Sim.Model.Player p)
        {
            var world = BodyAt(p) + Vector3.up * 0.45f;
            float dist = Vector3.Distance(playerCamera.transform.position, world);
            float left = p.BleedOutTicks * HollowLaws.Sim.Core.SimTime.Dt;
            int key = Mathf.RoundToInt(dist) * 1000 + Mathf.CeilToInt(left) + p.Index * 1000000;
            if (key != _shownKey[k])
            {
                _shownKey[k] = key;
                string text = $"{TeammateView.NameOf(m, p.Id).ToUpperInvariant()}  ·  {Mathf.RoundToInt(dist)} m  ·  {Mathf.CeilToInt(left)}s";
                _label[k].text = text;
                _arrowLabel[k].text = text;
            }
            var sp = playerCamera.WorldToScreenPoint(world);
            bool onScreen = sp.z > 0.2f && sp.x > 0 && sp.x < playerCamera.pixelWidth && sp.y > 0 && sp.y < playerCamera.pixelHeight;
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 6f);
            _ring[k].gameObject.SetActive(onScreen);
            _arrow[k].gameObject.SetActive(!onScreen);
            _arrowLabel[k].gameObject.SetActive(!onScreen);
            if (onScreen)
            {
                // never over the radio line: the ring (and its label above it) sits just above the bar instead
                float scale = Mathf.Lerp(1.1f, 0.6f, Mathf.InverseLerp(3f, 40f, dist));
                var pos = new Vector2(sp.x, sp.y);
                if (TeamRadio.TryShownBand(out var band))
                {
                    float half = 48f * scale * hud.Canvas.lossyScale.y;
                    float labelTop = (48f * scale + 64f) * hud.Canvas.lossyScale.y;
                    bool hit = pos.y - half < band.yMax && pos.y + labelTop > band.yMin && pos.x + 210f * hud.Canvas.lossyScale.x > band.xMin && pos.x - 210f * hud.Canvas.lossyScale.x < band.xMax;
                    if (hit) pos.y = band.yMax + half + 8f;
                }
                Place(_ring[k], pos);
                _ring[k].localScale = Vector3.one * scale;
                _ring[k].GetComponent<Image>().color = new Color(Red.r, Red.g, Red.b, pulse);
                return;
            }
            var centre = new Vector2(playerCamera.pixelWidth, playerCamera.pixelHeight) * 0.5f;
            var dir = new Vector2(sp.x, sp.y) - centre;
            if (sp.z < 0) dir = -dir;
            if (dir.sqrMagnitude < 1f) dir = Vector2.down;
            dir.Normalize();
            var edge = centre + dir * Mathf.Min(playerCamera.pixelWidth * 0.44f, playerCamera.pixelHeight * 0.36f);
            float px = playerCamera.pixelHeight / HudLayout.H;                       // canvas units to pixels
            edge.x = HudLayout.ClampArrowX(HudLayout.Current, HudLayout.PanelShown, edge.x / px, 210f) * px;   // the label off the controls
            float overRadio = HudLayout.RadioY + HudLayout.RadioH * 0.5f + HudLayout.Gap;      // never on the radio line
            edge.y = Mathf.Max(edge.y, (overRadio + 30f) * px);
            Place(_arrow[k], edge);
            _arrow[k].localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            // the words: their own upright object beside the arrow on the screen's inner side (as a child of the turned
            // arrow they came out at an angle, even mirrored), kept in the free middle band and under the top buttons
            const float halfW = 210f, halfH = 16f;
            float reach = 34f + Mathf.Abs(dir.x) * halfW + Mathf.Abs(dir.y) * halfH;
            var lab = edge - dir * reach * px;
            lab.x = HudLayout.ClampArrowX(HudLayout.Current, HudLayout.PanelShown, lab.x / px, halfW) * px;
            lab.y = Mathf.Clamp(lab.y / px, overRadio + halfH, HudLayout.H - 128f - HudLayout.Gap - halfH) * px;
            var lr = (RectTransform)_arrowLabel[k].transform;
            Place(lr, lab);
            lr.localRotation = Quaternion.identity;
            _arrow[k].GetComponent<Image>().color = new Color(Red.r, Red.g, Red.b, pulse);
        }

        private void NameTag(int k, Match m, HollowLaws.Sim.Model.Player p)
        {
            var head = BodyAt(p) + Vector3.up * 2.05f;
            var cam = playerCamera.transform.position;
            float dist = Vector3.Distance(cam, head);
            var sp = playerCamera.WorldToScreenPoint(head);
            bool show = dist < 16f && sp.z > 0.2f && sp.x > 0 && sp.x < playerCamera.pixelWidth && sp.y > 0 && sp.y < playerCamera.pixelHeight
                        && !Physics.Linecast(cam, head - (head - cam).normalized * 0.4f, ~0, QueryTriggerInteraction.Ignore);
            _tag[k].gameObject.SetActive(show);
            if (!show) return;
            Place(_tag[k], sp);
            // the AI wear a small mark so a person is never mistaken for one (cached per id and AI-ness: no garbage)
            var cache = p.IsBot ? _upperAi : _upper;
            if (!cache.TryGetValue(p.Id, out var nm)) cache[p.Id] = nm = TeammateView.NameOf(m, p.Id).ToUpperInvariant() + (p.IsBot ? "  ·  AI" : "");
            if (!ReferenceEquals(_tagText[k].text, nm)) _tagText[k].text = nm;
            _tagText[k].color = new Color(WardenHud.Amber.r, WardenHud.Amber.g, WardenHud.Amber.b, Mathf.InverseLerp(16f, 6f, dist) * 0.9f);
        }

        /// <summary>A screen point (the camera's pixels) onto the HUD canvas, whether it overlays the screen or is drawn by
        /// a camera (screenshots render the HUD through the camera).</summary>
        private Canvas _canvas;

        private void Place(RectTransform r, Vector2 screen)
        {
            if (_canvas == null) _canvas = hud.Canvas.GetComponent<Canvas>();
            var canvas = _canvas;
            if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay) { r.position = screen; return; }
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(hud.Canvas, screen, canvas.worldCamera, out var world)) r.position = world;
        }

        private void Revive(Match m, HollowLaws.Sim.Model.Player p)
        {
            _revive.gameObject.SetActive(p != null);
            if (p == null) return;
            string name = TeammateView.NameOf(m, p.Id).ToUpperInvariant();
            if (name != _reviveName) { _reviveName = name; _reviveText.text = $"PULLING {name} UP  ·  stay with them"; }
            _reviveFill.fillAmount = p.ReviveProgressTicks / (float)HollowLaws.Sim.Core.SimTime.Seconds(4);
        }

        private void Build()
        {
            for (int k = 0; k < Max; k++)
            {
                _ring[k] = Ui.Img("DownedMarker", hud.Canvas, hud.RingSprite, Red);
                _ring[k].sizeDelta = new Vector2(96, 96);
                _ring[k].GetComponent<Image>().raycastTarget = false;
                var cross = Ui.Label("Cross", _ring[k], hud.font, "+", 64, TextAnchor.MiddleCenter, Red);
                Ui.Stretch((RectTransform)cross.transform);
                _label[k] = Ui.Label("Label", _ring[k], hud.font, "", 24, TextAnchor.LowerCenter, Color.white);
                Ui.Anchor((RectTransform)_label[k].transform, new Vector2(0.5f, 1f), new Vector2(0, 30), new Vector2(420, 34));   // above the ring
                _ring[k].gameObject.SetActive(false);

                _arrow[k] = Ui.Img("DownedArrow", hud.Canvas, null, Red);
                _arrow[k].sizeDelta = new Vector2(40, 60);
                var img = _arrow[k].GetComponent<Image>();
                img.raycastTarget = false;
                img.sprite = Chevron();
                _arrowLabel[k] = Ui.Label("DownedArrowLabel", hud.Canvas, hud.font, "", 22, TextAnchor.MiddleCenter, Color.white);
                ((RectTransform)_arrowLabel[k].transform).sizeDelta = new Vector2(420, 32);
                _arrowLabel[k].gameObject.SetActive(false);
                _arrow[k].gameObject.SetActive(false);

                _tag[k] = new GameObject("NameTag", typeof(RectTransform)).GetComponent<RectTransform>();
                _tag[k].SetParent(hud.Canvas, false);
                _tag[k].sizeDelta = new Vector2(220, 34);
                _tagText[k] = Ui.Label("Name", _tag[k], hud.font, "", 22, TextAnchor.MiddleCenter, WardenHud.Amber);
                Ui.Stretch((RectTransform)_tagText[k].transform);
                _tagText[k].raycastTarget = false;
                _tag[k].gameObject.SetActive(false);
            }
            _revive = Ui.Img("Revive", hud.Canvas, hud.RoundedSprite, new Color(0.05f, 0.03f, 0.03f, 0.8f), sliced: true);
            Ui.Anchor(_revive, new Vector2(0.5f, 0f), new Vector2(0, HudLayout.ReviveY), new Vector2(560, HudLayout.ReviveH));
            var ringBg = Ui.Img("RingBg", _revive, hud.RingSprite, new Color(1, 1, 1, 0.25f));
            Ui.Anchor(ringBg, new Vector2(0, 0.5f), new Vector2(50, 0), new Vector2(58, 58));
            _reviveFill = Ui.Img("Fill", ringBg, hud.RingSprite, Red, stretch: true).GetComponent<Image>();
            _reviveFill.type = Image.Type.Filled;
            _reviveFill.fillMethod = Image.FillMethod.Radial360;
            _reviveFill.fillOrigin = (int)Image.Origin360.Top;
            _reviveText = Ui.Label("Text", _revive, hud.font, "", 26, TextAnchor.MiddleLeft, Color.white);
            Ui.Anchor((RectTransform)_reviveText.transform, new Vector2(0, 0.5f), new Vector2(330, 0), new Vector2(460, 60));
            _revive.gameObject.SetActive(false);
        }

        private static Sprite _chevron;

        private static Sprite Chevron()
        {
            if (_chevron != null) return _chevron;
            const int W = 40, H = 60;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float half = (H - y) / (float)H * (W / 2f);
                    px[y * W + x] = Mathf.Abs(x - W / 2f) <= half && y > H * 0.15f ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return _chevron = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f));
        }
    }
}
