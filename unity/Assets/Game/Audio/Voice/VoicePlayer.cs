using System.Collections.Generic;
using HollowLaws.Game.People;
using UnityEngine;

namespace HollowLaws.Game.Audio.Voice
{
    /// <summary>
    /// Plays the recorded voice of a spoken line (Resources/Voices/&lt;line id&gt;, <see cref="VoiceClips"/>). One channel per
    /// speaker: a new line from the same speaker cuts the one playing, so nobody ever says two things at once; different
    /// speakers may overlap. In person (<see cref="VoiceKind.InPerson"/>) the line comes from the speaker's head (followed
    /// every frame) at spatial blend 0.8 with a small linear fall-off, and their mouth moves (PersonView.SetTalking) for
    /// the clip's length; down the telephone (<see cref="VoiceKind.Telephone"/>) it is 2D through a 300 Hz high-pass and a
    /// 3.4 kHz low-pass with a touch of distortion. A line with no recording is silent and returns 0 (the caller keeps
    /// its subtitle). Volume: the Voices setting under the master volume (<see cref="VoiceSettings"/>).
    /// Presentation only: whoever shows the line (StoryHud, OfficeCallAudio) decides that it is said; online every phone
    /// plays its own clips from the same story events. Pooled sources, no allocation per frame.
    /// </summary>
    public sealed class VoicePlayer : MonoBehaviour
    {
        public const int Channels = 6;
        public const float SpatialBlend = 0.8f, MinDistance = 2.5f, MaxDistance = 30f;
        public const float HighPassHz = 300f, LowPassHz = 3400f, Distortion = 0.12f;
        private const float InPersonVolume = 1f, TelephoneVolume = 0.9f;

        private sealed class Channel
        {
            public string Speaker;
            public AudioSource Src;
            public AudioHighPassFilter High;
            public AudioLowPassFilter Low;
            public AudioDistortionFilter Grit;
            public PersonView View;
            public Transform Follow;
            public Vector3 Offset;
            public VoiceKind Kind;
            public string LineId;
            public float Until, Started;
            public bool Playing;
        }

        private Channel[] _ch;
        private float _pausedAt = -1f;

        /// <summary>Every line id that got a clip on an AudioSource and was played, this run (tests and the device walkthrough).</summary>
        public static readonly HashSet<string> PlayedLog = new HashSet<string>();
        public static string LastPlayed { get; private set; } = "";

        /// <summary>True when a line in this run played a clip and its id starts with this prefix.</summary>
        public static bool HasPlayed(string idOrPrefix)
        {
            foreach (var id in PlayedLog) if (id.StartsWith(idOrPrefix, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Some line is being said now (the ambience ducks a little under it).</summary>
        public bool AnySpeaking
        {
            get
            {
                if (_ch == null) return false;
                for (int i = 0; i < _ch.Length; i++) if (_ch[i].Playing) return true;
                return false;
            }
        }

        private void Awake() => Build();

        private void Build()
        {
            if (_ch != null) return;
            _ch = new Channel[Channels];
            for (int i = 0; i < Channels; i++)
            {
                var go = new GameObject("Voice" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = false;
                s.priority = 16;                                   // a voice keeps its channel over the building's sounds
                s.dopplerLevel = 0f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = MinDistance;
                s.maxDistance = MaxDistance;
                var hp = go.AddComponent<AudioHighPassFilter>();
                hp.cutoffFrequency = HighPassHz;
                hp.highpassResonanceQ = 1.2f;
                var lp = go.AddComponent<AudioLowPassFilter>();
                lp.cutoffFrequency = LowPassHz;
                lp.lowpassResonanceQ = 1.2f;
                var dist = go.AddComponent<AudioDistortionFilter>();
                dist.distortionLevel = Distortion;
                hp.enabled = lp.enabled = dist.enabled = false;
                _ch[i] = new Channel { Src = s, High = hp, Low = lp, Grit = dist };
            }
        }

        /// <summary>
        /// Say this line now. speaker: who says it (a person id, or "phone" for the desk phone's earpiece): their line
        /// playing is cut. view: their body (mouth and head), else at: a transform to follow (a stand-in, 1.6 m up).
        /// Returns the clip's length in seconds, or 0 when the line has no recording (nothing plays, nothing is cut).
        /// </summary>
        public float Play(string lineId, string speaker, VoiceKind kind, PersonView view = null, Transform at = null)
        {
            var clip = VoiceClips.Get(lineId);
            if (clip == null) return 0f;
            Build();
            if (speaker == null) speaker = "";
            var c = Find(speaker);
            Halt(c);
            c.Speaker = speaker;
            c.Kind = kind;
            c.LineId = lineId;
            c.View = kind == VoiceKind.InPerson ? view : null;
            c.Follow = null;
            c.Offset = Vector3.zero;
            if (kind == VoiceKind.InPerson)
            {
                if (view != null) c.Follow = HeadOf(view, out c.Offset);
                else if (at != null) { c.Follow = at; c.Offset = Vector3.up * 1.6f; }
            }
            bool phone = kind == VoiceKind.Telephone;
            c.High.enabled = c.Low.enabled = c.Grit.enabled = phone;
            // in person with nowhere to come from (an offsite voice, no body yet): heard plainly, never from the floor's origin
            c.Src.spatialBlend = phone || c.Follow == null ? 0f : SpatialBlend;
            if (c.Follow != null) c.Src.transform.position = c.Follow.position + c.Offset;
            c.Src.clip = clip;
            c.Src.pitch = 1f;
            c.Src.volume = Level(kind);
            c.Src.Play();
            c.Playing = true;
            c.Started = Time.unscaledTime;
            c.Until = c.Started + clip.length;
            if (c.View != null) c.View.SetTalking(true);
            if (c.Src.clip != null) PlayedLog.Add(lineId);
            LastPlayed = lineId;
            return clip.length;
        }

        /// <summary>Stop what this speaker is saying (their dialogue card closed, the call hung up).</summary>
        public void Stop(string speaker)
        {
            if (_ch == null || speaker == null) return;
            for (int i = 0; i < _ch.Length; i++) if (_ch[i].Playing && _ch[i].Speaker == speaker) Halt(_ch[i]);
        }

        public void StopAll()
        {
            if (_ch == null) return;
            for (int i = 0; i < _ch.Length; i++) Halt(_ch[i]);
        }

        /// <summary>This speaker is saying a recorded line now.</summary>
        public bool Speaking(string speaker)
        {
            if (_ch == null || speaker == null) return false;
            for (int i = 0; i < _ch.Length; i++) if (_ch[i].Playing && _ch[i].Speaker == speaker) return true;
            return false;
        }

        /// <summary>Seconds left of this speaker's line (0 when silent).</summary>
        public float Remaining(string speaker)
        {
            if (_ch == null || speaker == null) return 0f;
            for (int i = 0; i < _ch.Length; i++)
                if (_ch[i].Playing && _ch[i].Speaker == speaker) return Mathf.Max(0f, _ch[i].Until - Time.unscaledTime);
            return 0f;
        }

        /// <summary>The speaker's own channel, else a silent one, else the one that has been talking longest.</summary>
        private Channel Find(string speaker)
        {
            Channel free = null, oldest = null;
            for (int i = 0; i < _ch.Length; i++)
            {
                var c = _ch[i];
                if (c.Playing && c.Speaker == speaker) return c;
                if (!c.Playing) { if (free == null) free = c; continue; }
                if (oldest == null || c.Started < oldest.Started) oldest = c;
            }
            return free ?? oldest;
        }

        private static void Halt(Channel c)
        {
            if (c.Src.isPlaying) c.Src.Stop();
            c.Src.clip = null;
            if (c.Playing && c.View != null) c.View.SetTalking(false);
            c.Playing = false;
            c.View = null;
            c.Follow = null;
        }

        private static float Level(VoiceKind kind) => (kind == VoiceKind.Telephone ? TelephoneVolume : InPersonVolume) * VoiceSettings.Volume;

        /// <summary>Where a person's voice comes from: the rig's head bone, else 1.6 m above their root.</summary>
        private static Transform HeadOf(PersonView v, out Vector3 offset)
        {
            offset = Vector3.zero;
            var root = v.visual != null ? v.visual : v.transform;
            var anim = root.GetComponentInChildren<Animator>();
            var head = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            if (head != null) return head;
            offset = Vector3.up * 1.6f;
            return v.transform;
        }

        private void LateUpdate()
        {
            if (_ch == null || _pausedAt >= 0f) return;
            float now = Time.unscaledTime;
            for (int i = 0; i < _ch.Length; i++)
            {
                var c = _ch[i];
                if (!c.Playing) continue;
                // the line's own length decides when it is over (a muted batch run reports no playback; a phone back
                // from the background moves Until on), so the mouth closes when the recording ends either way
                if (now >= c.Until) { Halt(c); continue; }
                if (c.Follow != null) c.Src.transform.position = c.Follow.position + c.Offset;
                else if (c.Kind == VoiceKind.InPerson && c.Src.spatialBlend > 0f) c.Src.spatialBlend = 0f;   // their body went
                c.Src.volume = Level(c.Kind);
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) { if (_pausedAt < 0f) _pausedAt = Time.unscaledTime; return; }
            if (_pausedAt < 0f || _ch == null) { _pausedAt = -1f; return; }
            float away = Time.unscaledTime - _pausedAt;
            _pausedAt = -1f;
            for (int i = 0; i < _ch.Length; i++) if (_ch[i].Playing) { _ch[i].Until += away; _ch[i].Started += away; }
        }

        private void OnDestroy() => StopAll();
    }
}
