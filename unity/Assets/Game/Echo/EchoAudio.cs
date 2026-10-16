using System.Globalization;
using HollowLaws.Game.Story;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Echo
{
    /// <summary>
    /// What you hear of the Echo and the scene (research/31 §6): every sound is placed where the sim says it happens.
    ///   echo_enter / echo_travel / echo_windup / echo_emerge / echo_turned_back: the opening or the point in the shaft
    ///     ("&lt;link&gt; &lt;node&gt; x y h"): a hatch sliding, the cable creaking, the rope, the chute, the hatch knocking (its
    ///     windup, at least 0.6 s before it comes out), the hatch opening;
    ///   lift_rattle: the stuck car shuddering at its height; echo (the victim's last minutes) at the case's spot in the room;
    ///   understood_cue: the street door and the steps, room by room; imitation_line: a radio burst from the copy (the first
    ///   one twice: the tell), never a voice; clock_wound; attack_windup: the breath before it strikes;
    ///   chasing: a footstep that matches yours a beat late. Presentation only.
    /// </summary>
    public sealed class EchoAudio : MonoBehaviour
    {
        public StoryStage stage;
        private const int Voices = 10;
        private static readonly string[] Steps = { "echo_step_0", "echo_step_1", "echo_step_2", "echo_step_3" };
        private readonly AudioSource[] _pool = new AudioSource[Voices];
        private int _next;
        private float _stepAt;
        private int _bursts;
        private float _repeatAt = -1f;
        private Vector3 _repeatPos;
        /// <summary>Sounds played (tests read it).</summary>
        public int Played { get; private set; }
        public string Last { get; private set; }

        private void Start()
        {
            var root = new GameObject("EchoAudio").transform;
            root.SetParent(transform, false);
            for (int i = 0; i < Voices; i++)
            {
                var s = new GameObject("Voice" + i).AddComponent<AudioSource>();
                s.transform.SetParent(root, false);
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 1.2f;
                s.maxDistance = 22f;
                s.dopplerLevel = 0f;
                _pool[i] = s;
            }
            if (stage != null) stage.EventRaised += OnEvent;
        }

        private void OnDestroy()
        {
            if (stage != null) stage.EventRaised -= OnEvent;
        }

        public void Play(string clip, Vector3 at, float volume = 1f, float maxDistance = 22f, float pitch = 1f)
        {
            var c = EchoSounds.Get(clip);
            if (c == null) return;
            var s = _pool[_next];
            _next = (_next + 1) % Voices;
            s.transform.position = at;
            s.maxDistance = maxDistance;
            s.pitch = pitch;
            s.clip = c;
            s.volume = volume;
            s.Play();
            Played++;
            Last = clip;
        }

        private Vector3 U(float x, float y, float h, float up) => new Vector3(x, h * stage.Storey + up, y);

        /// <summary>"... x y h" at the end of an event's detail.</summary>
        private bool Tail(string detail, out Vector3 at, float up)
        {
            at = default;
            if (string.IsNullOrEmpty(detail)) return false;
            var p = detail.Split(' ');
            int n = p.Length;
            if (n < 3) return false;
            var inv = CultureInfo.InvariantCulture;
            if (!float.TryParse(p[n - 3], NumberStyles.Float, inv, out var x) || !float.TryParse(p[n - 2], NumberStyles.Float, inv, out var y)
                || !float.TryParse(p[n - 1], NumberStyles.Float, inv, out var h)) return false;
            at = U(x, y, h, up);
            return true;
        }

        private Vector3 RoomPoint(string roomId, float up)
        {
            var m = stage.Match;
            return m != null && m.Map.TryRoom(roomId ?? "", out var r) ? stage.ToUnity(r.Center, up) : stage.player.position;
        }

        private void OnEvent(SimEvent e)
        {
            var m = stage.Match;
            if (m == null || m.Tomorrow == null) return;
            switch (e.Kind)
            {
                case "echo":
                {
                    var at = RoomPoint(e.Actor, 0.9f);
                    foreach (var d in m.Scenario.Def.Stages.Tomorrow.Echoes)
                        if (d.Presentation == e.Detail && d.Pos != null && d.Pos.Count >= 2 && m.Map.TryRoom(d.Room, out var r))
                            at = U(d.Pos[0], d.Pos[1], r.Floor, 0.9f);
                    Play(EchoSounds.ForCue(e.Detail), at, 1f, 18f);
                    break;
                }
                case "understood_cue":
                    Play(EchoSounds.ForCue(e.Detail), RoomPoint(e.Actor, 1.2f), 1f, 40f);      // heard through the building
                    break;
                case "echo_enter":
                    if (Tail(e.Detail, out var a1, 0.9f)) Play("echo_hatch_open", a1, 0.8f);
                    break;
                case "echo_travel":
                {
                    var kind = e.Detail != null ? e.Detail.Split(' ')[0] : "";
                    if (Tail(e.Detail, out var a2, 1.0f)) Play(EchoSounds.ForShaft(kind), a2, 0.9f, 26f, 0.92f + 0.16f * Mathf.PerlinNoise(Time.time, 0.3f));
                    break;
                }
                case "echo_windup":
                    if (Tail(e.Detail, out var a3, 0.9f)) Play("echo_hatch_knock", a3, 1f, 24f);
                    break;
                case "echo_turned_back":
                    if (Tail(e.Detail, out var a4, 0.9f)) Play("echo_hatch_knock", a4, 0.6f, 18f, 0.85f);
                    break;
                case "echo_emerge":
                    if (Tail(e.Detail, out var a5, 0.9f)) Play("echo_hatch_open", a5, 1f, 20f, 0.9f);
                    break;
                case "lift_rattle":
                {
                    var shaft = m.Map.Link("link.lift").Def.Shaft;
                    var parts = (e.Detail ?? "").Split(' ');
                    if (shaft != null && shaft.Count >= 4 && parts.Length >= 2
                        && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var h))
                        Play("echo_lift_rattle", U((shaft[0] + shaft[2]) / 2f, (shaft[1] + shaft[3]) / 2f, h, 1.2f), 1f, 26f);
                    break;
                }
                case "imitation_start":
                    _bursts = 0;
                    break;
                case "imitation_line":
                {
                    var at = stage.ToUnity(m.Tomorrow.Entity.Pos, 1.5f);
                    Play("imit_radio_burst", at, 0.9f, 16f);
                    if (_bursts++ == 0) { _repeatAt = Time.time + 1.9f; _repeatPos = at; }   // the same line again: the tell
                    break;
                }
                case "clock_wound":
                {
                    var f = m.Tomorrow.World.Fixture(e.Detail);
                    if (f != null) Play("clock_wind", stage.ToUnity(f.Pos, 1.9f), 0.8f, 12f);
                    break;
                }
                case "attack_windup":
                    Play("echo_windup_sting", stage.ToUnity(m.Tomorrow.Entity.Pos, 1.6f), 1f, 14f);
                    break;
            }
        }

        private void Update()
        {
            var m = stage != null ? stage.Match : null;
            if (m == null || m.Tomorrow == null) return;
            if (_repeatAt > 0f && Time.time >= _repeatAt)
            {
                _repeatAt = -1f;
                Play("imit_radio_burst", _repeatPos, 0.9f, 16f, 0.97f);
            }
            // the chase tell: its steps match yours, a beat late
            var e = m.Tomorrow.Entity;
            if ((e.State == EntityState.Chase || e.State == EntityState.Attack) && !e.InStructure && Time.time >= _stepAt)
            {
                var at = stage.ToUnity(e.Pos, 0.05f);
                if ((at - stage.player.position).sqrMagnitude < 20f * 20f) Play(Steps[Played % 4], at, 0.9f, 18f);
                _stepAt = Time.time + 0.48f;
            }
        }
    }
}
