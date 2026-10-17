using System.Collections.Generic;
using HollowLaws.Game.Player;
using HollowLaws.Game.Story;
using HollowLaws.Sim.Story;
using HollowLaws.Sim.World;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Echo
{
    /// <summary>
    /// The scene's world objects the Echo's Laws read (the case's fixtures: research/31 §6), as greybox props until P6:
    /// wall clocks (a ticking one ticks, audibly, and its hands move; a stopped one shows 11:20), the hall mirrors (a
    /// bright glass panel), the darkroom's safelight (a red bulb; switched on, a red light fills the room). Near a stopped
    /// clock the prompt WIND THE CLOCK, in the darkroom SAFELIGHT ON: a story command (UseCounter) the sim may refuse.
    /// Presentation and input only; the sim says what ticks and what is lit.
    /// </summary>
    public sealed class EchoFixtures : MonoBehaviour
    {
        public StoryStage stage;

        private sealed class Prop
        {
            public Fixture F;
            public Transform Root, Hand;
            public AudioSource Tick;
            public bool WasTicking;
            public Light Red;
            public Renderer Bulb;
            public HollowLaws.Game.Harrow.FixtureArt Art;
            public string ArtName;
        }

        private float _nextArtScan;

        /// <summary>Levels stream in after Start: every 2 s, a fixture still showing its stand-in looks for its real object
        /// (FixtureArt_&lt;id&gt;) and, found, drops the stand-in meshes (the logic parts stay).</summary>
        private void ResolveArt(WorldState w)
        {
            if (Time.unscaledTime < _nextArtScan) return;
            _nextArtScan = Time.unscaledTime + 2f;
            foreach (var p in _props)
            {
                if (p.Art != null) continue;
                var go = GameObject.Find(p.ArtName);
                if (go == null) continue;
                p.Art = go.GetComponent<HollowLaws.Game.Harrow.FixtureArt>();
                if (p.Art == null) continue;
                foreach (var part in p.Root.GetComponentsInChildren<MeshRenderer>(true)) Destroy(part.gameObject);
                p.Bulb = null;
                if (p.F.Kind == "safelight") p.Art.SetLit(w.SafelightsOn.Contains(p.F.Id));
            }
        }

        private readonly List<Prop> _props = new List<Prop>();
        private Material _face, _hands, _glass, _redOn, _redOff;
        private RectTransform _button;
        private Text _label;
        private Fixture _near;
        /// <summary>For tests and the device check.</summary>
        public int Props => _props.Count;
        public string Prompt => _button != null && _button.gameObject.activeSelf ? _label.text : null;

        private void Start()
        {
            var m = stage.Match?.Tomorrow;
            if (m == null) { enabled = false; return; }
            _face = EchoKit.Mat(new Color(0.85f, 0.82f, 0.72f), 0.15f);
            _hands = EchoKit.Mat(new Color(0.05f, 0.05f, 0.05f));
            _glass = EchoKit.Mat(new Color(0.75f, 0.8f, 0.82f), 0.25f, 0.95f, 0.9f);
            _redOn = EchoKit.Mat(new Color(0.9f, 0.08f, 0.05f), 2.5f);
            _redOff = EchoKit.Mat(new Color(0.25f, 0.05f, 0.04f));
            foreach (var f in m.World.Fixtures) _props.Add(Build(f));
            BuildPrompt();
        }

        private Prop Build(Fixture f)
        {
            var r = f.Room;
            var inward = EchoKit.Inward(f.Pos.X, f.Pos.Y, r.X, r.Y, r.W, r.D);
            var root = new GameObject("Fixture_" + f.Id).transform;
            root.SetParent(transform, false);
            var p = new Prop { F = f, Root = root };
            float y0 = r.Floor * stage.Storey;
            // P6: the scene has the real object (FixtureArt_<id>): keep only the logic parts here, no stand-in meshes
            p.ArtName = "FixtureArt_" + f.Id;
            p.Art = HollowLaws.Game.Harrow.FixtureArt.Find(f.Id);
            bool art = p.Art != null;
            switch (f.Kind)
            {
                case "clock":
                    root.position = new Vector3(f.Pos.X, y0 + 1.95f, f.Pos.Y) + inward * 0.12f;
                    root.rotation = Quaternion.LookRotation(inward, Vector3.up);
                    if (!art) EchoKit.Part(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(0.32f, 0.015f, 0.32f), _face, "Face").localRotation = Quaternion.Euler(90, 0, 0);
                    p.Hand = new GameObject("Hands").transform;
                    p.Hand.SetParent(root, false);
                    p.Hand.localPosition = new Vector3(0, 0, 0.02f);
                    if (!art)
                    {
                        EchoKit.Part(PrimitiveType.Cube, p.Hand, new Vector3(0, 0.06f, 0), new Vector3(0.012f, 0.12f, 0.01f), _hands, "Minute");
                        EchoKit.Part(PrimitiveType.Cube, root, new Vector3(0.03f, 0.0f, 0.02f), new Vector3(0.07f, 0.014f, 0.01f), _hands, "Hour").localRotation = Quaternion.Euler(0, 0, -10f);
                    }
                    p.Hand.localRotation = Quaternion.Euler(0, 0, -120f);                              // stopped at 11:20
                    p.Tick = root.gameObject.AddComponent<AudioSource>();
                    p.Tick.clip = HollowLaws.Game.Audio.Harrow.HarrowSounds.Get("clock_tick_wall") ?? EchoSounds.Get("clock_tick");   // a recorded wall clock (P7)
                    p.Tick.loop = true;
                    p.Tick.spatialBlend = 1f;
                    p.Tick.rolloffMode = AudioRolloffMode.Linear;
                    p.Tick.minDistance = 0.8f;
                    p.Tick.maxDistance = 9f;
                    p.Tick.playOnAwake = false;
                    break;
                case "mirror":
                    root.position = new Vector3(f.Pos.X, y0 + 1.45f, f.Pos.Y) + inward * 0.1f;
                    root.rotation = Quaternion.LookRotation(inward, Vector3.up);
                    if (!art)
                    {
                        EchoKit.Part(PrimitiveType.Cube, root, Vector3.zero, new Vector3(0.55f, 0.9f, 0.02f), _glass, "Glass");
                        EchoKit.Part(PrimitiveType.Cube, root, new Vector3(0, 0, -0.012f), new Vector3(0.62f, 0.97f, 0.02f), _hands, "Frame");
                    }
                    break;
                case "safelight":
                    root.position = new Vector3(f.Pos.X, y0 + 2.2f, f.Pos.Y);
                    if (!art) p.Bulb = EchoKit.Part(PrimitiveType.Sphere, root, Vector3.zero, Vector3.one * 0.12f, _redOff, "Bulb_Safelight").GetComponent<Renderer>();
                    p.Red = new GameObject("Red").AddComponent<Light>();
                    p.Red.transform.SetParent(root, false);
                    p.Red.type = LightType.Point;
                    p.Red.color = new Color(1f, 0.12f, 0.06f);
                    p.Red.range = 3.2f;
                    p.Red.intensity = 1.6f;
                    p.Red.shadows = LightShadows.None;                                                 // light budget: no shadows
                    p.Red.enabled = false;
                    break;
            }
            return p;
        }

        private void BuildPrompt()
        {
            var hud = stage.hud;
            if (hud == null || hud.Canvas == null) return;
            _button = Ui.Img("EchoFixturePrompt", hud.Canvas, null, WardenHud.Glass);
            Ui.Anchor(_button, new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(420f, 92f));
            _label = Ui.Label("Label", _button, hud.UiFont, "", 34, TextAnchor.MiddleCenter, WardenHud.Line);
            Ui.Stretch((RectTransform)_label.transform);
            Ui.AddButton(_button, Use);
            hud.RegisterButton(_button);
            _button.gameObject.SetActive(false);
        }

        /// <summary>Wind the clock / switch on the safelight (the sim decides if it can be done).</summary>
        public void Use()
        {
            if (_near == null) return;
            stage.Command(new StoryCommand(StoryCommandKind.UseCounter, stage.LocalId, _near.Kind == "clock" ? "wind_clock" : "safelight", _near.Id));
        }

        private void Update()
        {
            var m = stage.Match?.Tomorrow;
            if (m == null) return;
            var w = m.World;
            ResolveArt(w);
            float tock = Mathf.Floor(Time.time);
            foreach (var p in _props)
            {
                if (p.F.Kind == "clock")
                {
                    bool ticking = w.ClocksTicking.Contains(p.F.Id);
                    if (ticking && !p.WasTicking && p.Tick.clip != null) { p.Tick.Stop(); p.Tick.Play(); }
                    if (!ticking && p.WasTicking)
                    {
                        p.Tick.Stop();
                        var down = HollowLaws.Game.Audio.Harrow.HarrowSounds.Get("clock_run_down");    // it runs down: the last ticks slow, the wheel spins free
                        if (down != null) p.Tick.PlayOneShot(down, 0.9f);
                    }
                    p.WasTicking = ticking;
                    if (ticking) p.Hand.localRotation = Quaternion.Euler(0, 0, -120f - tock * 6f);
                }
                else if (p.F.Kind == "safelight")
                {
                    bool on = w.SafelightsOn.Contains(p.F.Id);
                    if (p.Red.enabled != on)
                    {
                        p.Red.enabled = on;
                        if (p.Bulb != null) p.Bulb.sharedMaterial = on ? _redOn : _redOff;
                        if (p.Art != null) p.Art.SetLit(on);
                    }
                }
            }
            // the prompt: the nearest stopped clock within reach, or the darkroom's safelight while off
            _near = null;
            if (stage.PlayerPos(stage.LocalId, out var me))
                foreach (var p in _props)
                {
                    var f = p.F;
                    if (f.Pos.Floor != me.Floor) continue;
                    if (f.Kind == "clock" && !w.ClocksTicking.Contains(f.Id) && HollowLaws.Sim.Core.Vec2.Distance(f.Pos, me) < 1.5f) { _near = f; break; }
                    if (f.Kind == "safelight" && !w.SafelightsOn.Contains(f.Id) && f.Room.Contains(me)) { _near = f; break; }
                }
            if (_button == null) return;
            bool show = _near != null && !stage.Ended;
            if (show != _button.gameObject.activeSelf) _button.gameObject.SetActive(show);
            if (show) _label.text = _near.Kind == "clock" ? "WIND THE CLOCK" : "SAFELIGHT ON";
        }
    }
}
