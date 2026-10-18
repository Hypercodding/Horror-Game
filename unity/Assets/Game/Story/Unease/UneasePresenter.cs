using HollowLaws.Game.Audio.Harrow;
using HollowLaws.Game.Harrow;
using HollowLaws.Game.Player;
using HollowLaws.Game.Presentation;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Story.Unease
{
    /// <summary>
    /// Stages Tomorrow's unease (data/scenarios/&lt;case&gt;_unease.yaml): the sim's "unease" story events (the same on every
    /// phone online: the scheduler runs where the story runs) made into sound, light and movement where the sim says.
    /// Sounds in the building are heard positionally by everyone near; what is "in your head" (the steps that follow you, the
    /// breath behind you, the hush) only on the phone of the Warden it plays for. Presentation only: it reads the story and
    /// never writes it. Clips (Resources/HarrowAudio, tools/hl/sfx_harrow_unease.py and the building's own):
    /// inc_lamp_die, inc_door_slam, inc_clock_tick, inc_lift_bell, inc_radio_on, inc_floor_creak, inc_breath_close,
    /// step_parquet_0..4. A missing clip is silence, never an error. No allocation per frame (only when an incident lands).
    /// </summary>
    public sealed class UneasePresenter : MonoBehaviour
    {
        public StoryStage stage;

        /// <summary>What <see cref="Stage"/> can stage (tools/hl/unease_check.py keeps the data to this list).</summary>
        public static readonly string[] Presentations =
        {
            "unease.lamp_dies", "unease.steps_above", "unease.clock_one_tick", "unease.radio_on", "unease.lift_bell",
            "unease.shadow_under_door", "unease.door_slams", "unease.breath_close",
        };

        /// <summary>The clips it plays (Resources/HarrowAudio).</summary>
        public static readonly string[] Clips =
        {
            "inc_lamp_die", "inc_door_slam", "inc_clock_tick", "inc_lift_bell", "inc_radio_on", "inc_floor_creak", "inc_breath_close",
            "step_parquet_0", "step_parquet_1", "step_parquet_2", "step_parquet_3", "step_parquet_4",
        };

        private const int Voices = 3;
        private readonly AudioSource[] _pool = new AudioSource[Voices];
        private readonly AudioLowPassFilter[] _filters = new AudioLowPassFilter[Voices];
        private AudioSource _near;
        private int _next;
        private UneaseLamp _lamp;
        private UneaseSteps _steps;
        private UneaseShadow _shadow;
        private UneaseShake _shake;
        private HarrowAmbience _ambience;
        // a beat after the event (the hush first, then the tick; the breath after the silence)
        private float _delayedAt = -1f;
        private AudioClip _delayedClip;
        private Vector3 _delayedPos;
        private float _delayedVolume;
        private bool _delayedNear;

        /// <summary>Incidents staged on this phone (tests and the device check), and the last one's id.</summary>
        public int Staged { get; private set; }
        public string Last { get; private set; } = "";
        public string Log { get; private set; } = "";

        private void Start()
        {
            var root = new GameObject("Unease").transform;
            root.SetParent(transform, false);
            for (int i = 0; i < Voices; i++)
            {
                var s = new GameObject("Voice" + i).AddComponent<AudioSource>();
                s.transform.SetParent(root, false);
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.dopplerLevel = 0f;
                s.priority = 32;                                         // above the building's beds and one-shots
                _pool[i] = s;
                _filters[i] = s.gameObject.AddComponent<AudioLowPassFilter>();
                _filters[i].cutoffFrequency = 22000f;
            }
            _near = new GameObject("Near").AddComponent<AudioSource>();
            _near.transform.SetParent(root, false);
            _near.playOnAwake = false;
            _near.spatialBlend = 0.75f;
            _near.rolloffMode = AudioRolloffMode.Linear;
            _near.minDistance = 0.5f;
            _near.maxDistance = 6f;
            _near.dopplerLevel = 0f;
            _near.priority = 16;
            _lamp = root.gameObject.AddComponent<UneaseLamp>();
            _lamp.stage = stage;
            _shadow = root.gameObject.AddComponent<UneaseShadow>();
            _shadow.stage = stage;
            _shake = root.gameObject.AddComponent<UneaseShake>();
            _shake.target = stage.playerCamera != null ? stage.playerCamera.transform : null;
            var stepVoice = new GameObject("StepsAbove").AddComponent<AudioSource>();
            stepVoice.transform.SetParent(root, false);
            stepVoice.playOnAwake = false;
            stepVoice.spatialBlend = 1f;
            stepVoice.rolloffMode = AudioRolloffMode.Linear;
            stepVoice.minDistance = 2f;
            stepVoice.maxDistance = 9f;
            stepVoice.dopplerLevel = 0f;
            _steps = root.gameObject.AddComponent<UneaseSteps>();
            _steps.stage = stage;
            _steps.voice = stepVoice;
            _steps.filter = stepVoice.gameObject.AddComponent<AudioLowPassFilter>();
            _steps.steps = new[] { Clip("step_parquet_0"), Clip("step_parquet_1"), Clip("step_parquet_2"), Clip("step_parquet_3"), Clip("step_parquet_4") };
            if (_steps.steps[0] == null) _steps.steps = new AudioClip[0];
            stage.EventRaised += OnEvent;
        }

        private void OnDestroy()
        {
            if (stage != null) stage.EventRaised -= OnEvent;
        }

        private static AudioClip Clip(string name) => HarrowSounds.Get(name);

        private HarrowAmbience Ambience => _ambience != null ? _ambience : _ambience = GetComponent<HarrowAmbience>();

        private void OnEvent(SimEvent e)
        {
            if (e.Kind != "unease" || !UneaseEvent.TryParse(e.Actor, e.Detail, out var u)) return;
            Stage(u);
        }

        /// <summary>Stage one incident now (the event's; tests call it directly).</summary>
        public void Stage(UneaseEvent u)
        {
            var m = stage.Match;
            if (m == null || !m.Map.TryRoom(u.Room, out var room)) return;
            bool mine = u.Target == stage.LocalId;
            Vector3 at = stage.ToUnity(u.At, 1.2f);
            switch (u.Presentation)
            {
                case "unease.lamp_dies":
                    _lamp.Kill(room);
                    Play("inc_lamp_die", stage.ToUnity(room.Center, 2.5f), 0.9f, 14f, 22000f);
                    break;
                case "unease.steps_above":
                    if (mine) _steps.Begin();
                    break;
                case "unease.clock_one_tick":
                    if (InRoom(room.Id)) { Hush(4.2f); Later("inc_clock_tick", stage.ToUnity(u.At, 1.9f), 1f, false, 3.4f); }
                    break;
                case "unease.radio_on":
                    Play("inc_radio_on", stage.ToUnity(room.Center, 1.0f), 0.85f, 16f, 22000f);   // the clip is through its wall already
                    break;
                case "unease.lift_bell":
                    Play("inc_lift_bell", stage.ToUnity(u.At, 2.2f), 1f, 18f, 22000f);
                    Shudder(u.Ref);
                    break;
                case "unease.shadow_under_door":
                {
                    var door = u.Ref != null ? m.Map.Door(u.Ref) : null;
                    var dark = door != null ? door.Other(room) : null;
                    if (mine && door != null) _shadow.Cross(door, dark);
                    Later("inc_floor_creak", stage.ToUnity(u.At, 0.1f), 0.7f, false, 0.7f);
                    break;
                }
                case "unease.door_slams":
                    SlamDoor(u.Ref, at, mine);
                    break;
                case "unease.breath_close":
                    if (mine) { Hush(3.6f); Later("inc_breath_close", Vector3.zero, 0.9f, true, 1.1f); Haptics.Pulse(); }
                    break;
                default:
                    return;
            }
            Staged++;
            Last = u.Id;
            Log += (Log.Length > 0 ? "," : "") + u.Id;
            Debug.Log($"[Unease] {u.Id} ({u.Presentation}) in {u.Room}{(u.Ref != null ? " " + u.Ref : "")} for {u.Target}{(mine ? " (you)" : "")}");
        }

        private bool InRoom(string roomId)
        {
            if (!stage.PlayerPos(stage.LocalId, out var p)) return false;
            var r = stage.Match.Map.RoomAt(p);
            return r != null && r.Id == roomId;
        }

        private void Hush(float seconds)
        {
            var a = Ambience;
            if (a != null) a.Hush(seconds);
        }

        private void Play(string clip, Vector3 at, float volume, float maxDistance, float cutoff)
        {
            var c = Clip(clip);
            if (c == null) { Debug.LogWarning("[Unease] missing clip " + clip); return; }
            var s = _pool[_next];
            var f = _filters[_next];
            _next = (_next + 1) % Voices;
            s.transform.position = at;
            s.minDistance = 2.5f;
            s.maxDistance = maxDistance;
            s.clip = c;
            s.volume = volume;
            s.pitch = 1f;
            f.cutoffFrequency = OtherFloor(at) ? Mathf.Min(cutoff, 600f) : cutoff;
            s.Play();
        }

        private bool OtherFloor(Vector3 at) => stage.player != null && Mathf.Abs(stage.player.position.y - at.y) > stage.Storey * 0.8f;

        private void Later(string clip, Vector3 at, float volume, bool near, float delay)
        {
            _delayedClip = Clip(clip);
            if (_delayedClip == null) { Debug.LogWarning("[Unease] missing clip " + clip); return; }
            _delayedPos = at;
            _delayedVolume = volume;
            _delayedNear = near;
            _delayedAt = Time.time + delay;
        }

        private void Update()
        {
            if (_delayedAt < 0f || Time.time < _delayedAt) return;
            _delayedAt = -1f;
            if (_delayedNear)
            {
                // just behind your head, a little to the left
                var cam = stage.playerCamera != null ? stage.playerCamera.transform : stage.player;
                if (cam == null) return;
                _near.transform.position = cam.position - cam.forward * 0.45f - cam.right * 0.2f;
                _near.clip = _delayedClip;
                _near.volume = _delayedVolume;
                _near.Play();
                return;
            }
            var s = _pool[_next];
            var f = _filters[_next];
            _next = (_next + 1) % Voices;
            s.transform.position = _delayedPos;
            s.minDistance = 2.5f;
            s.maxDistance = 14f;
            s.clip = _delayedClip;
            s.volume = _delayedVolume;
            f.cutoffFrequency = 22000f;
            s.Play();
        }

        private void Shudder(string stopId)
        {
            if (stopId == null) return;
            var links = stage.Match.Map.Links;
            for (int i = 0; i < links.Count; i++)
            {
                if (links[i].Kind != "lift") continue;
                for (int k = 0; k < links[i].Stops.Count; k++)
                    if (links[i].Stops[k].Id == stopId)
                    {
                        var view = FindAnyObjectByType<LiftView>();
                        if (view != null) view.Shudder(k, 2.2f);
                        return;
                    }
            }
        }

        /// <summary>The door's leaf slams (shut: it bangs in its frame), the slam from it; near you, a heavy pulse and a shake.</summary>
        private void SlamDoor(string doorId, Vector3 fallback, bool mine)
        {
            Vector3 at = fallback;
            foreach (var d in DoorView.All)
            {
                var tag = d.GetComponent<SimDoorTag>();
                if (tag == null || tag.doorId != doorId) continue;
                d.Slam();
                at = d.Centre;
                break;
            }
            Play("inc_door_slam", at, 1f, 24f, 22000f);
            if (stage.player == null) return;
            float dist = Vector3.Distance(stage.player.position, at);
            if (dist > 10f || OtherFloor(at)) return;
            Haptics.Heavy();
            if (_shake != null) _shake.Kick(Mathf.Lerp(2.2f, 0.7f, dist / 10f), 0.32f);
        }
    }
}
