using HollowLaws.Game.Presentation;
using HollowLaws.Game.Story;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Audio.Harrow
{
    /// <summary>
    /// Harker's hunt (Today and the Deadline; docs/tomorrow/audio.md): a music layer while someone with a `hunt` is
    /// looking (his hunt flag holds, case 1 `harker_searching`) or chasing a Warden (the sim's HuntTarget). Three 2D loops
    /// (tools/hl/sfx_harrow_day.py, own synthesis): a low string drone, a heartbeat pulse that gets louder and faster as
    /// he gets nearer to your Warden, and a rising Shepard string layer when he is close and after someone; stings when
    /// he sees you ("hunting" you), when he catches someone ("caught") and when the hunt stops ("hunt_end" at the time
    /// jump, "recovered" when he has his sheets back). After a stop the layer stays out a few seconds; if his flag still
    /// holds (he searches again after the jump) it comes back at the search level.
    /// Presentation only (CLAUDE.md rule 2): it reads the sim (flags, his position, yours) and never writes it. A level,
    /// never a direction: the same music whichever side he is on. Voices: Low tier 2 loops (no rising layer) + 1 sting;
    /// Mid and up 3 + 1 (the soundscape's bed budget decides). No allocation per frame (PlayMode test): the people list
    /// and the flag set are read in place, sources made once.
    /// </summary>
    public sealed class HarrowHuntMusic : MonoBehaviour
    {
        public StoryStage stage;

        public const string DroneClip = "hunt_drone", PulseClip = "hunt_pulse", CloseClip = "hunt_close";
        public const string SpottedClip = "hunt_spotted", CaughtClip = "hunt_caught", LostClip = "hunt_lost";

        /// <summary>Closeness: 0 at <see cref="FarM"/> or more (floors count, as the sim's distance does), 1 at <see cref="NearM"/>.</summary>
        public const float FarM = 18f, NearM = 2.5f;
        private const float DroneSearch = 0.32f, DroneChase = 0.55f;
        private const float PulseSearch = 0.12f, PulseChase = 0.3f, PulseNear = 0.6f;
        private const float CloseMax = 0.55f;
        private const float PulseFast = 1.4f;                     // 80 bpm in the clip, ~112 at your shoulder
        private const float InPerS = 0.8f, OutPerS = 0.18f, StopPerS = 0.6f;
        private const float HoldAfterStopS = 4f, HoldAfterCaughtS = 6f, SpottedEveryS = 8f;

        private AudioSource _drone, _pulse, _close, _sting;
        private float _holdUntil = -1f, _nextSpotted;
        private float _vDrone, _vPulse, _vClose;
        private int _layers = 3;
        private bool _ready;

        /// <summary>For tests and the device check.</summary>
        public bool Searching { get; private set; }
        public bool Chasing { get; private set; }
        public float Closeness { get; private set; }
        /// <summary>The drone's level now (0 silent): the layer is "on" above 0.</summary>
        public float Level => _vDrone;
        public float PulseLevel => _vPulse;
        public float CloseLevel => _vClose;
        public float PulsePitch => _pulse != null ? _pulse.pitch : 1f;
        public int Layers => _layers;
        public bool Holding => Time.time < _holdUntil;
        public string LastSting { get; private set; } = "";
        public bool Ready => _ready;

        private void Start()
        {
            var m = stage != null ? stage.Match : null;
            if (m == null) { enabled = false; return; }
            var def = HarrowSounds.For(m.Map.Def.Id);
            if (def == null) { enabled = false; return; }
            var budget = HollowLaws.Sim.Data.Soundscape.Budget(def, TierBudget.CurrentTier);
            _layers = budget != null && budget.Beds < 3 ? 2 : 3;
            var root = new GameObject("HarrowHuntMusic").transform;
            root.SetParent(transform, false);
            _drone = Source(root, "HuntDrone", HarrowSounds.Get(DroneClip), true);
            _pulse = Source(root, "HuntPulse", HarrowSounds.Get(PulseClip), true);
            _close = _layers >= 3 ? Source(root, "HuntClose", HarrowSounds.Get(CloseClip), true) : null;
            _sting = Source(root, "HuntSting", null, false);
            _sting.priority = 8;
            stage.EventRaised += OnEvent;
            _ready = true;
        }

        private void OnDestroy()
        {
            if (stage != null) stage.EventRaised -= OnEvent;
        }

        private static AudioSource Source(Transform root, string name, AudioClip clip, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;                                   // music: for the player, not from a place
            s.loop = loop;
            s.clip = clip;
            s.volume = 0f;
            s.dopplerLevel = 0f;
            s.priority = 24;                                        // over the building's beds (96) and one-shots
            return s;
        }

        private void Update() => Step();

        /// <summary>One frame (Update; tests call it to count allocations).</summary>
        public void Step()
        {
            if (!_ready) return;
            var m = stage.Match;
            float dt = Time.deltaTime;
            Read(m);
            bool hold = Holding || m == null || stage.Ended;
            float drone = 0f, pulse = 0f, close = 0f;
            if (!hold && (Searching || Chasing))
            {
                float k = Closeness;
                drone = Chasing ? DroneChase : DroneSearch;
                pulse = Mathf.Lerp(Chasing ? PulseChase : PulseSearch, PulseNear, k * k);
                close = CloseMax * (Chasing ? k : 0.4f * k * k);
            }
            float down = hold ? StopPerS : OutPerS;
            _vDrone = Mathf.MoveTowards(_vDrone, drone, dt * (drone > _vDrone ? InPerS : down));
            _vPulse = Mathf.MoveTowards(_vPulse, pulse, dt * (pulse > _vPulse ? InPerS : down));
            _vClose = Mathf.MoveTowards(_vClose, close, dt * (close > _vClose ? InPerS * 0.6f : down * 1.5f));
            Apply(_drone, _vDrone);
            Apply(_pulse, _vPulse);
            Apply(_close, _vClose);
            if (_pulse != null) _pulse.pitch = Mathf.MoveTowards(_pulse.pitch, Mathf.Lerp(1f, PulseFast, Closeness), dt * 0.25f);
        }

        private static void Apply(AudioSource s, float v)
        {
            if (s == null || s.clip == null) return;
            s.volume = v;
            if (v > 0.0005f) { if (!s.isPlaying) s.Play(); }
            else if (s.isPlaying) s.Stop();                         // silent: give the voice back
        }

        /// <summary>Who is hunting (a person with a hunt whose flag holds, in the building), whether he is after a Warden,
        /// and how near the nearest of them is to your Warden (sim distance: floors count).</summary>
        private void Read(HollowLaws.Sim.Story.StoryMatch m)
        {
            bool searching = false, chasing = false;
            float near = 0f;
            if (m != null && m.Tomorrow == null)
            {
                bool haveMe = stage.PlayerPos(stage.LocalId, out var me);
                var people = m.People;
                for (int i = 0; i < people.Count; i++)
                {
                    var a = people[i];
                    var h = a.Def.Hunt;
                    if (h == null || a.Offsite || !m.Flags.Contains(h.While)) continue;
                    searching = true;
                    if (a.HuntTarget != null) chasing = true;
                    if (!haveMe) continue;
                    float d = Vec2.Distance(a.Pos, me) + Mathf.Abs(a.Pos.Floor - me.Floor) * 4f;   // a concrete floor between: further
                    float k = Mathf.InverseLerp(FarM, NearM, d);
                    if (k > near) near = k;
                }
            }
            Searching = searching;
            Chasing = chasing;
            Closeness = near;
        }

        private void OnEvent(SimEvent e) => Hear(e);

        /// <summary>A sim event (the stage's EventRaised; tests call it directly).</summary>
        public void Hear(SimEvent e)
        {
            if (!_ready || e == null) return;
            switch (e.Kind)
            {
                case "hunting":                                     // he has seen a Warden carrying what he seeks
                    if (e.Detail == stage.LocalId && Time.time >= _nextSpotted && !Holding)
                    {
                        _nextSpotted = Time.time + SpottedEveryS;
                        Sting(SpottedClip, 0.85f);
                    }
                    break;
                case "caught":
                    Sting(CaughtClip, e.Detail == stage.LocalId ? 1f : 0.55f);
                    _holdUntil = Time.time + HoldAfterCaughtS;
                    break;
                case "hunt_end":                                    // the time jump: he is put back in his darkroom
                case "recovered":                                   // he has his sheets back off the floor
                    if (_vDrone > 0.05f) Sting(LostClip, 0.6f);
                    _holdUntil = Time.time + HoldAfterStopS;
                    break;
                case "stage":
                    _holdUntil = Time.time + HoldAfterStopS;
                    break;
            }
        }

        private void Sting(string clip, float volume)
        {
            var c = HarrowSounds.Get(clip);
            if (c == null || _sting == null) return;
            _sting.Stop();
            _sting.clip = c;
            _sting.volume = volume;
            _sting.Play();
            LastSting = clip;
        }
    }
}
