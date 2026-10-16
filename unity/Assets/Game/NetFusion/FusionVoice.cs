using System.Collections.Generic;
using System.Diagnostics;
using HollowLaws.Net.Voice;
using Photon.Realtime;
using Photon.Voice.Fusion;
using Photon.Voice.Unity;
using UnityEngine;

namespace HollowLaws.Net.Fusion
{
    /// <summary>
    /// Photon Voice 2 for a room (research/12 §4 rules 10 and 12; CLAUDE.md rule 5). It follows the Fusion runner into a
    /// voice room of the same name, sends this phone's microphone, and plays every other Warden through their own
    /// AudioSource (3D, so walls and distance can shape it later). For the game it only ever produces numbers:
    /// <see cref="IVoiceLevelSource"/> on the master (the loudness of each received stream, measured per decoded frame
    /// and smoothed; frames are read and dropped, never kept) and <see cref="IMicLevel"/> for the local meter and the
    /// client-reported fallback. Nothing is recorded or stored. Rooms from quick play start with voice off (strangers).
    /// </summary>
    public sealed class FusionVoice : FusionVoiceClient, IRoomVoice
    {
        private Recorder _recorder;
        private readonly object _lock = new object();
        private readonly Dictionary<string, (float level, long at)> _levels = new Dictionary<string, (float, long)>();
        private readonly Dictionary<string, Transform> _speakers = new Dictionary<string, Transform>();
        private static readonly long Stale = Stopwatch.Frequency / 2;   // no frame for 0.5 s: not talking / not connected

        /// <summary>Add voice to the runner's object before the runner starts.</summary>
        public static FusionVoice Attach(GameObject host)
        {
            var recorder = host.AddComponent<Recorder>();
            recorder.TransmitEnabled = true;
            // never at the start of a room: the microphone opens only with the player's consent (MicAllowed) and the
            // OS permission, which the game asks for in the lobby with its own explainer first (lead QA 2026-10-16: the
            // Android dialog at match start stayed over the game and the guest never moved)
            recorder.RecordWhenJoined = false;
            recorder.RecordingEnabled = false;
            recorder.StopRecordingWhenPaused = true;
            var v = host.AddComponent<FusionVoice>();
            v.UseFusionAppSettings = false;                       // the IDs are not in the asset: give our own copy
            v.Settings = new AppSettings
            {
                AppIdVoice = PhotonSecrets.VoiceAppId,
                AppVersion = NetVersion.PhotonAppVersion,
                UseNameServer = true,
            };
            v._recorder = recorder;
            v.PrimaryRecorder = recorder;
            v.AddRecorder(recorder);
            v.RemoteVoiceAdded += v.OnRemoteVoice;
            return v;
        }

        /// <summary>The player agreed to voice chat (the game's lobby card or Settings). Read every frame.</summary>
        public static bool MicAllowed;

        /// <summary>The microphone could not be opened (no device, the OS refused): voice is listen-only for this room,
        /// with no retries (one log line, not a stream of errors).</summary>
        public bool MicFailed { get; private set; }

        private float _enabledAt = -1f;

        /// <summary>The OS lets this app use the microphone (Android asks at run time; elsewhere the build's own setting).</summary>
        public static bool MicPermitted
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                return UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone);
#else
                return true;
#endif
            }
        }

        protected override void Update()
        {
            base.Update();
            if (_recorder == null) return;
            bool want = MicAllowed && !MicFailed && MicPermitted && ClientState == ClientState.Joined;
            if (want && !_recorder.RecordingEnabled) { _recorder.RecordingEnabled = true; _enabledAt = Time.unscaledTime; }
            else if (!want && _recorder.RecordingEnabled) { _recorder.RecordingEnabled = false; _enabledAt = -1f; }
            // the recorder falls back to a silent dummy when the input cannot be created: no meter after 2.5 s = no mic
            if (_recorder.RecordingEnabled && _enabledAt >= 0f && Time.unscaledTime - _enabledAt > 2.5f)
            {
                _enabledAt = -1f;
                if (_recorder.LevelMeter == null)
                {
                    MicFailed = true;
                    _recorder.RecordingEnabled = false;
                    UnityEngine.Debug.LogWarning("[Voice] the microphone could not be opened: voice is listen-only in this room");
                }
            }
        }

        /// <summary>Which Warden this phone's voice belongs to (the seat id travels with the stream as its user data).</summary>
        public void SetSeat(string playerId)
        {
            if (_recorder == null || playerId == null || Equals(_recorder.UserData, playerId)) return;
            _recorder.UserData = playerId;
            if (_recorder.RecordingEnabled) _recorder.RestartRecording();
        }

        /// <summary>Push-to-talk / mute: stop sending (the meter keeps working so "you are loud" still shows).</summary>
        public bool Transmitting
        {
            get => _recorder != null && _recorder.TransmitEnabled;
            set { if (_recorder != null) _recorder.TransmitEnabled = value; }
        }

        /// <summary>Where a Warden's voice plays from (presentation moves it to their character).</summary>
        public void PlaceSpeaker(string playerId, float x, float y, float z)
        {
            if (_speakers.TryGetValue(playerId, out var t) && t != null) t.position = new Vector3(x, y, z);
        }

        // ---------------------------------------------------------------- IMicLevel

        public bool Available => _recorder != null && _recorder.RecordingEnabled && !MicFailed;

        public float Level01
        {
            get
            {
                if (_recorder == null || _recorder.LevelMeter == null) return 0f;
                float amp = _recorder.LevelMeter.CurrentAvgAmp;
                float db = 20f * Mathf.Log10(Mathf.Max(amp, 1e-6f));
                return Mathf.Clamp01((db + 50f) / 44f);           // the same mapping as VoiceLevels.LevelOf
            }
        }

        public bool SaidKeyword => false;                          // no on-device keyword spotting yet

        // ---------------------------------------------------------------- IVoiceLevelSource (master)

        public bool TryGetLevel(string playerId, out float level01)
        {
            lock (_lock)
            {
                if (_levels.TryGetValue(playerId, out var e) && Stopwatch.GetTimestamp() - e.at < Stale) { level01 = e.level; return true; }
            }
            level01 = 0f;
            return false;
        }

        private void OnRemoteVoice(RemoteVoiceLink link)
        {
            var id = link.VoiceInfo.UserData as string;
            if (string.IsNullOrEmpty(id)) return;
            link.FloatFrameDecoded += frame =>
            {
                // the decoded frame is read for one number and left to the Speaker; nothing is copied or kept
                var buf = frame.Buf;
                float now = buf == null ? 0f : VoiceLevels.LevelOf(buf, 0, buf.Length);
                lock (_lock)
                {
                    float prev = _levels.TryGetValue(id, out var e) ? e.level : 0f;
                    _levels[id] = (Mathf.Max(now, prev * 0.85f), Stopwatch.GetTimestamp());   // fast attack, slow release
                }
            };
            link.RemoteVoiceRemoved += () => { lock (_lock) _levels.Remove(id); };
        }

        protected override Speaker InstantiateSpeakerForRemoteVoice(int playerId, byte voiceId, object userData)
        {
            var id = userData as string ?? ("actor" + playerId);
            var go = new GameObject("Voice " + id);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.spatialBlend = 1f;                              // positional: it sits on their character
            source.rolloffMode = AudioRolloffMode.Linear;
            source.maxDistance = 25f;
            var speaker = go.AddComponent<Speaker>();
            speaker.OnRemoteVoiceRemoveAction += s => { _speakers.Remove(id); Destroy(go); };
            _speakers[id] = go.transform;
            return speaker;
        }
    }
}
