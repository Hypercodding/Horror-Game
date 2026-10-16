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
    /// Who came and went (owner 2026-10-15: "if someone leaves there should be a notification"): a line at the top with a
    /// click of the radio when a Warden loses their connection or goes away (out of play, seat held), comes back, leaves
    /// the shift for good, or joins late. Styled like the case toasts. From sim events only; decides nothing.
    /// </summary>
    public sealed class CrewNotices : MonoBehaviour
    {
        public SimRunner runner;
        public WardenHud hud;
        public AudioSource source;
        public AudioClip click;

        private readonly Queue<(float at, string kind, string actor, string detail)> _queue = new Queue<(float, string, string, string)>();
        private CanvasGroup _group;
        private RectTransform _bar;
        private Text _text;
        private float _until;

        /// <summary>The line on screen now (tests and screenshots read it).</summary>
        public string Shown => _group != null && _group.alpha > 0.05f ? _text.text : "";
        /// <summary>Every line shown so far this match (tests).</summary>
        public readonly List<string> History = new List<string>();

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
            switch (e.Kind)
            {
                case "away": case "returned": case "left": case "slot_claimed":
                    if (_queue.Count >= 4) _queue.Dequeue();
                    // shown a moment later, so a late joiner's name (in the next keyframe) is there to read
                    _queue.Enqueue((Time.time + (e.Kind == "slot_claimed" ? 0.6f : 0f), e.Kind, e.Actor, e.Detail));
                    break;
            }
        }

        /// <summary>The words for one event (null: nothing to say, e.g. your own leave).</summary>
        public static string Line(string kind, string detail, string name, bool you)
        {
            switch (kind)
            {
                case "away":
                    if (you) return null;
                    return detail == "disconnected" ? $"{name} lost connection…" : $"{name} is away…";
                case "returned": return you ? "You are back in the case." : $"{name} is back.";
                case "left":
                    if (you) return null;
                    return detail == "hold_expired" ? $"{name} didn't come back. They left the shift." : $"{name} left the shift.";
                case "slot_claimed": return you ? null : $"{name} joined the shift.";
            }
            return null;
        }

        private void LateUpdate()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null || hud == null || hud.Canvas == null) return;
            if (_text == null) Build();
            if (Time.time > _until && _queue.Count > 0 && Time.time >= _queue.Peek().at)
            {
                var (_, kind, actor, detail) = _queue.Dequeue();
                bool you = actor == runner.LocalPlayerId;
                var p = m.PlayerById(actor);
                string name = p != null ? TeammateView.NameOf(m, actor) : "A Warden";
                string line = Line(kind, detail, name, you);
                if (line != null)
                {
                    var c = p != null ? CrewColors.Of(p.Index) : WardenHud.Amber;
                    _text.text = line.Replace(name, $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{name.ToUpperInvariant()}</color>");
                    History.Add(line);
                    _until = Time.time + 4f;
                    if (source != null && click != null) source.PlayOneShot(click, 0.35f);
                }
            }
            if (_group.alpha > 0f || Time.time < _until)
                HudLayout.Apply(_bar, HudLayout.FitTop(HudLayout.Current, HudLayout.NoticeY(TutorialGuide.Active), HudLayout.NoticeH, 980f, HudLayout.PanelShown), HudLayout.Current);
            _group.alpha = Mathf.MoveTowards(_group.alpha, Time.time < _until ? 1f : 0f, Time.deltaTime * 3f);
        }

        private void Build()
        {
            var bar = Ui.Img("CrewNotice", hud.Canvas, hud.RoundedSprite, new Color(0.04f, 0.045f, 0.05f, 0.85f), sliced: true);
            Ui.Anchor(bar, new Vector2(0.5f, 1f), new Vector2(0, -HudLayout.NoticeY(TutorialGuide.Active)), new Vector2(980, HudLayout.NoticeH));   // under the board's toast
            _bar = bar;
            _group = bar.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            var dot = Ui.Img("Radio", bar, hud.DiscSprite, new Color(0.92f, 0.28f, 0.22f, 0.9f));
            Ui.Anchor(dot, new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(14, 14));
            _text = Ui.Label("Text", bar, hud.font, "", 30, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.95f));
            _text.supportRichText = true;
            var tr = (RectTransform)_text.transform;
            Ui.Stretch(tr);
            tr.offsetMin = new Vector2(60, 4); tr.offsetMax = new Vector2(-24, -4);
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _text.resizeTextForBestFit = true; _text.resizeTextMinSize = 22; _text.resizeTextMaxSize = 30;
        }
    }
}
