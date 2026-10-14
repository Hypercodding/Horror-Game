using System;
using System.Collections.Generic;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Sim;
using HollowLaws.Sim.Model;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// A Warden's own counters in the world (owner 2026-10-14: "salt on a door, but there is no salt and I can't spread
    /// it; what is the use case?"). The salt bin in the linen store, every doorway with a salt socket, the candles in the
    /// matron's office and the solarium, the call bell in the rotunda, the two valves in the hydro baths. Near one, a
    /// button says what you can do (TAKE SALT, POUR SALT, LIGHT CANDLES, RING BELL, OPEN VALVE); the sim decides
    /// (Match.UseCounter). What the building shows follows the sim's world state, so a bot's salt line or a valve that
    /// runs dry looks the same as your own. Presentation only.
    /// </summary>
    public sealed class CounterView : MonoBehaviour
    {
        [Serializable]
        public sealed class Fixture
        {
            public string kind = "", target = "";
            public Transform at;                              // the point you look at (the button sits on it)
            public float reach = 1.8f;
        }

        [Serializable]
        public sealed class Visual
        {
            public string kind = "", id = "";                 // salt_line / candles / water
            public GameObject go;
            public AudioSource loop;
            public Light glow;                                // candles: flickers while lit
            [HideInInspector] public float baseIntensity;
        }

        public SimRunner runner;
        public WardenHud hud;
        public CaseBoard board;
        public Transform player;
        public Camera playerCamera;
        public Sprite icon;
        public List<Fixture> fixtures = new List<Fixture>();
        public List<Visual> visuals = new List<Visual>();
        public AudioSource oneShots;
        public AudioClip bellClip, pourClip, scoopClip, matchClip, valveClip;

        private RectTransform _button;
        private Text _label;
        private CanvasGroup _group;
        private Fixture _near;
        private float _alpha;
        private readonly Dictionary<GameObject, float> _grow = new Dictionary<GameObject, float>();

        private void Start()
        {
            if (runner != null) runner.EventRaised += OnEvent;
            foreach (var v in visuals)
            {
                if (v.glow != null) v.baseIntensity = v.glow.intensity;
                if (v.go != null) v.go.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (runner != null) runner.EventRaised -= OnEvent;
        }

        private void LateUpdate()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null) return;
            if (_button == null && hud != null && hud.Canvas != null) BuildButton();
            Mirror(m);
            if (_button == null) return;
            var me = m.PlayerById(runner.LocalPlayerId);
            _near = null;
            string label = "";
            if (me != null && me.Active && me.HiddenIn == null && !ClueInspect.Open && !CaseBoard.Open && !CaseBriefing.Open)
            {
                // only what you face and can actually see (owner: RING BELL showed through the wall)
                float best = float.MaxValue;
                foreach (var f in fixtures)
                {
                    if (f.at == null) continue;
                    var focus = f.at.position;
                    float dist = Vector3.Distance(playerCamera.transform.position, focus);
                    if (dist >= best || !WorldPrompt.Sees(playerCamera, focus, f.reach + 0.9f)) continue;
                    string l = Label(m, me, f);
                    if (l == null) continue;
                    best = dist; _near = f; label = l;
                }
            }
            bool show = _near != null && !hud.SettingsOpen && WorldPrompt.Place(_button, playerCamera, _near.at.position, hud.DoorPrompt);
            _alpha = Mathf.MoveTowards(_alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            _group.alpha = _alpha;
            _group.blocksRaycasts = _alpha > 0.5f;
            if (show) _label.text = label;
        }

        /// <summary>What the button says here, or null when nothing can be done (already done, no salt, the bell still ringing).</summary>
        private static string Label(Match m, HollowLaws.Sim.Model.Player me, Fixture f)
        {
            switch (f.kind)
            {
                case "salt_take": return me.SaltLeft > 0 ? null : "TAKE SALT";
                case "salt":
                    if (me.SaltLeft <= 0 && !m.IsCarrying(me, "item.salt_pouch")) return null;
                    foreach (var d in m.Map.Doors) if (d.Id == f.target && m.World.Salted(d)) return null;
                    return me.SaltLeft > 0 ? $"POUR SALT ({me.SaltLeft})" : "POUR SALT";
                case "candles": return m.World.CandlesLit.Contains(f.target) ? null : "LIGHT CANDLES";
                case "bell": return m.World.BellRinging ? null : "RING BELL";
                case "valve": return m.World.ValvesOn.Contains(f.target) ? null : "OPEN VALVE";
            }
            return null;
        }

        private void BuildButton()
        {
            _button = Ui.Img("CounterPrompt", hud.Canvas, hud.DiscSprite, WardenHud.Glass);
            Ui.Anchor(_button, new Vector2(1f, 0.5f), new Vector2(-330f, 280f), new Vector2(150, 150));
            _group = _button.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            Ui.Img("Ring", _button, hud.RingSprite, new Color(1, 1, 1, 0.75f), stretch: true);
            if (icon != null) Ui.Img("Icon", _button, icon, WardenHud.Line, inset: 0.26f);
            _label = Ui.Label("Label", _button, hud.font, "", 26, TextAnchor.UpperCenter, WardenHud.Amber);
            Ui.Anchor((RectTransform)_label.transform, new Vector2(0.5f, 0f), new Vector2(0, -28), new Vector2(320, 38));
            Ui.AddButton(_button, Use);
            hud.RegisterButton(_button);
        }

        private void Use()
        {
            var f = _near;
            if (f == null) return;
            string me = runner.LocalPlayerId, kind = f.kind, target = f.target;
            runner.Queue(m => Debug.Log($"[Counter] {kind} {target}: {(m.UseCounter(me, kind, target) ? "done" : "refused")}"));
            Haptics.Tap();
        }

        // ---------------------------------------------------------------- the building follows the sim

        private void Mirror(Match m)
        {
            foreach (var v in visuals)
            {
                if (v.go == null) continue;
                bool on = v.kind switch
                {
                    "salt_line" => SaltOn(m, v.id),
                    "candles" => m.World.CandlesLit.Contains(v.id),
                    "water" => m.World.ValvesOn.Contains(v.id),
                    _ => v.go.activeSelf,
                };
                if (on != v.go.activeSelf)
                {
                    v.go.SetActive(on);
                    if (on && v.kind == "salt_line") _grow[v.go] = 0f;
                    if (v.loop != null) { if (on) v.loop.Play(); else v.loop.Stop(); }
                }
                if (on && v.glow != null)
                    v.glow.enabled = CandleLightAllowed(v);                    // flame + bloom always; a real light only within budget
                if (on && v.glow != null && v.glow.enabled)                 // a candle breathes: slow drift, quick small gutters
                {
                    float t = Time.time * 1.7f + v.id.Length;
                    v.glow.intensity = v.baseIntensity * (0.82f + 0.18f * Mathf.PerlinNoise(t, 0.3f) + 0.06f * Mathf.Sin(t * 13f));
                }
                if (on && v.kind == "salt_line" && _grow.TryGetValue(v.go, out var g) && g < 1f)
                {
                    g = Mathf.Min(1f, g + Time.deltaTime / 1.4f);           // poured from one side to the other
                    _grow[v.go] = g;
                    var s = v.go.transform.localScale;
                    v.go.transform.localScale = new Vector3(Mathf.Max(0.01f, g), s.y, s.z);
                }
            }
        }

        private static bool SaltOn(Match m, string doorId)
        {
            foreach (var d in m.Map.Doors) if (d.Id == doorId) return m.World.Salted(d);
            return false;
        }

        private void OnEvent(SimEvent e)
        {
            var m = runner.Match;
            bool mine = e.Actor == runner.LocalPlayerId;
            switch (e.Kind)
            {
                case "salt_taken":
                    Play(scoopClip, e.Detail);
                    if (mine) board?.Toast("A pouch of rock salt: enough for three lines. Pour one across a doorway. If salt binds her, she cannot cross it.");
                    break;
                case "salt_line":
                    Play(pourClip, e.Detail);
                    if (mine) board?.Toast("The doorway is salted. Watch: if she will not cross, mark it on the board.");
                    break;
                case "candle_lit":
                    Play(matchClip, e.Detail);
                    if (mine) board?.Toast("The candles are lit. If candlelight blinds her, she cannot see you near them.");
                    break;
                case "bell_rung":
                    Play(bellClip, e.Detail, 1f);
                    if (mine) board?.Toast("The bell rings through the building. If she fears it she runs. If not, she heard you.");
                    break;
                case "valve_opened":
                    Play(valveClip, e.Detail);
                    if (mine) board?.Toast("Water runs across the doorway. If running water stops her, that way is shut to her.");
                    break;
            }
        }

        /// <summary>A one-shot at the fixture or visual tied to this id (a door, a room, a valve), else at the player.</summary>
        private void Play(AudioClip clip, string id, float volume = 0.9f)
        {
            if (clip == null) return;
            var where = player.position;
            foreach (var v in visuals) if (v.id == id && v.go != null) { where = v.go.transform.position; break; }
            foreach (var f in fixtures) if (f.target == id && f.at != null) { where = f.at.position; break; }
            AudioSource.PlayClipAtPoint(clip, where, volume);
        }
    
        /// <summary>Lit candles cast real light only as the tier's light budget allows (research/07: Low has room for the
        /// torch and the failing lamps only): none on Low, the nearest one on Mid, three on High and Ultra, and only
        /// within 14 m. Without a light the flame still glows (emissive, bloom).</summary>
        private bool CandleLightAllowed(Visual v)
        {
            int tier = QualitySettings.GetQualityLevel();
            int allowed = tier <= 0 ? 0 : tier == 1 ? 1 : 3;
            var cam = Camera.main;
            if (allowed == 0 || cam == null) return false;
            var here = cam.transform.position;
            float d = (v.go.transform.position - here).sqrMagnitude;
            if (d > 14f * 14f) return false;
            int closer = 0;
            foreach (var o in visuals)
                if (o != v && o.kind == "candles" && o.go != null && o.go.activeSelf && (o.go.transform.position - here).sqrMagnitude < d) closer++;
            return closer < allowed;
        }
}
}
