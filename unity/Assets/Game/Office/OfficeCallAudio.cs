using HollowLaws.Game.Audio.Harrow;
using HollowLaws.Game.Audio.Voice;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Story;
using UnityEngine;

namespace HollowLaws.Game.Office
{
    /// <summary>
    /// What a story call sounds like on the desk phone (research/31 §8; owner decision D-23: text plus a radio-style sound,
    /// no voice actors, no synthetic voices). Under a call, the line (rain on it, hiss, crackle); under a voicemail, the
    /// machine's tape. A spoken line plays its speaker's line sound (noise shaped like a voice on a bad line, never words)
    /// while its subtitle shows; a line in brackets plays its cue (the bell, a breath, static, the beep, the line going
    /// dead). The clips and who sounds how are data (data/audio: phone). Presentation only: OfficeStory decides what plays.
    /// A line with a recorded voice (Resources/Voices/&lt;line id&gt;) is said in that voice instead, down the telephone
    /// (VoicePlayer: 2D, 300 Hz - 3.4 kHz), over the line's bed a little lower; a tap to the next line cuts it, hanging up
    /// stops it. The line sound stays for a speaker with no recording.
    /// </summary>
    public sealed class OfficeCallAudio : MonoBehaviour
    {
        public OfficeStory story;

        private PhoneSoundDef _phone;
        private SoundscapeDef _def;
        private AudioSource _bed, _line, _cue;
        private VoicePlayer _voice;
        /// <summary>The earpiece: one voice at a time, whoever is on the line.</summary>
        public const string Speaker = "phone";
        private int _voiceTurn;
        private bool _subscribed;

        /// <summary>For tests and the device check.</summary>
        public string LastClip { get; private set; } = "";
        public bool BedPlaying => _bed != null && _bed.isPlaying;

        private void Start()
        {
            try
            {
                foreach (var s in SimContent.Load().Soundscapes.Values)
                    if (s.Phone != null) { _def = s; _phone = s.Phone; break; }
            }
            catch (System.Exception e) { Debug.LogWarning("[OfficeCallAudio] " + e.Message); }
            if (_phone == null || story == null) { enabled = false; return; }
            _bed = Source("CallBed", true);
            _line = Source("CallLine", false);
            _cue = Source("CallCue", false);
            if (!TryGetComponent(out _voice)) _voice = gameObject.AddComponent<VoicePlayer>();
            story.LineShown += OnLine;
            story.CallEnded += Stop;
            _subscribed = true;
        }

        private AudioSource Source(string n, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;                                      // the earpiece is at your ear
            s.priority = 24;
            return s;
        }

        private void OnDestroy()
        {
            if (_subscribed && story != null) { story.LineShown -= OnLine; story.CallEnded -= Stop; }
        }

        private void OnLine(string kind, CallLineDef line)
        {
            var bedName = kind == "voicemail" ? _phone.VoicemailBed : _phone.CallBed;
            var bed = HarrowSounds.Get(bedName);
            if (bed != null && (_bed.clip != bed || !_bed.isPlaying))
            {
                _bed.clip = bed;
                _bed.volume = 0.55f;
                _bed.Play();
            }
            if (!string.IsNullOrEmpty(line.Who))
            {
                float said = _voice != null ? _voice.Play(line.Id, Speaker, VoiceKind.Telephone) : 0f;
                if (said > 0f)
                {
                    _line.Stop();
                    _bed.volume = 0.35f;                                // the rain and hiss sit under the words
                    LastClip = line.Id;
                    return;
                }
                if (_voice != null) _voice.Stop(Speaker);           // the next speaker has no recording: the last one stops
                _bed.volume = 0.55f;
                var clips = Soundscape.PhoneVoice(_def, line.Who);
                if (clips.Count == 0) return;
                var c = HarrowSounds.Get(clips[_voiceTurn++ % clips.Count]);
                if (c == null) return;
                _line.Stop();
                _line.clip = c;
                _line.pitch = 0.97f + 0.06f * Random.value;
                _line.volume = kind == "voicemail" ? 0.5f : 0.6f;
                _line.Play();
                LastClip = c.name;
                return;
            }
            if (_voice != null) _voice.Stop(Speaker);               // a tap on to a sound: the words before it stop
            var cue = Soundscape.PhoneCue(_def, line.Cue ?? "");
            var clip = HarrowSounds.Get(cue);
            if (clip == null) return;
            _cue.Stop();
            _cue.clip = clip;
            _cue.volume = 0.8f;
            _cue.Play();
            LastClip = clip.name;
        }

        private void Stop()
        {
            if (_bed != null) _bed.Stop();
            if (_line != null) _line.Stop();
            if (_voice != null) _voice.Stop(Speaker);
        }

        private void Update()
        {
            // the phone panel closed mid-call, or the call view hidden: the line goes with it
            if (_bed.isPlaying && !story.CallPlaying) Stop();
        }
    }
}
