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
    /// The binding at her lair, shown: when it starts, a ring of candles lights itself around the room's centre and a
    /// progress bar holds you in the room; each step the flames gutter and the building answers (she is drawn to the
    /// lair: Brain.OnBindingStep); when she is bound, a last flare, her scream far away, and the way out. The sim decides
    /// every step; this only stages them.
    /// </summary>
    public sealed class BindingView : MonoBehaviour
    {
        public SimRunner runner;
        public WardenHud hud;
        public Material candleMat, flameMat;
        public AudioSource source;
        public AudioClip stepClip, boundClip, igniteClip;

        private readonly List<Transform> _flames = new List<Transform>();
        private readonly List<GameObject> _candles = new List<GameObject>();
        private Light _light;
        private RectTransform _bar, _fill;
        private CanvasGroup _barGroup;
        private Match _match;
        private float _flare;

        private void Start()
        {
            if (runner != null) runner.EventRaised += OnEvent;
        }

        private void OnDestroy()
        {
            if (runner != null) runner.EventRaised -= OnEvent;
        }

        private void OnEvent(SimEvent e)
        {
            var m = runner.Match;
            if (m != _match) { _match = m; Clear(); }
            switch (e.Kind)
            {
                case "binding_started": Ring(m); if (source != null && igniteClip != null) source.PlayOneShot(igniteClip, 1f); break;
                case "binding_step": _flare = 1f; if (source != null && stepClip != null) source.PlayOneShot(stepClip, 1f); Haptics.Heavy(); break;
                case "bound": _flare = 2f; if (source != null && boundClip != null) source.PlayOneShot(boundClip, 1f); Haptics.Buzz(0.8f); break;
            }
        }

        private void Clear()
        {
            foreach (var f in _flames) if (f != null) Destroy(f.gameObject);
            foreach (var c in _candles) if (c != null) Destroy(c);
            _flames.Clear();
            _candles.Clear();
            if (_light != null) Destroy(_light.gameObject);
        }

        private void Ring(Match m)
        {
            Clear();
            var room = m.Map.Room(m.LairRoomId);
            var centre = SimSpace.ToUnity(room.Center);
            if (source != null) source.transform.position = centre + Vector3.up;
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f;
                var candle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(candle.GetComponent<Collider>());
                candle.name = "Candle";
                candle.transform.SetParent(transform, false);
                candle.transform.position = centre + new Vector3(Mathf.Cos(a), 0.09f, Mathf.Sin(a)) * 1.3f;
                candle.transform.localScale = new Vector3(0.05f, 0.09f + 0.04f * Mathf.Sin(i * 2.1f), 0.05f);
                if (candleMat != null) candle.GetComponent<MeshRenderer>().sharedMaterial = candleMat;
                var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(flame.GetComponent<Collider>());
                flame.name = "Flame";
                flame.transform.SetParent(transform, true);
                _candles.Add(candle);
                flame.transform.position = candle.transform.position + Vector3.up * (candle.transform.localScale.y + 0.03f);
                flame.transform.localScale = Vector3.one * 0.02f;
                if (flameMat != null) flame.GetComponent<MeshRenderer>().sharedMaterial = flameMat;
                _flames.Add(flame.transform);
            }
            _light = new GameObject("BindingLight").AddComponent<Light>();
            _light.transform.SetParent(transform, false);
            _light.transform.position = centre + Vector3.up * 0.6f;
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.62f, 0.3f);
            _light.range = 6f;
            _light.shadows = LightShadows.None;
        }

        private void Update()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null) return;
            if (_bar == null && hud != null && hud.Canvas != null) BuildBar();
            _flare = Mathf.MoveTowards(_flare, 0f, Time.deltaTime * 1.5f);
            if (_light != null)
            {
                float flicker = 0.8f + 0.25f * Mathf.PerlinNoise(Time.time * 9f, 0f);
                _light.intensity = (m.Entity.Bound ? 2.2f : 1.4f) * flicker + _flare * 3f;
                foreach (var f in _flames) f.localScale = Vector3.one * (0.02f + 0.008f * flicker + 0.01f * _flare);
            }
            if (_bar != null)
            {
                bool show = m.BindingStarted && !m.Entity.Bound;
                _barGroup.alpha = Mathf.MoveTowards(_barGroup.alpha, show ? 1f : 0f, Time.deltaTime * 3f);
                float k = Mathf.Clamp01(m.BindProgressS / (Match.BindSteps * Match.BindStepS));
                _fill.anchorMax = new Vector2(k, 1f);
            }
        }

        private void BuildBar()
        {
            _bar = Ui.Img("BindingBar", hud.Canvas, hud.RoundedSprite, new Color(0, 0, 0, 0.6f), sliced: true);
            Ui.Anchor(_bar, new Vector2(0.5f, 0f), new Vector2(0, HudLayout.BindingY), new Vector2(620, 14));   // above the radio line and the revive banner
            _barGroup = _bar.gameObject.AddComponent<CanvasGroup>();
            _barGroup.alpha = 0f;
            _fill = Ui.Img("Fill", _bar, hud.RoundedSprite, WardenHud.Amber, sliced: true);
            _fill.anchorMin = Vector2.zero; _fill.anchorMax = new Vector2(0, 1); _fill.offsetMin = _fill.offsetMax = Vector2.zero;
            var label = Ui.Label("Label", _bar, hud.font, "BINDING  ·  stay in the room", 24, TextAnchor.LowerCenter, new Color(1, 1, 1, 0.8f));
            Ui.Anchor((RectTransform)label.transform, new Vector2(0.5f, 1f), new Vector2(0, 26), new Vector2(620, 34));
        }
    }
}
