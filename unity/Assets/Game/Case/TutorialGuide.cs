using System.Collections.Generic;
using HollowLaws.Game.Maps;
using HollowLaws.Game.Perf;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Sim;
using HollowLaws.Sim.Model;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// The tutorial (office: TUTORIAL; build order step 5). The same Saltmarsh, one Law (salt), the Matron asleep until
    /// the lesson needs her (director.tutorial; Match.WakeEntity). A card at the top says what to do next and an amber
    /// marker sits on the thing to go to; each step ends on a real sim event (you read the clue, you marked the board,
    /// you poured the salt), so the lesson is the game itself, not a slideshow.
    /// </summary>
    public sealed class TutorialGuide : MonoBehaviour
    {
        public SimRunner runner;
        public WardenHud hud;
        public CaseView caseView;
        public Transform player;
        public Camera playerCamera;
        public Font typed;
        public AudioSource source;
        public AudioClip stepClip;

        public const string Law = "law.cannot_cross_salt";

        /// <summary>True in a tutorial match (office choice, or -tutorial on a test launch).</summary>
        public static bool Active => GameSession.Mode == GameMode.Tutorial || LaunchOptions.Has("-tutorial");

        private sealed class Step
        {
            public string Text = "";
            public System.Func<Match, Vector3?> Target = _ => null;
            public string DoneOn = "";                       // the sim event that completes it (by the local player)
            public System.Func<Match, bool> DoneWhen;        // or a condition
            public System.Action<Match> OnStart;
        }

        private readonly List<Step> _steps = new List<Step>();
        private int _index = -1;
        private Text _card, _count;
        private RectTransform _marker, _arrow, _bar;
        private CanvasGroup _group;
        private float _doneFlash;

        private void Start()
        {
            if (!Active || runner == null) { enabled = false; return; }
            runner.EventRaised += OnEvent;
            Build();
        }

        private void OnDestroy()
        {
            HudLayout.TopCardBottom = HudLayout.H;
            if (runner != null) runner.EventRaised -= OnEvent;
        }

        private static Vector3? Find(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.transform.position : (Vector3?)null;
        }

        private Vector3? NearestHide()
        {
            Vector3? best = null; float d = float.MaxValue;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("Hide_") || t.parent == null || t.parent.name != "Saltmarsh") continue;
                float dd = (t.position - player.position).sqrMagnitude;
                if (dd < d) { d = dd; best = t.position + Vector3.up * 0.8f; }
            }
            return best;
        }

        private void Build()
        {
            _steps.Add(new Step
            {
                Text = "Move with your left thumb. Drag on the right side of the screen to look around.",
                DoneWhen = m => Vector3.Distance(player.position, _start) > 3f,
            });
            _steps.Add(new Step
            {
                Text = "Walk into the reception rotunda. Doors open with the button that appears on them.",
                Target = m => SimSpace.ToUnity(m.Map.Room("room.rotunda").Center) + Vector3.up * 1.2f,
                DoneWhen = m => m.RoomOf(m.PlayerById(runner.LocalPlayerId).Pos).Id == "room.rotunda",
            });
            _steps.Add(new Step
            {
                Text = "She left something behind. Find the marked thing, look at it and tap READ.",
                Target = m => caseView != null && caseView.TryClueOf(Law, out var at) ? at : (Vector3?)null,
                DoneOn = "clue_found",
            });
            _steps.Add(new Step
            {
                Text = "The clue says salt stops her. Open the case board (top right) and mark: \"It cannot cross an unbroken line of salt.\"",
                DoneOn = "law_marked",
            });
            _steps.Add(new Step
            {
                Text = "Test it. Take salt from the bin in the linen store: look at the bin and tap TAKE SALT.",
                Target = m => Find("BinFocus"),
                DoneOn = "salt_taken",
            });
            _steps.Add(new Step
            {
                Text = "Stand in this doorway and tap POUR SALT. If salt binds her, she cannot cross the line.",
                Target = m => Find("SaltSocket_door.ward_linen"),
                DoneOn = "salt_line",
            });
            _steps.Add(new Step
            {
                Text = "She is awake now. Hide: under a bed, in a wardrobe or behind a screen. Look at it and tap HIDE.",
                Target = m => NearestHide(),
                OnStart = m => runner.Queue(x => x.WakeEntity("the lesson: she wakes")),
                DoneOn = "hid",
            });
            _steps.Add(new Step
            {
                Text = "Stay still and quiet until her steps fade. Then tap LEAVE.",
                DoneOn = "unhid",
            });
            _steps.Add(new Step
            {
                Text = "To bind her, carry the pouch of salt (her binding item) to her lair. Walk over it to pick it up.",
                Target = m => caseView != null && caseView.TryItem(out var at) ? at : (Vector3?)null,
                // carried, or already in her lair (an item lying in the lair is delivered without being picked up)
                DoneWhen = m => m.Components.Count > 0 && m.Components.TrueForAll(c => c.CarriedBy == runner.LocalPlayerId || c.Delivered),
            });
            _steps.Add(new Step
            {
                Text = "Take it to her lair: the {lair}. Stay in the room while the binding takes.",
                Target = m => SimSpace.ToUnity(m.Map.Room(m.LairRoomId).Center) + Vector3.up * 1.2f,
                DoneWhen = m => m.Entity.Bound,
            });
            _steps.Add(new Step
            {
                Text = "She is bound. Get out through the ambulance bay.",
                Target = m => SimSpace.ToUnity(m.Map.Escape.Center) + Vector3.up * 1.2f,
                DoneOn = "escaped",
            });
        }

        private Vector3 _start;

        private void Next(Match m)
        {
            _index++;
            _doneFlash = 1f;
            if (source != null && stepClip != null && _index > 0) source.PlayOneShot(stepClip, 0.6f);
            if (_index >= _steps.Count) { _group.alpha = 0f; HudLayout.TopCardBottom = HudLayout.H; return; }
            _steps[_index].OnStart?.Invoke(m);
            _card.text = _steps[_index].Text.Replace("{lair}", m.Map.Room(m.LairRoomId).Def.Name.ToLowerInvariant());
            _count.text = $"TUTORIAL  ·  STEP {_index + 1} OF {_steps.Count}";
            Debug.Log($"[Tutorial] step {_index + 1}: {_card.text}");
        }

        private void OnEvent(SimEvent e)
        {
            if (_index < 0 || _index >= _steps.Count) return;
            var s = _steps[_index];
            if (s.DoneOn.Length > 0 && e.Kind == s.DoneOn && (e.Actor == runner.LocalPlayerId || e.Kind == "law_marked")) Next(runner.Match);
        }

        private void LateUpdate()
        {
            var m = runner.Match;
            if (m == null || hud == null || hud.Canvas == null) return;
            if (_card == null) { BuildUi(); _start = player.position; Next(m); }
            if (_index >= _steps.Count) { _marker.gameObject.SetActive(false); _arrow.gameObject.SetActive(false); return; }
            var s = _steps[_index];
            if (s.DoneWhen != null && s.DoneWhen(m)) { Next(m); return; }
            _doneFlash = Mathf.MoveTowards(_doneFlash, 0f, Time.deltaTime * 1.5f);
            _card.color = Color.Lerp(Color.white, WardenHud.Amber, _doneFlash);
            PlaceCard();
            Point(s.Target(m));
        }

        /// <summary>The card sits in the free top band: beside the case panel when the player opens it (it hid the panel's
        /// counts), and steps aside altogether when there is not room for it next to the panel.</summary>
        private void PlaceCard()
        {
            var f = HudLayout.Current;
            var at = HudLayout.FitTop(f, HudLayout.TutorialY, HudLayout.TutorialH, CardW, HudLayout.PanelShown);
            bool room = at.width >= MinCardW;
            if (room) HudLayout.Apply(_bar, at, f);
            _group.alpha = Mathf.MoveTowards(_group.alpha, room ? 1f : 0f, Time.deltaTime * 4f);
            HudLayout.TopCardBottom = _group.alpha > 0.02f ? HudLayout.H - HudLayout.TutorialY - HudLayout.TutorialH * 0.5f : HudLayout.H;
        }

        private const float CardW = 1180f, MinCardW = 640f;

        /// <summary>The card's rect on the canvas while it shows (tests).</summary>
        public Rect CardRect => _bar != null && _group.alpha > 0.02f
            ? new Rect(_bar.anchoredPosition.x + HudLayout.Current.W * 0.5f - _bar.sizeDelta.x * 0.5f, HudLayout.H + _bar.anchoredPosition.y - _bar.sizeDelta.y * 0.5f, _bar.sizeDelta.x, _bar.sizeDelta.y)
            : Rect.zero;

        /// <summary>The marker sits on the target when it is on screen; otherwise an arrow at the screen edge points to it.</summary>
        private void Point(Vector3? target)
        {
            if (target == null || playerCamera == null) { _marker.gameObject.SetActive(false); _arrow.gameObject.SetActive(false); return; }
            var sp = playerCamera.WorldToScreenPoint(target.Value);
            bool onScreen = sp.z > 0.2f && sp.x > 0 && sp.x < Screen.width && sp.y > 0 && sp.y < Screen.height;
            _marker.gameObject.SetActive(onScreen);
            _arrow.gameObject.SetActive(!onScreen);
            if (onScreen)
            {
                _marker.position = sp;
                float pulse = 1f + 0.15f * Mathf.Sin(Time.time * 5f);
                _marker.localScale = Vector3.one * pulse;
                return;
            }
            var centre = new Vector2(Screen.width, Screen.height) * 0.5f;
            var dir = new Vector2(sp.x, sp.y) - centre;
            if (sp.z < 0) dir = -dir;
            if (dir.sqrMagnitude < 1f) dir = Vector2.up;
            dir.Normalize();
            var edge = centre + dir * Mathf.Min(Screen.width * 0.42f, Screen.height * 0.38f);
            _arrow.position = edge;
            _arrow.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
        }

        private void BuildUi()
        {
            var bar = Ui.Img("Tutorial", hud.Canvas, hud.RoundedSprite, new Color(0.04f, 0.045f, 0.05f, 0.86f), sliced: true);
            Ui.Anchor(bar, new Vector2(0.5f, 1f), new Vector2(0, -HudLayout.TutorialY), new Vector2(CardW, HudLayout.TutorialH));
            _bar = bar;
            _group = bar.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            // text follows the card's width (it narrows beside the case panel or a cutout)
            _count = Ui.Label("Count", bar, hud.font, "", 22, TextAnchor.UpperLeft, WardenHud.Amber);
            var cr = (RectTransform)_count.transform;
            cr.anchorMin = new Vector2(0, 1); cr.anchorMax = new Vector2(1, 1); cr.pivot = new Vector2(0.5f, 1f);
            cr.offsetMin = new Vector2(40, -41); cr.offsetMax = new Vector2(-40, -11);
            _card = Ui.Label("Text", bar, hud.font, "", 30, TextAnchor.UpperLeft, Color.white);
            var tr = (RectTransform)_card.transform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(40, 12); tr.offsetMax = new Vector2(-40, -44);
            _card.horizontalOverflow = HorizontalWrapMode.Wrap;
            _card.verticalOverflow = VerticalWrapMode.Truncate;
            _card.resizeTextForBestFit = true; _card.resizeTextMinSize = 22; _card.resizeTextMaxSize = 30;

            _marker = Ui.Img("TutorialMarker", hud.Canvas, hud.RingSprite, WardenHud.Amber);
            _marker.sizeDelta = new Vector2(110, 110);
            _marker.GetComponent<Image>().raycastTarget = false;
            var dot = Ui.Img("Dot", _marker, hud.DiscSprite, new Color(0.91f, 0.64f, 0.24f, 0.35f), inset: 0.3f);
            dot.GetComponent<Image>().raycastTarget = false;
            _arrow = Ui.Img("TutorialArrow", hud.Canvas, null, WardenHud.Amber);
            _arrow.sizeDelta = new Vector2(46, 70);
            var img = _arrow.GetComponent<Image>();
            img.raycastTarget = false;
            img.sprite = ArrowSprite();
        }

        /// <summary>A plain upward chevron, drawn once.</summary>
        private static Sprite ArrowSprite()
        {
            const int W = 46, H = 70;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float half = (H - y) / (float)H * (W / 2f);              // a triangle, point at the top
                    bool inTri = Mathf.Abs(x - W / 2f) <= half && y > H * 0.15f;
                    px[y * W + x] = inTri ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f));
        }
    }
}
