using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using HollowLaws.Game.Maps;
using HollowLaws.Game.Perf;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Net;
using HollowLaws.Net.Fusion;
using HollowLaws.Net.Loopback;
using HollowLaws.Sim;
using UnityEngine;

namespace HollowLaws.Game.Online
{
    /// <summary>
    /// Online play's home for the whole app run (DontDestroyOnLoad): one <see cref="INetSession"/> and its
    /// <see cref="NetMatchDriver"/>, updated every frame before the views read the match. Picks the transport: the in-process
    /// loopback cloud with fake phones in development builds launched with <c>-loopback</c>, else Photon Fusion (a stub
    /// until the SDK is imported, which reports "online play needs the Photon SDK"). Handles the app going to the
    /// background (an AI takes over; on return it always tears down and rejoins with the stored room and token,
    /// research/12 rule 6) and writes join, master and reconnect telemetry to the perf JSON. Adapter only: no rules.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class NetService : MonoBehaviour, INetTelemetry
    {
        public static NetService Instance { get; private set; }

        /// <summary>Tests: use the loopback cloud without the launch flag.</summary>
        public static bool ForceLoopback;
        /// <summary>Tests: this phone's link on the loopback cloud (default: a decent Wi-Fi link).</summary>
        public static LinkProfile LoopbackLink;
        /// <summary>Tests: do not load the map when the match starts.</summary>
        public static bool LoadSceneOnStart = true;

        /// <summary>Loopback: how many fake friends join a room you create (0-4; tests and screenshots).</summary>
        public static int FakeFriends = 2;

        /// <summary>Tests: behave as a build without online play (no App IDs).</summary>
        public static bool ForceNoOnline;

        public static bool LoopbackMode => ForceLoopback || ((Debug.isDebugBuild || Application.isEditor) && LaunchOptions.Has("-loopback"));
        /// <summary>Real online play: the Fusion SDK is in and this build has Photon App IDs (config/photon.secret.json).</summary>
        public static bool PhotonReady => !ForceNoOnline && PhotonOnline.Ready;
        public static bool OnlineAvailable => !ForceNoOnline && (LoopbackMode || PhotonReady);
        public static string BuildKey => NetVersion.BuildKey(Application.version);

        public NetMatchDriver Driver { get; private set; }
        public INetSession Session => Driver?.Session;
        /// <summary>Loopback only: the fake cloud and its phones.</summary>
        public LoopbackRig Rig { get; private set; }
        /// <summary>Loopback only: codes to try on the join screen (one per failure, and a fake host's room).</summary>
        public readonly List<(string label, RoomCode code)> DevRooms = new List<(string, RoomCode)>();
        public string PlayerName { get; private set; }
        public WardenLook PlayerLook { get; private set; }
        public string LastNetEvent { get; private set; } = "";

        private RoomCode _resumeRoom;
        private bool _inMatchScene;
        private readonly List<(float at, Action act)> _later = new List<(float, Action)>();
        private float _clock;

        public static NetService Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("NetService");
            DontDestroyOnLoad(go);
            return go.AddComponent<NetService>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            var profile = PlayerProfile.Load();
            PlayerName = profile.name;
            PlayerLook = profile.Look;
            PlayerProfile.Saved += OnProfileSaved;
            // dev/test: "-voice on|off" answers the voice card in advance (device tests without taps)
            var voice = LaunchOptions.Value("-voice");
            if (voice == "on") VoiceConsent.Allow();
            else if (voice == "off") VoiceConsent.Decline();
            NewDriver();
        }

        /// <summary>The Warden Room saved a new name or look: the lobby hears of it at once.</summary>
        private void OnProfileSaved(PlayerProfile p)
        {
            PlayerName = p.name;
            PlayerLook = p.Look;
            Driver?.SetProfile(PlayerName, PlayerLook);
        }

        private void OnApplicationQuit()
        {
            // best effort: the others hear that this Warden left (a killed app instead shows as a lost connection)
            if (Driver != null && Driver.Phase == NetPhase.Playing) { Driver.LeaveGracefully(0f); Driver.Update(0f); }
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            PlayerProfile.Saved -= OnProfileSaved;
            foreach (var d in _retiring) { d.Leave(); d.Dispose(); }
            _retiring.Clear();
            Driver?.Leave();
            Driver?.Dispose();
            Instance = null;
        }

        /// <summary>A stable id for this install (later: the UGS account id), so a dropped phone gets its seat back.</summary>
        private static string Token() => PlayerProfile.InstallToken();

        private static ulong CryptoSeed()
        {
            var b = new byte[8];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(b);
            return BitConverter.ToUInt64(b, 0) | 1UL;
        }

        private void NewDriver(bool disposeOld = true)
        {
            if (Driver != null && disposeOld) { Driver.MatchStarted -= OnMatchStarted; Driver.StoryStarted -= OnStoryStarted; Driver.Dispose(); }
            var content = SimContent.Load();
            INetSession session;
            if (LoopbackMode)
            {
                if (Rig == null) BuildRig(content);
                session = Rig.Cloud.Connect(PlayerName, LoopbackLink ?? new LinkProfile(60f, 10f, 0.01f));
            }
            else session = PhotonOnline.CreateSession();
            var settings = new NetMatchSettings
            {
                Who = new NetJoinRequest { PlayerName = PlayerName, Look = PlayerLook, PlayerToken = Token(), BuildKey = BuildKey },
                BaseOptions = new MatchOptions(),       // the Saltmarsh case, Laws drawn by the seed
                NewSeed = CryptoSeed,
            };
            Driver = new NetMatchDriver(session, content, settings) { Telemetry = this };
            Driver.MatchStarted += OnMatchStarted;
            Driver.StoryStarted += OnStoryStarted;
            Driver.StoryProgressOf = HollowLaws.Game.Story.StorySaves.Load;     // a story room plays from the host's own save
        }

        /// <summary>Dev cloud: rooms for every failure, and a fake host waiting in its own room for you to join.</summary>
        private void BuildRig(HollowLaws.Sim.Data.Content content)
        {
            Rig = new LoopbackRig(content, BuildKey, CryptoSeed());
            DevRooms.Clear();
            var host = Rig.AddPhone("Night Nurse", new LinkProfile(40f, 5f), look: new WardenLook(1, 0));
            host.AutoStart = true;
            host.Driver.CreateRoom("eu");
            Rig.Run(0.5f);
            DevRooms.Add(("fake host, joinable", host.Session.Room));
            DevRooms.AddRange(Rig.AddFailureRooms());
        }

        // ---------------------------------------------------------------- what the Friends screens ask for

        /// <summary>The region for a new room: the best ping on the loopback; on Photon, empty lets Photon pick (or the fixed test region).</summary>
        public string BestRegion()
        {
            if (Rig == null) return PhotonOnline.FixedRegion;
            var r = Session != null ? QuickPlay.BestRegion(Session.RegionPings) : null;
            return r ?? "eu";
        }

        /// <summary>This phone's voice (Photon only, and only when voice is on for this room).</summary>
        public HollowLaws.Net.Voice.IRoomVoice Voice => Session != null ? PhotonOnline.VoiceOf(Session) : null;

        /// <summary>This phone sends its microphone now (voice on for the room, the player agreed, the OS allows, a mic works).</summary>
        public bool MicOn => Voice != null && Voice.Available;

        /// <summary>A pause shorter than this (a system dialog, the notification shade) is not "away" and needs no rejoin.</summary>
        public const float PauseGraceSeconds = 3f;

        /// <summary>The local microphone's level for the sim (0 without voice: the game runs on, rule 10).</summary>
        public float MicLevel01 => Voice != null && Voice.Available && Voice.Transmitting ? Voice.Level01 : 0f;

        public void Create()
        {
            if (Driver.Phase != NetPhase.Idle && Driver.Phase != NetPhase.Failed) Reset();
            Driver.CreateRoom(BestRegion());
            if (Rig != null)
            {
                // fake friends come in a moment later and get ready
                for (int i = 0; i < Mathf.Min(FakeFriends, Fakes.Length); i++)
                {
                    var f = Fakes[i];
                    Later(1.5f * (i + 1), () => FakeJoin(f.name, f.look));
                }
            }
        }

        public void Join(RoomCode code)
        {
            if (Driver.Phase != NetPhase.Idle && Driver.Phase != NetPhase.Failed) Reset();
            Driver.JoinRoom(code);
        }

        public void StartQuickPlay()
        {
            if (Driver.Phase != NetPhase.Idle && Driver.Phase != NetPhase.Failed) Reset();
            Driver.StartQuickPlay();
            if (Rig != null) Later(2f, () => { var p = Rig.AddPhone("Fake stranger"); p.Driver.StartQuickPlay(); });
        }

        /// <summary>Leave the room (or give up a failed attempt) and get a fresh connection ready.</summary>
        public void Reset()
        {
            if (Driver.Phase == NetPhase.Playing) { LeaveRoom(); return; }
            Driver.Leave();
            _inMatchScene = false;
            NewDriver();
        }

        /// <summary>
        /// Leave the room on purpose (LEAVE in the pause menu, OFFICE after a case, quitting): in a match everyone is told
        /// at once that this Warden left for good. The old connection finishes saying so in the background while a fresh
        /// one is made ready.
        /// </summary>
        public void LeaveRoom()
        {
            _resumeRoom = default;
            _inMatchScene = false;
            var old = Driver;
            old.MatchStarted -= OnMatchStarted;
            old.StoryStarted -= OnStoryStarted;
            old.LeaveGracefully();
            if (old.Phase != NetPhase.Idle) _retiring.Add(old);
            else old.Dispose();
            NewDriver(disposeOld: false);
        }

        private readonly List<NetMatchDriver> _retiring = new List<NetMatchDriver>();

        /// <summary>True while this phone is in a running online case (pause menu and end screens word themselves by it).</summary>
        public static bool InOnlineCase => Instance != null && Instance.Driver != null && Instance.Driver.Phase == NetPhase.Playing;

        private static readonly (string name, WardenLook look)[] Fakes =
        {
            ("Ines Varga", new WardenLook(1, 3)), ("Joe Marsh", new WardenLook(2, 2)), ("Pell", new WardenLook(0, 4)), ("Dana K", new WardenLook(1, 1)),
        };

        private void FakeJoin(string name, WardenLook look)
        {
            if (Session == null || !Session.Room.IsValid) return;
            Rig.AddPhone(name, new LinkProfile(80f + 40f * Rig.Phones.Count, 15f, 0.02f), look: look).Driver.JoinRoom(Session.Room);
        }

        private void Later(float seconds, Action act) => _later.Add((_clock + seconds, act));

        // ---------------------------------------------------------------- the frame

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _clock += dt;
            for (int i = _later.Count - 1; i >= 0; i--)
                if (_clock >= _later[i].at) { var a = _later[i].act; _later.RemoveAt(i); a(); }
            PhotonOnline.MicAllowed = VoiceConsent.Allowed;           // the microphone opens only with the player's yes
            Rig?.Update(dt);
            for (int i = _retiring.Count - 1; i >= 0; i--)
            {
                // a connection that is saying goodbye: keep it running until it has closed
                var d = _retiring[i];
                d.Update(dt);
                if (d.Phase == NetPhase.Idle) { d.Dispose(); _retiring.RemoveAt(i); }
            }
            if (Driver != null)
            {
                // a finished case took the room back to its lobby: the next START loads the map again
                if (_inMatchScene && Driver.Phase == NetPhase.Lobby) _inMatchScene = false;
                var voice = Voice;
                Driver.VoiceMeter = voice;                          // the master measures what it receives (rule 10)
                Driver.Update(dt);
                if (voice != null) PlaceVoices(voice);
            }
        }

        /// <summary>Each Warden's voice comes from their character (positional; occlusion comes with the voice pass).</summary>
        private void PlaceVoices(HollowLaws.Net.Voice.IRoomVoice voice)
        {
            var m = Driver.Match;
            if (m == null) return;
            if (Driver.LocalPlayerId != null) voice.SetSeat(Driver.LocalPlayerId);
            foreach (var p in m.Players)
                if (p.Id != Driver.LocalPlayerId) { var at = SimSpace.ToUnity(p.Pos); voice.PlaceSpeaker(p.Id, at.x, at.y + 1.6f, at.z); }
        }

        private void OnMatchStarted()
        {
            if (_inMatchScene || !LoadSceneOnStart) return;
            _inMatchScene = true;
            GameSession.Mode = Driver.Session.IsQuickPlayRoom ? GameMode.QuickMatch : GameMode.Friends;
            GameSession.Teammates = 0;
            SceneFlow.Go(MapKeys.Playable, "Saltmarsh Sanatorium  ·  ward wing  ·  2 a.m.  ·  " + Driver.Session.Room);
        }

        /// <summary>The host started a Tomorrow's Files stage: into Harrow Court (StoryStage joins the driver's story).</summary>
        private void OnStoryStarted()
        {
            if (_inMatchScene || !LoadSceneOnStart) return;
            _inMatchScene = true;
            GameSession.Teammates = 0;
            HollowLaws.Game.Story.StorySession.BeginOnline(Driver.Mode.CaseId, Driver.Mode.Stage);
        }

        private float _pausedAt = -1f;

        /// <summary>
        /// The app paused. Nothing is sent (lead QA 2026-10-16: a system dialog pauses the app too and must not make anyone
        /// "away"): the master notices a seat that has sent no input for a few seconds (NetMatchDriver), and a master that
        /// stays silent is replaced after 2 s by the others. Back within <see cref="PauseGraceSeconds"/>: carry on as if
        /// nothing happened. Longer: the app always tears down and rejoins with the stored room and token (research/12:
        /// iOS may have reclaimed the sockets); the master puts the Warden back in play.
        /// </summary>
        private void OnApplicationPause(bool paused)
        {
            if (Driver == null || Driver.Phase != NetPhase.Playing) return;
            if (paused)
            {
                _resumeRoom = Driver.Session.Room;
                _pausedAt = Time.realtimeSinceStartup;
                NetEvent("pause", "app paused in " + _resumeRoom);
                return;
            }
            float away = _pausedAt >= 0f ? Time.realtimeSinceStartup - _pausedAt : 0f;
            _pausedAt = -1f;
            if (!_resumeRoom.IsValid) return;
            if (away < PauseGraceSeconds && Driver.Phase == NetPhase.Playing)
            {
                NetEvent("resume", $"back after {away:0.0} s: no rejoin");
                _resumeRoom = default;
                return;
            }
            NetEvent("resume", $"back after {away:0.0} s: rejoining " + _resumeRoom);
            var room = _resumeRoom;
            _resumeRoom = default;
            Driver.Leave();
            NewDriver();
            Driver.JoinRoom(room);       // SimRunner follows the new driver once it is playing again
        }

        public void NetEvent(string kind, string detail)
        {
            LastNetEvent = kind + ": " + detail;
            Debug.Log("[Net] " + LastNetEvent);
            if (PerfRecorder.Instance != null) PerfRecorder.Instance.AddEvent("net." + kind, detail);
        }
    }
}
