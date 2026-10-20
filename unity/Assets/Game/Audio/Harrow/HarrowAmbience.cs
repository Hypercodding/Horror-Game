using System.Collections.Generic;
using HollowLaws.Game.Audio.Voice;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Story;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.World;
using UnityEngine;

namespace HollowLaws.Game.Audio.Harrow
{
    /// <summary>
    /// The building around you (research/31 §3, §10; data/audio/harrow_court.yaml): the bed of the floor you are on in the
    /// building's state (Tomorrow silent, Today alive), the zone of the room you are in (the boiler room, the stair core),
    /// the positional loops nearest you (the boiler, a failing tube, a fridge, a clock, a television through a wall) and
    /// random one-shots (pipes knocking, a radiator ticking, steps upstairs, a toilet flushed, a ship's horn on the harbour).
    /// Beds crossfade when you change floor or room. Life goes quiet when the Echo is near (a level, never where it is).
    /// Presentation only: it reads the story (stage, your position, the Echo's) and never writes it.
    /// Under a spoken line (VoicePlayer on the same stage) everything ducks a little, to <see cref="VoiceDuckLevel"/>.
    /// Voices: the quality tier's budget (Low: 2 beds, 2 loops, 2 one-shots). No allocation per frame: everything is
    /// resolved when the floor or room changes, sources are pooled, positions recomputed in place.
    /// </summary>
    public sealed class HarrowAmbience : MonoBehaviour
    {
        public StoryStage stage;

        private sealed class Voice
        {
            public AudioSource Src;
            public AudioLowPassFilter Filter;
            public float Vol, Target;
            public bool Ducks, Keep;
            public Emitter Owner;
        }

        private sealed class Shot
        {
            public OneShotDef Def;
            public AudioClip[] Clips;
            public float Next;
        }

        private sealed class Emitter
        {
            public EmitterDef Def;
            public AudioClip Clip;
            public Vector3 At;
            public int Floor;
            public Voice Voice;
        }

        private SoundscapeDef _def;
        private AudioBudgetDef _budget;
        private WorldMap _map;
        private Voice[] _beds, _loops, _shots;
        private readonly List<Shot> _schedule = new List<Shot>(16);
        private readonly List<Emitter> _emitters = new List<Emitter>(16);
        private readonly List<LayerDef> _want = new List<LayerDef>(8);
        private readonly Emitter[] _nearest = new Emitter[8];
        private int _floor = -1;
        private string _room = "", _state = "", _stageName = "";
        private float _nextRoomCheck, _nextEmitterCheck, _duck = 1f;
        private uint _rng = 2166136261u;
        private Bounds _footprint;

        /// <summary>For tests and the device check.</summary>
        public string Bed { get; private set; } = "";
        public string Zone { get; private set; } = "";
        /// <summary>Bed layers wanted and playing (a layer fading out after a room change is not counted: it lasts ~1 s).</summary>
        public int PlayingBeds { get { int n = 0; if (_beds != null) foreach (var v in _beds) if (v.Src.isPlaying && v.Keep) n++; return n; } }
        public int PlayingLoops { get { int n = 0; if (_loops != null) foreach (var v in _loops) if (v.Src.isPlaying) n++; return n; } }
        public int ShotsPlayed { get; private set; }
        public float Duck => _duck;

        private float _hushUntil, _hush = 1f;
        private float _voiceDuck = 1f;
        private VoicePlayer _voices;

        /// <summary>How far the building drops under a recorded line (a little: it is still there, the words come first).</summary>
        public const float VoiceDuckLevel = 0.6f;
        /// <summary>The duck under spoken lines now (1: none).</summary>
        public float VoiceDuck => _voiceDuck;

        /// <summary>Tomorrow's unease (the stopped clock's one tick, a breath behind you): the building drops to near silence
        /// for a few seconds, then comes back slowly. Beds, loops and the random one-shots alike.</summary>
        public void Hush(float seconds) => _hushUntil = Mathf.Max(_hushUntil, Time.time + seconds);
        public bool Hushed => Time.time < _hushUntil;
        public AudioBudgetDef Budget => _budget;
        public bool Ready => _def != null;

        private void Start()
        {
            var m = stage != null ? stage.Match : null;
            if (m == null) { enabled = false; return; }
            _map = m.Map;
            _def = HarrowSounds.For(_map.Def.Id);
            if (_def == null) { enabled = false; return; }
            _budget = Soundscape.Budget(_def, TierBudget.CurrentTier);
            var root = new GameObject("HarrowAmbience").transform;
            root.SetParent(transform, false);
            _beds = Pool(root, "Bed", _budget.Beds * 2, false);                 // x2: the old layer fades while the new one comes in
            _loops = Pool(root, "Loop", _budget.Emitters, true);
            _shots = Pool(root, "Shot", _budget.Oneshots, true);
            _rng ^= (uint)System.Environment.TickCount;
            // the building's footprint: "outside" sounds come from beyond its nearest wall
            bool first = true;
            foreach (var r in _map.Rooms)
            {
                var b = new Bounds(new Vector3(r.X + r.W / 2f, 0f, r.Y + r.D / 2f), new Vector3(r.W, 1f, r.D));
                if (first) { _footprint = b; first = false; } else _footprint.Encapsulate(b);
            }
            foreach (var e in _def.Emitters)
            {
                if (!_map.TryRoom(e.Room, out var room)) continue;
                var c = HarrowSounds.Get(e.Clip);
                if (c == null) continue;
                var p = e.Pos.Count == 2 ? new Vec2(e.Pos[0], e.Pos[1], room.Floor) : room.Center;
                _emitters.Add(new Emitter { Def = e, Clip = c, At = stage.ToUnity(p, e.HeightM), Floor = room.Floor });
            }
            Debug.Log($"[HarrowAudio] ambience up: tier {TierBudget.CurrentTier} -> {_budget.Beds} beds, {_budget.Emitters} loops, {_budget.Oneshots} one-shots; {_emitters.Count} emitters");
        }

        private static Voice[] Pool(Transform root, string name, int n, bool spatial)
        {
            var a = new Voice[Mathf.Max(0, n)];
            for (int i = 0; i < a.Length; i++)
            {
                var go = new GameObject(name + i);
                go.transform.SetParent(root, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = !name.StartsWith("Shot");
                s.dopplerLevel = 0f;
                s.priority = spatial ? 160 : 96;                   // beds keep their voice over far one-shots
                s.spatialBlend = spatial ? 1f : 0f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 1.5f;
                s.maxDistance = 20f;
                var f = spatial ? go.AddComponent<AudioLowPassFilter>() : null;
                if (f != null) f.cutoffFrequency = 22000f;
                a[i] = new Voice { Src = s, Filter = f };
            }
            return a;
        }

        private float Rand() { _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5; return (_rng & 0xFFFFFF) / 16777216f; }
        private float Range(List<float> r, float a, float b) => r != null && r.Count == 2 ? Mathf.Lerp(r[0], r[1], Rand()) : Mathf.Lerp(a, b, Rand());

        private void Update() => Step();

        /// <summary>One frame of the ambience (Update; tests call it to count allocations).</summary>
        public void Step()
        {
            var m = stage.Match;
            if (m == null || _def == null) return;
            float now = Time.time, dt = Time.deltaTime;
            if (now >= _nextRoomCheck)
            {
                _nextRoomCheck = now + 0.25f;
                Locate(m);
                if (_voices == null && TryGetComponent<VoicePlayer>(out var vp)) _voices = vp;   // no fake-null allocation in the editor
            }
            DuckForTheEntity(m, dt);
            _hush = Mathf.MoveTowards(_hush, now < _hushUntil ? 0.04f : 1f, dt * (now < _hushUntil ? 4f : 0.35f));
            _voiceDuck = Mathf.MoveTowards(_voiceDuck, _voices != null && _voices.AnySpeaking ? VoiceDuckLevel : 1f, dt * 1.6f);
            Fade(dt);
            if (now >= _nextEmitterCheck)
            {
                _nextEmitterCheck = now + 0.5f;
                PlaceEmitters();
            }
            Shots(now);
        }

        /// <summary>Where you are (floor, room) and in which state: on a change, the bed and zone are resolved again.</summary>
        private void Locate(HollowLaws.Sim.Story.StoryMatch m)
        {
            if (!stage.PlayerPos(stage.LocalId, out var p)) return;
            var r = _map.RoomAt(p);
            string room = r != null ? r.Id : _room;                  // in a doorway: keep the room you were in
            string state = HarrowSounds.StateOf(m), st = HarrowSounds.StageName(m.Stage);
            if (p.Floor == _floor && room == _room && state == _state && st == _stageName) return;
            _floor = p.Floor; _room = room; _state = state; _stageName = st;
            Resolve();
        }

        private void Resolve()
        {
            var bed = Soundscape.Bed(_def, _floor, _state, _stageName);
            var zone = Soundscape.Zone(_def, _room, _state);
            Bed = bed != null ? bed.Id : "";
            Zone = zone != null ? zone.Id : "";
            _want.Clear();
            if (zone != null) foreach (var l in zone.Layers) if (_want.Count < _budget.Beds) _want.Add(l);
            if (bed != null) foreach (var l in bed.Layers) if (_want.Count < _budget.Beds) _want.Add(l);
            // keep what still plays, fade out the rest, start what is new (at a random point: no two floors in phase)
            foreach (var v in _beds) { v.Target = 0f; v.Keep = false; }
            foreach (var l in _want)
            {
                var clip = HarrowSounds.Get(l.Clip);
                if (clip == null) continue;
                foreach (var b in _beds)
                    if (!b.Keep && b.Src.clip == clip && b.Src.isPlaying) { b.Keep = true; b.Target = l.Volume; b.Ducks = l.Life || l.Ducks; break; }
            }
            foreach (var l in _want)
            {
                var clip = HarrowSounds.Get(l.Clip);
                if (clip == null) continue;
                bool playing = false;
                foreach (var b in _beds) if (b.Keep && b.Src.clip == clip) { playing = true; break; }
                if (playing) continue;
                var v = Free(_beds);
                if (v == null) continue;
                v.Keep = true;
                v.Src.clip = clip;
                v.Vol = 0f;
                v.Src.volume = 0f;
                v.Src.time = clip.length * Rand() * 0.95f;
                v.Src.Play();
                v.Target = l.Volume;
                v.Ducks = l.Life || l.Ducks;
            }
            // one-shots of the bed and the zone, each on its own clock
            _schedule.Clear();
            float now = Time.time;
            if (bed != null) foreach (var o in bed.Oneshots) _schedule.Add(new Shot { Def = o, Clips = HarrowSounds.All(o.Clips), Next = now + Range(o.EveryS, 10, 30) * (0.3f + 0.7f * Rand()) });
            if (zone != null) foreach (var o in zone.Oneshots) _schedule.Add(new Shot { Def = o, Clips = HarrowSounds.All(o.Clips), Next = now + Range(o.EveryS, 10, 30) * 0.5f });
            _nextEmitterCheck = 0f;
        }

        /// <summary>A voice nobody keeps: a silent one, else the quietest one fading out.</summary>
        private static Voice Free(Voice[] pool)
        {
            Voice quietest = null;
            foreach (var v in pool)
            {
                if (v.Keep || v.Owner != null) continue;
                if (!v.Src.isPlaying) return v;
                if (v.Target <= 0f && (quietest == null || v.Vol < quietest.Vol)) quietest = v;
            }
            return quietest;
        }

        /// <summary>Life (and anything marked to duck) falls quiet while the Echo is near you on your floor.</summary>
        private void DuckForTheEntity(HollowLaws.Sim.Story.StoryMatch m, float dt)
        {
            float target = 1f;
            var d = _def.DuckNearEntity;
            if (d != null && m.Tomorrow != null && stage.PlayerPos(stage.LocalId, out var me))
            {
                var e = m.Tomorrow.Entity;
                if (e.Pos.Floor == me.Floor && Vec2.Distance(e.Pos, me) < d.RadiusM) target = d.To;
            }
            float fade = d != null && d.FadeS > 0f ? d.FadeS : 2.5f;
            _duck = Mathf.MoveTowards(_duck, target, dt / fade);
        }

        private void Fade(float dt)
        {
            float step = dt / Mathf.Max(0.1f, _def.CrossfadeS);
            foreach (var v in _beds)
            {
                if (!v.Src.isPlaying) continue;
                v.Vol = Mathf.MoveTowards(v.Vol, v.Target, step);
                v.Src.volume = v.Vol * (v.Ducks ? _duck : 1f) * _hush * _voiceDuck;
                if (v.Vol <= 0f && v.Target <= 0f) { v.Src.Stop(); v.Src.clip = null; }
            }
            foreach (var v in _loops)
            {
                if (!v.Src.isPlaying) continue;
                v.Vol = Mathf.MoveTowards(v.Vol, v.Target, dt * 1.5f);
                v.Src.volume = v.Vol * _hush * _voiceDuck;
                if (v.Vol <= 0f && v.Target <= 0f) { v.Src.Stop(); v.Src.clip = null; }
            }
        }

        /// <summary>The nearest positional loops within their radius get the tier's voices; through a floor they are muffled.</summary>
        private void PlaceEmitters()
        {
            if (_loops.Length == 0 || stage.player == null) return;
            var ear = stage.player.position;
            int k = Mathf.Min(_loops.Length, _nearest.Length), n = 0;
            foreach (var e in _emitters)
            {
                // the state and the stage (the TVs through the walls are the Deadline's night, not Today's afternoon); a
                // stage change re-resolves (Locate) and comes straight back here, so the afternoon's loops fade at the jump
                if (!Soundscape.EmitterPlays(e.Def, _state, _stageName)) continue;
                float d2 = (e.At - ear).sqrMagnitude;
                if (d2 > e.Def.RadiusM * e.Def.RadiusM) continue;
                if (n < k) { _nearest[n++] = e; continue; }
                int far = 0;                                         // replace the farthest of the K kept, if this one is nearer
                for (int i = 1; i < n; i++) if ((_nearest[i].At - ear).sqrMagnitude > (_nearest[far].At - ear).sqrMagnitude) far = i;
                if ((_nearest[far].At - ear).sqrMagnitude > d2) _nearest[far] = e;
            }
            // voices whose emitter fell out fade away
            foreach (var v in _loops)
            {
                if (v.Owner == null) continue;
                bool kept = false;
                for (int i = 0; i < n; i++) if (_nearest[i] == v.Owner) kept = true;
                if (!kept) { v.Owner.Voice = null; v.Owner = null; v.Target = 0f; }
            }
            for (int i = 0; i < n; i++)
            {
                var e = _nearest[i];
                var v = e.Voice;
                if (v == null)
                {
                    v = Free(_loops);
                    if (v == null) continue;
                    v.Src.clip = e.Clip;
                    v.Src.loop = true;
                    v.Src.time = e.Clip.length * Rand() * 0.95f;
                    v.Vol = 0f;
                    v.Src.volume = 0f;
                    v.Src.Play();
                    v.Owner = e;
                    e.Voice = v;
                }
                v.Src.transform.position = e.At;
                v.Src.maxDistance = e.Def.RadiusM;
                v.Src.minDistance = Mathf.Min(1.5f, e.Def.RadiusM * 0.25f);
                v.Target = e.Def.Volume;
                if (v.Filter != null) v.Filter.cutoffFrequency = e.Floor == _floor ? (_room == e.Def.Room ? 22000f : 2400f) : 650f;
            }
        }

        private void Shots(float now)
        {
            if (_shots.Length == 0) return;
            foreach (var s in _schedule)
            {
                if (now < s.Next) continue;
                s.Next = now + Range(s.Def.EveryS, 10, 30);
                if (s.Clips.Length == 0) continue;
                if ((s.Def.Life || s.Def.Ducks) && _duck < 0.7f) continue;              // the building holds its breath
                if (_hush < 0.9f) continue;                                              // and in a hush, nothing at all
                Voice v = null;
                foreach (var x in _shots) if (!x.Src.isPlaying) { v = x; break; }
                if (v == null) continue;
                var clip = s.Clips[(int)(Rand() * s.Clips.Length) % s.Clips.Length];
                Place(v, s.Def);
                v.Src.clip = clip;
                v.Src.loop = false;
                v.Src.pitch = 0.94f + 0.12f * Rand();
                v.Src.volume = s.Def.Volume * _voiceDuck;
                v.Src.Play();
                ShotsPlayed++;
            }
        }

        private void Place(Voice v, OneShotDef d)
        {
            var ear = stage.player != null ? stage.player.position : Vector3.zero;
            float storey = stage.Storey;
            float a = Rand() * Mathf.PI * 2f;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 at;
            float cutoff = 22000f, max = 24f;
            switch (d.Place)
            {
                case "above":
                    at = ear + dir * Range(d.DistanceM, 1.5f, 5f) + Vector3.up * (storey - 0.3f);
                    max = 12f;
                    break;
                case "below":
                    at = ear + dir * Range(d.DistanceM, 1.5f, 5f) - Vector3.up * (storey - 0.3f);
                    max = 12f;
                    break;
                case "outside":
                {
                    // beyond the building's nearest wall, at the distance asked
                    var c = _footprint.center;
                    var local = new Vector3(ear.x - c.x, 0f, ear.z - c.z);
                    var ext = _footprint.extents;
                    var outward = Mathf.Abs(local.x) / Mathf.Max(0.1f, ext.x) > Mathf.Abs(local.z) / Mathf.Max(0.1f, ext.z)
                        ? new Vector3(Mathf.Sign(local.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(local.z));
                    float dist = Range(d.DistanceM, 20f, 50f);
                    at = ear + (outward + dir * 0.35f).normalized * dist + Vector3.up * 2f;
                    max = dist * 1.6f;
                    cutoff = _floor == 5 ? 22000f : 3500f;                 // indoors, through the glass
                    break;
                }
                default:
                    at = ear + dir * Range(d.DistanceM, 2f, 8f) + Vector3.up * 1.2f;
                    break;
            }
            v.Src.transform.position = at;
            v.Src.minDistance = 1.5f;
            v.Src.maxDistance = max;
            if (v.Filter != null) v.Filter.cutoffFrequency = cutoff;
        }
    }
}
