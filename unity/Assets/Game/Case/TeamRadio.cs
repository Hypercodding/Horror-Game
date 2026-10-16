using System.Collections.Generic;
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
    /// The night shift on the radio: short lines when an AI warden finds something, takes an item, tests a Law, marks the
    /// board, hides, is chased, goes down or gets up (all from sim events; nothing here decides anything). A subtitle
    /// with the speaker's name and a click of static. Lines queue and never pile up: the oldest is dropped.
    /// </summary>
    public sealed class TeamRadio : MonoBehaviour
    {
        public SimRunner runner;
        public WardenHud hud;
        public AudioSource source;
        public AudioClip click;
        [Tooltip("Each warden's own radio key-up (index = teammate order); falls back to 'click'.")]
        public AudioClip[] keys = new AudioClip[0];

        private readonly Queue<(string who, string line)> _queue = new Queue<(string, string)>();
        private float _warnQuietUntil;
        private Text _text;
        private CanvasGroup _group;
        private RectTransform _bar;
        private static TeamRadio _live;
        private static readonly Vector3[] Corners = new Vector3[4];

        /// <summary>Where the radio line is on screen (pixels) while it shows, so markers can keep off it.</summary>
        public static bool TryShownBand(out Rect band)
        {
            band = default;
            if (_live == null || _live._group == null || _live._group.alpha < 0.05f) return false;
            ((RectTransform)_live._group.transform).GetWorldCorners(Corners);       // overlay canvas: world = screen pixels
            band = Rect.MinMaxRect(Corners[0].x, Corners[0].y, Corners[2].x, Corners[2].y);
            return true;
        }
        private float _until;
        private string _chasedSaid = "";
        private float _chaseQuietUntil;

        private void Start()
        {
            _live = this;
            if (runner != null) runner.EventRaised += OnEvent;
            // who came and went: their own line at the top, with this radio's click (added here: no scene rebuild needed)
            if (GetComponent<CrewNotices>() == null)
            {
                var notices = gameObject.AddComponent<CrewNotices>();
                notices.runner = runner; notices.hud = hud; notices.source = source; notices.click = click;
            }
        }

        private void OnDestroy()
        {
            if (runner != null) runner.EventRaised -= OnEvent;
        }

        private void Say(string who, string line)
        {
            if (_queue.Count >= 3) _queue.Dequeue();
            _queue.Enqueue((who, line));
        }

        private void OnEvent(SimEvent e)
        {
            var m = runner.Match;
            var actor = e.Actor != null ? m.PlayerById(e.Actor) : null;
            string me = runner.LocalPlayerId;
            bool bot = actor != null && actor.IsBot;
            string who = TeammateView.NameOf(m, e.Actor);
            switch (e.Kind)
            {
                case "clue_found":
                    if (!bot) break;
                    var clue = m.Clues.Find(c => e.Detail != null && e.Detail.StartsWith(c.Clue.Id));
                    Say(who, $"Found something in the {Room(m, clue?.RoomId)}. It's on the board.");
                    break;
                case "component_picked": if (bot) Say(who, $"I've got the {Item(m, e.Detail)}. Taking it to her."); break;
                case "component_delivered": if (bot) Say(who, $"The {Item(m, e.Detail)} is in her lair."); break;
                case "anchor_found": if (bot) Say(who, $"I found where she sleeps. The {Room(m, m.LairRoomId)}."); break;
                case "law_marked": if (bot) Say(who, $"I marked it on the board: \"{Law(m, e.Detail)}\""); break;
                case "salt_line": if (bot) Say(who, "Salted a doorway. Let's see if she crosses it."); break;
                case "candle_lit": if (bot) Say(who, $"Lighting the candles in the {Room(m, e.Detail)}."); break;
                case "bell_rung": if (bot) Say(who, "Ringing the bell! Watch what she does."); break;
                case "valve_opened": if (bot) Say(who, "Water's running in the baths."); break;
                case "hid": if (bot) Say(who, "Hiding. She's close. Don't talk."); break;
                case "downed":
                    // anyone but you, AI or person: the radio calls it (a person cannot say it with their own voice in time)
                    if (actor != null && e.Actor != me) Say("", $"{who} is down! The {Room(m, m.RoomOf(actor.Pos).Id)}!");
                    break;
                case "revived":
                    string helperId = e.Detail != null && e.Detail.StartsWith("by ") ? e.Detail.Substring(3) : null;
                    if (e.Actor == me && helperId != null) Say(TeammateView.NameOf(m, helperId), $"Got you, {You(m)}. Up. Up!");
                    else if (bot) Say(who, "I'm up. Thanks.");
                    break;
                case "echo": if (actor != null && e.Actor != me) Say("", $"{who} has gone quiet."); break;
                case "lured": if (bot) Say(who, $"Was that you calling? Going to the {Room(m, e.Detail)}."); break;
                case "escaped": if (bot) Say(who, "I'm out! Get to the ambulance bay!"); break;
            }
        }

        /// <summary>How the crew calls you: the first word of your chosen name ("Warden" until you pick one).</summary>
        private static string You(Match m)
        {
            var n = TeammateView.LocalName(m);
            int sp = n.IndexOf(' ');
            return sp > 0 ? n.Substring(0, sp) : n.Length > 0 ? n : "Warden";
        }

        private static string Room(Match m, string id) => id != null && System.Linq.Enumerable.Any(m.Map.Rooms, r => r.Id == id) ? m.Map.Room(id).Def.Name.ToLowerInvariant() : "dark";
        private static string Item(Match m, string id) => id != null && m.Content.Items.TryGetValue(id, out var i) ? i.Name.ToLowerInvariant() : "thing";
        private static string Law(Match m, string id) => id != null && m.Content.Laws.TryGetValue(id, out var l) ? l.Name : "that one";

        private void LateUpdate()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null || hud == null || hud.Canvas == null) return;
            if (_text == null) Build();
            // she has someone: whoever she is chasing shouts once (then quiet for 20 s)
            var e = m.Entity;
            // (only the AI: a person speaks for themselves on voice, never with a scripted line)
            if (e.State == EntityState.Chase && e.TargetId != null && e.TargetId != runner.LocalPlayerId && Time.time > _chaseQuietUntil && _chasedSaid != e.TargetId
                && m.PlayerById(e.TargetId)?.IsBot == true)
            {
                Say(TeammateView.NameOf(m, e.TargetId), "She's on me! She's on me!");
                _chasedSaid = e.TargetId;
                _chaseQuietUntil = Time.time + 20f;
            }
            if (e.State != EntityState.Chase) _chasedSaid = "";
            Warn(m);
            if (Time.time > _until && _queue.Count > 0)
            {
                var (who, line) = _queue.Dequeue();
                _text.text = who.Length > 0 ? $"<color=#E8A33D>{who.ToUpperInvariant()}</color>   {line}" : line;
                _until = Time.time + Mathf.Clamp(1.6f + line.Length * 0.05f, 2.5f, 5.5f);
                int ki = System.Array.IndexOf(TeammateView.Names, who);
                var key = ki >= 0 && ki < keys.Length && keys[ki] != null ? keys[ki] : click;
                if (source != null && key != null) source.PlayOneShot(key, 0.35f);
            }
            if (_group.alpha > 0f || Time.time < _until)
                HudLayout.Apply(_bar, HudLayout.FitBottom(HudLayout.Current, HudLayout.RadioY, HudLayout.RadioH, 1100f), HudLayout.Current);
            _group.alpha = Mathf.MoveTowards(_group.alpha, Time.time < _until ? 1f : 0f, Time.deltaTime * 4f);
        }

        /// <summary>
        /// They look out for you (owner: "they ignore me"): a teammate who can see her coming for you shouts; one who sees
        /// her close to you while you are looking elsewhere warns you quietly. Only from what a warden can actually see.
        /// </summary>
        private void Warn(Match m)
        {
            if (Time.time < _warnQuietUntil) return;
            var me = m.PlayerById(runner.LocalPlayerId);
            var e = m.Entity;
            if (me == null || !me.Active || me.HiddenIn != null || e.Disguised) return;
            float d = HollowLaws.Sim.Core.Vec2.Distance(me.Pos, e.Pos);
            bool chasingMe = e.State == EntityState.Chase && e.TargetId == me.Id;
            bool closeUnseen = !chasingMe && d < 9f && e.State != EntityState.Dormant && e.State != EntityState.Retreat && !m.IsWatching(me);
            if (!chasingMe && !closeUnseen) return;
            foreach (var o in m.Players)
            {
                if (!o.IsBot || !o.Active || o.HiddenIn != null) continue;
                if (HollowLaws.Sim.Core.Vec2.Distance(o.Pos, e.Pos) > 16f || !m.Map.LineOfSight(o.Pos, e.Pos, m.World.DoorOpenForPlayers)) continue;
                Say(TeammateView.NameOf(m, o.Id), chasingMe ? $"Run, {You(m)}! She's right behind you!" : $"{You(m)}. She's close to you. Stay quiet.");
                _warnQuietUntil = Time.time + (chasingMe ? 15f : 25f);
                return;
            }
        }

        private void Build()
        {
            var bar = Ui.Img("Radio", hud.Canvas, hud.RoundedSprite, new Color(0.03f, 0.035f, 0.04f, 0.7f), sliced: true);
            Ui.Anchor(bar, new Vector2(0.5f, 0f), new Vector2(0, HudLayout.RadioY), new Vector2(1100, HudLayout.RadioH));
            _bar = bar;
            _group = bar.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _text = Ui.Label("Line", bar, hud.font, "", 28, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.92f));
            _text.supportRichText = true;
            var tr = (RectTransform)_text.transform;
            Ui.Stretch(tr);
            tr.offsetMin = new Vector2(24, 2); tr.offsetMax = new Vector2(-24, -2);
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _text.resizeTextForBestFit = true; _text.resizeTextMinSize = 22; _text.resizeTextMaxSize = 28;
        }
    }
}
