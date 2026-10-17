using System.Collections.Generic;
using HollowLaws.Game.Story;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Audio.Harrow
{
    /// <summary>
    /// The case's sounds in the building (data/audio cues; research/31 §4.2, docs/tomorrow/case1_script.md): when the
    /// story's timeline plays a `sound.*` presentation in Today or the Deadline (the street door at 21:15, the piano at
    /// 22:00, the baby at 22:30, the kettle at 23:15...), it is heard from its room: in the room clear, through a wall
    /// muffled, through a floor more so. And a stinger when a stage begins (Tomorrow, Today, the Deadline).
    /// Tomorrow's echoes and "understood" sounds are the Echo's (EchoAudio). Presentation only.
    /// </summary>
    public sealed class HarrowCueAudio : MonoBehaviour
    {
        public StoryStage stage;
        private const int Voices = 4;

        private SoundscapeDef _def;
        private readonly AudioSource[] _pool = new AudioSource[Voices];
        private readonly AudioLowPassFilter[] _filters = new AudioLowPassFilter[Voices];
        private readonly Dictionary<string, string> _eventRoom = new Dictionary<string, string>();
        private AudioSource _sting;
        private int _next;
        private string _stinged = "";

        /// <summary>For tests and the device check.</summary>
        public int Played { get; private set; }
        public string Last { get; private set; } = "";

        private void Start()
        {
            var m = stage != null ? stage.Match : null;
            if (m == null) { enabled = false; return; }
            _def = HarrowSounds.For(m.Map.Def.Id);
            if (_def == null) { enabled = false; return; }
            var root = new GameObject("HarrowCues").transform;
            root.SetParent(transform, false);
            for (int i = 0; i < Voices; i++)
            {
                var go = new GameObject("Cue" + i);
                go.transform.SetParent(root, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.dopplerLevel = 0f;
                s.priority = 64;                                     // the story's sounds before the building's
                _pool[i] = s;
                _filters[i] = go.AddComponent<AudioLowPassFilter>();
            }
            _sting = new GameObject("Stinger").AddComponent<AudioSource>();
            _sting.transform.SetParent(root, false);
            _sting.playOnAwake = false;
            _sting.spatialBlend = 0f;
            _sting.priority = 16;
            foreach (var e in m.Scenario.Def.Events)
                if (!string.IsNullOrEmpty(e.Room)) _eventRoom[e.Id] = e.Room;
            stage.EventRaised += OnEvent;
            Stinger(HarrowSounds.StageName(m.Stage));
        }

        private void OnDestroy()
        {
            if (stage != null) stage.EventRaised -= OnEvent;
        }

        private void OnEvent(SimEvent e)
        {
            switch (e.Kind)
            {
                case "timeline":
                    if (e.Detail != null && e.Detail.StartsWith("sound.", System.StringComparison.Ordinal)) PlayCue(e.Detail, e.Actor);
                    break;
                case "stage":
                    Stinger(e.Detail);
                    break;
            }
        }

        /// <summary>The stage's stinger, once per stage (the stage event and Start may both ask).</summary>
        public void Stinger(string stageName)
        {
            if (_def == null || string.IsNullOrEmpty(stageName) || stageName == _stinged) return;
            _stinged = stageName;
            var st = Soundscape.Stinger(_def, stageName);
            var c = st != null ? HarrowSounds.Get(st.Clip) : null;
            if (c == null) return;
            _sting.clip = c;
            _sting.volume = st.Volume;
            _sting.Play();
            Played++;
            Last = st.Clip;
        }

        /// <summary>A case cue from its room (the event's, else the cue's own), muffled by the walls and floors between.</summary>
        public bool PlayCue(string key, string eventId = null)
        {
            var m = stage.Match;
            var cue = _def != null ? Soundscape.Cue(_def, key) : null;
            var clip = cue != null ? HarrowSounds.Get(cue.Clip) : null;
            if (clip == null || m == null) return false;
            string roomId = eventId != null && _eventRoom.TryGetValue(eventId, out var r) ? r : cue.Room;
            Vector3 at = stage.player != null ? stage.player.position : Vector3.zero;
            int floor = -1;
            if (!string.IsNullOrEmpty(roomId) && m.Map.TryRoom(roomId, out var room))
            {
                at = stage.ToUnity(room.Center, 1.3f);
                floor = room.Floor;
            }
            float cutoff = 22000f, gain = 1f;
            if (floor >= 0 && stage.PlayerPos(stage.LocalId, out var me))
            {
                var here = m.Map.RoomAt(me);
                if (me.Floor != floor) { cutoff = 500f; gain = 0.6f; }                       // through a floor
                else if (here == null || here.Id != roomId) { cutoff = 1500f; gain = 0.8f; }   // through a wall or a door
            }
            var s = _pool[_next];
            var f = _filters[_next];
            _next = (_next + 1) % Voices;
            s.transform.position = at;
            s.minDistance = 2f;
            s.maxDistance = cue.RadiusM;
            s.clip = clip;
            s.volume = cue.Volume * gain;
            f.cutoffFrequency = cutoff;
            s.Play();
            Played++;
            Last = cue.Clip;
            return true;
        }
    }
}
