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
    /// A fallen teammate shows through walls (owner 2026-10-14: "the downed teammate should get a mark so anyone can see
    /// where he is"): a red ring on them with their name, the distance and the seconds they have left; off screen, a red
    /// arrow at the edge points the way. Only for wardens who are down (a sim fact everyone in the team would know).
    /// </summary>
    public sealed class TeamMarkers : MonoBehaviour
    {
        public SimRunner runner;
        public WardenHud hud;
        public Camera playerCamera;

        private const int Max = 4;
        private readonly RectTransform[] _ring = new RectTransform[Max], _arrow = new RectTransform[Max];
        private readonly Text[] _label = new Text[Max];
        private readonly int[] _shownKey = new int[Max];
        private static readonly Color Red = new Color(0.86f, 0.16f, 0.12f, 1f);

        private void LateUpdate()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null || hud == null || hud.Canvas == null || playerCamera == null) return;
            if (_ring[0] == null) Build();
            int k = 0;
            foreach (var p in m.Players)
            {
                if (k >= Max) break;
                if (p.Id == runner.LocalPlayerId || p.Life != LifeState.Downed) continue;
                Show(k++, m, p);
            }
            for (; k < Max; k++) { _ring[k].gameObject.SetActive(false); _arrow[k].gameObject.SetActive(false); }
        }

        private void Show(int k, Match m, HollowLaws.Sim.Model.Player p)
        {
            var world = SimSpace.ToUnity(p.Pos) + Vector3.up * 0.5f;
            var cam = playerCamera.transform;
            float dist = Vector3.Distance(cam.position, world);
            float left = p.BleedOutTicks * HollowLaws.Sim.Core.SimTime.Dt;
            int key = Mathf.RoundToInt(dist) * 1000 + Mathf.CeilToInt(left) + p.Index * 1000000;
            string text = null;                                       // rebuilt only when the metres or seconds change
            if (key != _shownKey[k]) { _shownKey[k] = key; text = $"{TeammateView.NameOf(m, p.Id).ToUpperInvariant()}  ·  {Mathf.RoundToInt(dist)} m  ·  {Mathf.CeilToInt(left)}s"; }
            var sp = playerCamera.WorldToScreenPoint(world);
            bool onScreen = sp.z > 0.2f && sp.x > 0 && sp.x < Screen.width && sp.y > 0 && sp.y < Screen.height;
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 6f);
            _ring[k].gameObject.SetActive(onScreen);
            _arrow[k].gameObject.SetActive(!onScreen);
            if (onScreen)
            {
                _ring[k].position = sp;
                _ring[k].localScale = Vector3.one * Mathf.Lerp(1.1f, 0.6f, Mathf.InverseLerp(3f, 40f, dist));
                _ring[k].GetComponent<Image>().color = new Color(Red.r, Red.g, Red.b, pulse);
                if (text != null) _label[k].text = text;
                return;
            }
            var centre = new Vector2(Screen.width, Screen.height) * 0.5f;
            var dir = new Vector2(sp.x, sp.y) - centre;
            if (sp.z < 0) dir = -dir;
            if (dir.sqrMagnitude < 1f) dir = Vector2.down;
            dir.Normalize();
            _arrow[k].position = centre + dir * Mathf.Min(Screen.width * 0.44f, Screen.height * 0.4f);
            _arrow[k].rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            _arrow[k].GetComponent<Image>().color = new Color(Red.r, Red.g, Red.b, pulse);
            if (text != null) { _label[k].text = text; _arrow[k].GetComponentInChildren<Text>().text = text; }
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
                _label[k] = Ui.Label("Label", _ring[k], hud.font, "", 24, TextAnchor.UpperCenter, Color.white);
                Ui.Anchor((RectTransform)_label[k].transform, new Vector2(0.5f, 0f), new Vector2(0, -24), new Vector2(420, 34));
                _ring[k].gameObject.SetActive(false);

                _arrow[k] = Ui.Img("DownedArrow", hud.Canvas, null, Red);
                _arrow[k].sizeDelta = new Vector2(40, 60);
                var img = _arrow[k].GetComponent<Image>();
                img.raycastTarget = false;
                img.sprite = Chevron();
                var t = Ui.Label("Label", _arrow[k], hud.font, "", 22, TextAnchor.UpperCenter, Color.white);
                Ui.Anchor((RectTransform)t.transform, new Vector2(0.5f, 0f), new Vector2(0, -26), new Vector2(420, 32));
                _arrow[k].gameObject.SetActive(false);
            }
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
