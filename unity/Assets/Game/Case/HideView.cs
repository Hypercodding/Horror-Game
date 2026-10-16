using System.Collections.Generic;
using HollowLaws.Game.Player;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Model;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// Hiding (owner 2026-10-14: "there are things to hide in"; research: Alien: Isolation lockers, Outlast beds). Near a
    /// hiding place a HIDE button appears; the sim decides (Match.Hide: close enough; if she saw you go in, she will open
    /// it). Hidden, your view goes where your body went: low under a bed, through the slats of a wardrobe door, over the
    /// rim of a tub, behind a ward screen. LEAVE brings you out; if she opens your hiding place you are dragged out.
    /// </summary>
    public sealed class HideView : MonoBehaviour
    {
        public SimRunner runner;
        public WardenHud hud;
        public Transform player;
        public Camera playerCamera;
        public Sprite icHide, icLeave;
        public AudioSource source;
        public AudioClip enterClip, pulledOutClip;

        private sealed class Spot { public string Id = "", Type = ""; public Vector3 Pos, Out; public int Floor; }
        private readonly List<Spot> _spots = new List<Spot>();
        private RectTransform _button;
        private Image _icon;
        private Text _label;
        private CanvasGroup _group;
        private Spot _near, _in;
        private Vector3 _camLocalPos;
        private Quaternion _camLocalRot;
        private Image _slits;
        private float _alpha;

        private void Start()
        {
            if (runner != null) runner.EventRaised += OnEvent;
        }

        private void OnDestroy()
        {
            if (runner != null) runner.EventRaised -= OnEvent;
        }

        private void BuildSpots()
        {
            var m = runner.Match;
            foreach (var room in m.Map.Rooms)
                foreach (var h in room.Def.Hides)
                {
                    var pos = SimSpace.ToUnity(new HollowLaws.Sim.Core.Vec2(h.Pos[0], h.Pos[1], room.Floor));
                    var outDir = SimSpace.ToUnity(room.Center) - pos; outDir.y = 0f;
                    _spots.Add(new Spot { Id = h.Id, Type = h.Type, Pos = pos, Out = outDir.sqrMagnitude > 0.01f ? outDir.normalized : Vector3.forward, Floor = room.Floor });
                }
        }

        private void LateUpdate()
        {
            if (runner == null || runner.Match == null) return;
            if (_spots.Count == 0) BuildSpots();
            if (_button == null && hud != null && hud.Canvas != null) BuildButton();
            if (_button == null) return;
            _near = null;
            if (_in == null)
            {
                // only a hiding place you face and can see (owner: prompts showed through walls)
                float best = float.MaxValue;
                foreach (var s in _spots)
                {
                    var d = s.Pos - player.position; d.y = 0f;
                    if (Mathf.Abs(s.Pos.y - player.position.y) > 1.5f || d.magnitude > 1.7f || d.magnitude >= best) continue;
                    if (!WorldPrompt.Sees(playerCamera, Focus(s), 2.8f, 45f, 0.8f)) continue;
                    best = d.magnitude; _near = s;
                }
            }
            bool show = (_near != null || _in != null) && !hud.SettingsOpen;
            if (_in != null) Ui.Anchor(_button, new Vector2(1f, 0.5f), new Vector2(-330f - HudLayout.Current.SafeRight, -170f), new Vector2(150, 150));   // LEAVE: a fixed place
            else if (_near != null) show &= WorldPrompt.Place(_button, playerCamera, Focus(_near), hud.DoorPrompt);
            _alpha = Mathf.MoveTowards(_alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            _group.alpha = _alpha;
            _group.blocksRaycasts = _alpha > 0.5f;
            _icon.sprite = _in != null ? icLeave : icHide;
            _label.text = _in != null ? "LEAVE" : "HIDE";
            if (_in != null) HoldView();
            // the sim is the truth: out of hiding there (pulled out while away, a rejoin that missed the event), out here too
            var me = runner.Match.PlayerById(runner.LocalPlayerId);
            if (_in != null && me != null && me.HiddenIn == null) { if ((_outOfSync += Time.unscaledDeltaTime) > 0.75f) Leave(false); }
            else _outOfSync = 0f;
        }

        private float _outOfSync;

        private void BuildButton()
        {
            _button = Ui.Img("HidePrompt", hud.Canvas, hud.DiscSprite, WardenHud.Glass);
            Ui.Anchor(_button, new Vector2(1f, 0.5f), new Vector2(-330f - HudLayout.Current.SafeRight, -170f), new Vector2(150, 150));
            _group = _button.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            Ui.Img("Ring", _button, hud.RingSprite, new Color(1, 1, 1, 0.75f), stretch: true);
            _icon = Ui.Img("Icon", _button, icHide, WardenHud.Line, inset: 0.26f).GetComponent<Image>();
            _label = Ui.Label("Label", _button, hud.font, "HIDE", 28, TextAnchor.UpperCenter, WardenHud.Amber);
            Ui.Anchor((RectTransform)_label.transform, new Vector2(0.5f, 0f), new Vector2(0, -28), new Vector2(240, 38));
            Ui.AddButton(_button, Tap);
            hud.RegisterButton(_button);
        }

        private void Tap()
        {
            string me = runner.LocalPlayerId;
            if (_in != null) { runner.Command(new MatchCommand(CommandKind.Unhide, me)); Haptics.Tap(); return; }
            if (_near == null) return;
            runner.Command(new MatchCommand(CommandKind.Hide, me, _near.Id));
            Haptics.Tap();
        }

        private void OnEvent(SimEvent e)
        {
            string me = runner.LocalPlayerId;
            if (e.Kind == "hid" && e.Actor == me) Enter(_spots.Find(s => s.Id == e.Detail));
            else if (e.Kind == "unhid" && e.Actor == me) Leave(false);
            else if (e.Kind == "hide_checked" && _in != null && e.Detail == _in.Id) Leave(true);
        }

        // ---------------------------------------------------------------- in and out

        private void Enter(Spot s)
        {
            if (s == null) return;
            _in = s;
            var controller = player.GetComponent<WardenController>();
            if (controller != null) controller.enabled = false;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.position = new Vector3(s.Pos.x, s.Pos.y + 0.02f, s.Pos.z);
            _camLocalPos = playerCamera.transform.localPosition;
            _camLocalRot = playerCamera.transform.localRotation;
            if (source != null && enterClip != null) source.PlayOneShot(enterClip, 0.8f);
            if (IsBox(s.Type)) Slits(true);
        }

        /// <summary>Where the HIDE button sits on the thing: the bed's edge, the wardrobe door, the tub's rim, the screen.</summary>
        private static Vector3 Focus(Spot s) => s.Pos + Vector3.up * (s.Type == "bed" ? 0.55f : s.Type == "tub" ? 0.6f : 1.1f) + s.Out * 0.45f;

        private static bool IsBox(string type) => type == "closet" || type == "cabinet";

        /// <summary>Where your eyes are in each kind of hiding place, looking out into the room (a slow, held breath).</summary>
        private void HoldView()
        {
            var s = _in;
            float t = Time.time;
            Vector3 eye; float pitch = 0f;
            switch (s.Type)
            {
                case "bed": eye = s.Pos + Vector3.up * 0.28f; pitch = -2f; break;
                case "tub": eye = s.Pos + Vector3.up * 0.62f; pitch = 4f; break;
                case "curtain": eye = s.Pos + Vector3.up * 1.45f - s.Out * 0.35f; break;
                default: eye = s.Pos + Vector3.up * 1.52f - s.Out * 0.05f; break;     // wardrobe / locker: at the slats
            }
            eye += new Vector3(0f, Mathf.Sin(t * 1.1f) * 0.006f, 0f);
            float sway = Mathf.Sin(t * 0.3f) * 8f;
            playerCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(s.Out) * Quaternion.Euler(pitch, sway, 0f));
        }

        private void Leave(bool pulled)
        {
            var s = _in;
            if (s == null) return;
            _in = null;
            Slits(false);
            playerCamera.transform.localPosition = _camLocalPos;
            playerCamera.transform.localRotation = _camLocalRot;
            player.position = new Vector3(s.Pos.x, s.Pos.y + 0.05f, s.Pos.z) + s.Out * 1.3f;
            player.rotation = Quaternion.LookRotation(pulled ? -s.Out : s.Out);
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;
            var controller = player.GetComponent<WardenController>();
            if (controller != null) controller.enabled = true;
            if (pulled)
            {
                if (source != null && pulledOutClip != null) source.PlayOneShot(pulledOutClip, 1f);
                Haptics.Heavy();
            }
        }

        /// <summary>Looking out through a wardrobe door: black with three thin horizontal gaps.</summary>
        private void Slits(bool on)
        {
            if (_slits == null && on)
            {
                var go = new GameObject("Slits", typeof(Canvas));
                var c = go.GetComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = 6;
                _slits = new GameObject("Mask", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                _slits.transform.SetParent(go.transform, false);
                var r = (RectTransform)_slits.transform;
                r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
                _slits.raycastTarget = false;
                _slits.color = Color.black;          // an Alpha8 sprite tints white: the slats must be black
                const int W = 8, H = 256;
                var tex = new Texture2D(W, H, TextureFormat.Alpha8, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[W * H];
                for (int y = 0; y < H; y++)
                {
                    float v = y / (float)H;
                    bool gap = (v > 0.36f && v < 0.43f) || (v > 0.49f && v < 0.56f) || (v > 0.62f && v < 0.69f);
                    byte a = (byte)(gap ? 40 : 250);
                    for (int x = 0; x < W; x++) px[y * W + x] = new Color32(0, 0, 0, a);
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _slits.sprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f));
            }
            if (_slits != null) _slits.transform.parent.gameObject.SetActive(on);
        }
    }
}
