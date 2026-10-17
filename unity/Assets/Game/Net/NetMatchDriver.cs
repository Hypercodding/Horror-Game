#nullable enable
using System;
using System.Collections.Generic;
using HollowLaws.Net.Voice;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.State;

namespace HollowLaws.Net
{
    public enum NetPhase { Idle, Joining, Lobby, Playing, Failed }

    public sealed class NetMatchSettings
    {
        /// <summary>Who this phone is; BuildKey from <see cref="NetVersion.BuildKey"/>.</summary>
        public NetJoinRequest Who = new NetJoinRequest();
        /// <summary>Map, Laws, director for matches this phone starts (seed and seats are filled in at the start).</summary>
        public MatchOptions BaseOptions = new MatchOptions();
        /// <summary>The match seed when this phone starts a match (crypto in the app, fixed in tests).</summary>
        public Func<ulong> NewSeed = () => 1UL;
        /// <summary>Humans + AI the team is filled up to at the start when AI fill is on (late humans replace them).</summary>
        public int TeamSize = QuickPlay.TeamSize;
        /// <summary>
        /// A room this phone creates starts with AI fill on or off (owner 2026-10-15: friends rooms default off; the host
        /// can turn it on in the lobby). Quick-play rooms always fill with AI (strangers, a team of four).
        /// </summary>
        public bool AiFill;
        /// <summary>Seconds after a case ends before the master takes the room back to its lobby (the end screen shows meanwhile).</summary>
        public float BackToLobbySeconds = 4f;
        public int KeyframeEveryTicks = 20;
        public int DigestEveryTicks = 1;
        /// <summary>No digest for this long: the master is presumed stalled; the next in line asks to take over.</summary>
        public float StallSeconds = 2f;
        public int MaxStepsPerUpdate = 4;
        /// <summary>A seat whose packets (inputs, commands, anything) stop this long (its app paused past a system dialog's moment, or it froze) is away
        /// until they come back. Nothing is decided by a phone saying it paused (lead QA 2026-10-16).</summary>
        public float SilentAwaySeconds = 3f;
    }

    /// <summary>Telemetry hooks (join results, master changes, recovery and reconnect times) for the perf JSON.</summary>
    public interface INetTelemetry
    {
        void NetEvent(string kind, string detail);
    }

    /// <summary>A peer in the lobby as the master reports it.</summary>
    public struct LobbyEntry
    {
        public int PeerId;
        public string Name;
        /// <summary>The hash of the player's token (NetCodec.SeatKey), never the token.</summary>
        public string SeatKey;
        public bool Ready;
        public bool IsMaster;
        /// <summary>The body and uniform they chose.</summary>
        public WardenLook Look;
        /// <summary>Their round trip to the cloud in ms (-1 unknown).</summary>
        public int PingMs;
    }

    /// <summary>
    /// Runs Hollow Laws over an <see cref="INetSession"/> (research/12, Photon Fusion Shared Mode model): the master
    /// client runs the one authoritative <see cref="Match"/>; every other phone sends its inputs and commands, keeps a
    /// replica written only by the master's keyframes (full snapshots, 1 Hz), digests (every tick) and event batches,
    /// predicts its own movement and takes corrections. No lockstep: replicas are never stepped. When the master leaves
    /// or stalls, the next phone restores its latest keyframe, overlays the latest digest and carries on.
    /// Pure C#: no Unity types (tests drive it with <c>LoopbackNetSession</c>; the game through NetService).
    /// </summary>
    public sealed partial class NetMatchDriver : IDisposable
    {
        public INetSession Session { get; }
        public Content Content { get; }
        public NetMatchSettings Settings { get; }
        public NetPhase Phase { get; private set; } = NetPhase.Idle;
        public JoinResult LastJoin { get; private set; }
        /// <summary>The authoritative match on the master; a replica elsewhere. Null before the start.</summary>
        public Match? Match { get; private set; }
        public string? LocalPlayerId { get; private set; }
        /// <summary>This phone runs the match now.</summary>
        public bool Acting { get; private set; }
        public List<NetSlot> Slots { get; } = new List<NetSlot>();
        public List<LobbyEntry> Lobby { get; } = new List<LobbyEntry>();
        public bool LocalReady { get; private set; }
        /// <summary>Seconds left before a quick-play room's creator starts with AI (negative: no countdown).</summary>
        public float QuickPlayCountdown { get; private set; } = -1f;
        public IVoiceLevelSource? VoiceMeter { get; set; }
        /// <summary>Bumped whenever the seats change (names, looks, who is where): views cache identities by it.</summary>
        public int SlotsVersion { get; private set; }
        public INetTelemetry? Telemetry { get; set; }
        /// <summary>
        /// The room fills empty seats with AI Wardens at the start (the host's lobby switch; shown read-only to guests).
        /// AI never takes the place of a person who drops out or leaves (owner 2026-10-15).
        /// </summary>
        public bool AiFill { get; private set; }
        /// <summary>This phone is leaving the room on purpose (Bye sent; the connection closes in a moment).</summary>
        public bool Leaving => _leaveAt >= 0;
        /// <summary>The finished case's room went back to its lobby at least once (a second case can start).</summary>
        public int CasesPlayed { get; private set; }

        // ---- stats for tests, telemetry and the dev overlay
        public int MasterEpoch => _epoch;
        public int Migrations { get; private set; }
        /// <summary>Gap, in seconds, between the old master's last digest and the new master's first (this phone).</summary>
        public double LastRecoverySeconds { get; private set; } = -1;
        public int LastKeyframeBytes { get; private set; }
        public int LastDigestBytes { get; private set; }
        public int CorrectionsApplied => _reconciler.Corrections;
        /// <summary>Actions sent but not yet in a master keyframe (resent to a new master).</summary>
        public int PendingCommands => _pendingCommands.Count;

        public event Action? MatchStarted;
        public event Action<JoinResult>? JoinCompleted;
        public event Action? LobbyChanged;
        /// <summary>(old master peer, new master peer) as seen by this phone.</summary>
        public event Action<int, int>? MasterMigrated;

        private readonly StateWriter _w = new StateWriter();
        private readonly StateReader _r;
        private readonly StringPool _pool = new StringPool();
        private double _now;
        private int _epoch;
        private int _author = -1;
        private bool _backgrounded;
        private readonly string _myKey;

        public NetMatchDriver(INetSession session, Content content, NetMatchSettings settings)
        {
            Session = session;
            Content = content;
            Settings = settings;
            _r = new StateReader(_pool);
            _myKey = NetCodec.SeatKey(settings.Who.PlayerToken);
            SeedPool();
            session.JoinCompleted += OnJoin;
            session.PeerJoined += OnPeerJoined;
            session.PeerLeft += OnPeerLeft;
            session.MasterChanged += OnMasterChanged;
            session.MessageReceived += OnMessage;
        }

        public void Dispose()
        {
            Session.JoinCompleted -= OnJoin;
            Session.PeerJoined -= OnPeerJoined;
            Session.PeerLeft -= OnPeerLeft;
            Session.MasterChanged -= OnMasterChanged;
            Session.MessageReceived -= OnMessage;
        }

        /// <summary>Ids the wire carries, interned once so applying messages does not allocate strings.</summary>
        private void SeedPool()
        {
            for (int i = 1; i <= Match.MaxPlayers; i++) _pool.Add("p" + i);
            foreach (var map in Content.Maps.Values)
            {
                foreach (var r in map.Rooms) { _pool.Add(r.Id); foreach (var h in r.Hides) _pool.Add(h.Id); }
                foreach (var d in map.Doors) _pool.Add(d.Id);
                foreach (var v in map.Valves) _pool.Add(v.Id);
            }
            foreach (var l in Content.Laws.Values) { _pool.Add(l.Id); foreach (var c in l.Clues) _pool.Add(c.Id); }
            foreach (var i in Content.Items.Keys) _pool.Add(i);
            foreach (var b in Content.Bodies.Values) { _pool.Add(b.Id); foreach (var a in b.Attacks) _pool.Add(a.Id); }
        }

        // ---------------------------------------------------------------- joining

        public void CreateRoom(string region) { Phase = NetPhase.Joining; Session.CreateRoom(region, false, Settings.Who); }
        public void JoinRoom(RoomCode code) { Phase = NetPhase.Joining; Session.JoinRoom(code, Settings.Who); }
        public void StartQuickPlay() { Phase = NetPhase.Joining; Session.QuickPlay(Settings.Who); }

        public void Leave()
        {
            Session.Leave();
            Phase = NetPhase.Idle;
            Acting = false;
            _leaveAt = -1;
        }

        private double _leaveAt = -1;

        /// <summary>
        /// Leave on purpose (LEAVE, OFFICE, quitting): in a match the others are told at once that this Warden has left
        /// for good (a Bye, or the master applies it itself and hands the room over); the connection closes a moment later
        /// so the message gets out. Keep calling <see cref="Update"/> until <see cref="Phase"/> is Idle.
        /// </summary>
        public void LeaveGracefully(float flushSeconds = 0.5f)
        {
            if (Leaving) return;
            if (Phase == NetPhase.Playing && Story != null)
            {
                // a story stage (D-21): this Warden leaves for good, and the next phone carries on from the newest frame
                if (Acting)
                {
                    if (LocalPlayerId != null) Story.Leave(LocalPlayerId, "left");
                    PublishStoryEvents();
                    SendStoryFrame(NetTarget.Others);
                    int next = Successor();
                    if (next >= 0) Session.HandOverMaster(next);
                }
                else if (LocalPlayerId != null)
                {
                    _w.Reset();
                    _w.Byte((byte)NetMsg.Bye);
                    Send(NetTarget.Master, NetChannel.Reliable);
                }
                _leaveAt = _now + flushSeconds;
                Note("leave", "left the story stage on purpose");
                return;
            }
            if (Phase != NetPhase.Playing || Match == null || LocalPlayerId == null) { Leave(); return; }
            if (Acting)
            {
                Match.Leave(LocalPlayerId, "left");
                PublishEvents();
                SendDigest();
                SendKeyframe(NetTarget.Others);
                int to = Successor();
                if (to >= 0) Session.HandOverMaster(to);
                Note("master_handover", $"leaving the case; to peer {to}");
            }
            else
            {
                _w.Reset();
                _w.Byte((byte)NetMsg.Bye);
                Send(NetTarget.Master, NetChannel.Reliable);
            }
            _leaveAt = _now + flushSeconds;
            Note("leave", "left the case on purpose");
        }

        private void OnJoin(JoinResult r)
        {
            LastJoin = r;
            Telemetry?.NetEvent(r.Ok ? "join_ok" : "join_fail", r.Ok ? (r.Created ? "created " : "joined ") + r.Code : r.Failure + (r.Detail != null ? " " + r.Detail : ""));
            if (!r.Ok) { Phase = NetPhase.Failed; JoinCompleted?.Invoke(r); return; }
            if (Phase != NetPhase.Playing) Phase = NetPhase.Lobby;
            _backgrounded = false;
            QuickPlayCountdown = r.QuickPlay && r.Created ? QuickPlay.SearchSeconds : -1f;
            if (Session.IsMaster && Phase == NetPhase.Lobby)
            {
                Lobby.Clear();
                Lobby.Add(new LobbyEntry { PeerId = Session.LocalPeerId, Name = MyName(), SeatKey = _myKey, Ready = true, IsMaster = true, Look = MyLook(), PingMs = Session.RttMs });
                LocalReady = true;
                AiFill = r.QuickPlay || Settings.AiFill;
                BroadcastLobby();
            }
            else SendHello();
            JoinCompleted?.Invoke(r);
        }

        private void SendHello()
        {
            _w.Reset();
            _w.Byte((byte)NetMsg.Hello);
            _w.Str(Settings.Who.PlayerToken);
            _w.Str(MyName());
            var look = MyLook();
            _w.Byte(look.Character); _w.Byte(look.Tint);
            Send(NetTarget.Master, NetChannel.Reliable);
            _lastHelloAt = _now;
        }

        private string MyName() => PlayerNames.Sanitize(Settings.Who.PlayerName, "Warden");
        private WardenLook MyLook() => WardenLooks.Sanitize(Settings.Who.Look.Character, Settings.Who.Look.Tint);

        /// <summary>
        /// The player changed their name or look (the Warden Room, or the lobby's own seat card). In the lobby everyone
        /// sees it at once; mid-match it applies from the next room (the match keeps the seats it started with).
        /// </summary>
        public void SetProfile(string name, WardenLook look)
        {
            Settings.Who.PlayerName = name;
            Settings.Who.Look = look;
            if (Phase != NetPhase.Lobby) return;
            if (Session.IsMaster) { UpdateLobbyEntry(Session.LocalPeerId, MyName(), MyLook(), Session.RttMs); BroadcastLobby(); }
            else SendProfile();
        }

        private void SendProfile()
        {
            _w.Reset();
            _w.Byte((byte)NetMsg.Profile);
            _w.Str(MyName());
            var look = MyLook();
            _w.Byte(look.Character); _w.Byte(look.Tint);
            _w.Byte(_sentPing = NetCodec.PingByte(Session.RttMs));
            Send(NetTarget.Master, NetChannel.Reliable);
        }

        private byte _sentPing = 255;
        private double _nextPingAt;
        private bool _lobbyDirty;
        private double _lobbySentAt = -10;

        /// <summary>Master: a peer's name, look or ping. Returns true when anything but the ping changed.</summary>
        private bool UpdateLobbyEntry(int peer, string name, WardenLook look, int pingMs)
        {
            for (int i = 0; i < Lobby.Count; i++)
            {
                if (Lobby[i].PeerId != peer) continue;
                var e = Lobby[i];
                bool changed = e.Name != name || e.Look.Character != look.Character || e.Look.Tint != look.Tint;
                e.Name = name; e.Look = look; e.PingMs = pingMs;
                Lobby[i] = e;
                return changed;
            }
            return false;
        }

        private void OnProfile(int sender, StateReader r)
        {
            if (!Session.IsMaster || Phase != NetPhase.Lobby) return;
            string name = r.StrNotNull();
            var look = WardenLooks.Sanitize(r.Byte(), r.Byte());
            int ping = NetCodec.PingMs(r.Byte());
            string key = "";
            foreach (var e in Lobby) if (e.PeerId == sender) key = e.SeatKey;
            name = PlayerNames.Sanitize(name, FallbackFor(key));
            if (UpdateLobbyEntry(sender, name, look, ping)) BroadcastLobby();
            else _lobbyDirty = true;                       // a ping alone: sent with the next change or within 2 s
        }

        /// <summary>A refused name becomes "Warden" and four symbols of the seat key (stable, never the token).</summary>
        private static string FallbackFor(string seatKey) => seatKey.Length >= 4 ? "Warden " + seatKey.Substring(0, 4).ToUpperInvariant() : "Warden";

        private double _lastHelloAt = -10;
        private double _masterChangedAt = -10;

        /// <summary>The master has not yet listed this phone (lobby) or given it a seat (match).</summary>
        private bool NeedsHello()
        {
            if (_backgrounded || Leaving) return false;
            if (Phase == NetPhase.Lobby)
            {
                foreach (var e in Lobby) if (e.PeerId == Session.LocalPeerId) return false;
                return true;
            }
            foreach (var s in Slots) if (s.SeatKey == _myKey && s.PeerId == Session.LocalPeerId) return false;
            return true;
        }

        private void Send(int target, NetChannel ch) => Session.Send(target, ch, _w.Buffer, 0, _w.Length);

        // ---------------------------------------------------------------- lobby

        public void SetReady(bool ready)
        {
            LocalReady = ready;
            if (Acting || Session.IsMaster) { SetLobbyReady(Session.LocalPeerId, ready); return; }
            _w.Reset();
            _w.Byte((byte)NetMsg.Ready);
            _w.Bool(ready);
            Send(NetTarget.Master, NetChannel.Reliable);
        }

        /// <summary>The host's lobby switch: fill empty seats with AI Wardens at the start. Guests only see it.</summary>
        public void SetAiFill(bool on)
        {
            if (!Session.IsMaster || Phase != NetPhase.Lobby || AiFill == on) return;
            AiFill = on;
            BroadcastLobby();
        }

        /// <summary>Wardens the next case starts with: the people in the lobby, plus AI in the empty seats if AI fill is on.</summary>
        public int AiSeatsAtStart(int people) => AiFill ? Math.Max(0, Math.Min(Match.MaxPlayers, Settings.TeamSize) - Math.Min(people, Match.MaxPlayers)) : 0;

        /// <summary>Everyone in the lobby is ready (the master's START is enabled).</summary>
        public bool AllReady
        {
            get
            {
                if (Lobby.Count == 0) return false;
                foreach (var e in Lobby) if (!e.Ready) return false;
                return true;
            }
        }

        private void SetLobbyReady(int peer, bool ready)
        {
            for (int i = 0; i < Lobby.Count; i++)
                if (Lobby[i].PeerId == peer) { var e = Lobby[i]; e.Ready = ready; Lobby[i] = e; }
            BroadcastLobby();
        }

        private void BroadcastLobby()
        {
            _w.Reset();
            _w.Byte((byte)NetMsg.Lobby);
            _w.Float(QuickPlayCountdown);
            _w.Byte((byte)(AiFill ? 1 : 0));
            _w.VarU((ulong)Lobby.Count);
            foreach (var e in Lobby)
            {
                _w.Int(e.PeerId); _w.Str(e.Name); _w.Str(e.SeatKey); _w.Bool(e.Ready);
                _w.Byte(e.Look.Character); _w.Byte(e.Look.Tint); _w.Byte(NetCodec.PingByte(e.PingMs));
            }
            Mode.Write(_w);                                   // protocol 4: what the room plays next
            Send(NetTarget.Others, NetChannel.Reliable);
            _lobbyDirty = false;
            _lobbySentAt = _now;
            LobbyChanged?.Invoke();
        }

        private void ReadLobby(StateReader r)
        {
            // a lobby during a case that is still running is stale (a reordered packet): the match goes on
            if (Phase == NetPhase.Playing && Story == null && Match != null && Match.Outcome == MatchOutcome.Running) return;
            if (Phase == NetPhase.Playing && Story != null && !Story.Finished) return;
            if (Phase == NetPhase.Playing)
            {
                // the case is over and the host took the room back to its lobby: get ready for the next one
                Phase = NetPhase.Lobby;
                Acting = false;
                LocalReady = false;
                CasesPlayed++;
            }
            QuickPlayCountdown = r.Float();
            AiFill = (r.Byte() & 1) != 0;
            Lobby.Clear();
            for (int n = r.Count(16); n > 0; n--)
            {
                var e = new LobbyEntry { PeerId = r.Int(), Name = r.StrNotNull(), SeatKey = r.StrNotNull(), Ready = r.Bool() };
                e.Look = WardenLooks.Sanitize(r.Byte(), r.Byte());
                e.PingMs = NetCodec.PingMs(r.Byte());
                e.Name = PlayerNames.Sanitize(e.Name, FallbackFor(e.SeatKey));   // never trust a name from the wire
                e.IsMaster = e.PeerId == Session.MasterPeerId;
                Lobby.Add(e);
            }
            if (r.Remaining > 0) Mode = RoomMode.Read(r);
            LobbyChanged?.Invoke();
        }

        // ---------------------------------------------------------------- the frame

        /// <summary>Poll the session and run this phone's role. Call every frame with real seconds.</summary>
        public void Update(float dt)
        {
            _now += dt;
            if (Leaving && _now >= _leaveAt) { Leave(); return; }
            Session.Poll();
            if (Phase == NetPhase.Lobby && Session.IsMaster) LobbyTick(dt);
            if (Phase == NetPhase.Lobby) PingTick();
            if ((Phase == NetPhase.Lobby || Phase == NetPhase.Playing) && !Session.IsMaster && !Acting && NeedsHello() && _now - _lastHelloAt > 1.0)
                SendHello();                                    // a Hello lost to a leaving or stalled master: say it again
            if (Phase == NetPhase.Playing && Story != null)
            {
                if (Leaving) return;
                if (Acting) StoryMasterUpdate(dt);
                else StoryClientUpdate(dt);
                return;
            }
            if (Phase != NetPhase.Playing || Match == null) return;
            if (Leaving) return;                                // the Bye is out; nothing more from this phone
            if (Acting) MasterUpdate(dt);
            else
            {
                ClientUpdate(dt);
                _entityPoses.Advance(dt);
                foreach (var b in _playerPoses) b.Advance(dt);
            }
        }

        /// <summary>Lobby pings: each phone reports its round trip when it moves (every 3 s at most); the master folds
        /// ping-only changes into one Lobby message at most every 2 s.</summary>
        private void PingTick()
        {
            if (_now < _nextPingAt) return;
            _nextPingAt = _now + 3.0;
            if (Session.IsMaster)
            {
                for (int i = 0; i < Lobby.Count; i++)
                    if (Lobby[i].PeerId == Session.LocalPeerId && NetCodec.PingByte(Lobby[i].PingMs) != NetCodec.PingByte(Session.RttMs))
                    { var e = Lobby[i]; e.PingMs = Session.RttMs; Lobby[i] = e; _lobbyDirty = true; }
            }
            else if (Math.Abs(NetCodec.PingByte(Session.RttMs) - _sentPing) > 2) SendProfile();
        }

        private void LobbyTick(float dt)
        {
            if (_lobbyDirty && _now - _lobbySentAt >= 2.0) BroadcastLobby();
            if (QuickPlayCountdown < 0) return;
            QuickPlayCountdown = Math.Max(0f, QuickPlayCountdown - dt);
            if (QuickPlay.ShouldStart(QuickPlay.SearchSeconds - QuickPlayCountdown, Lobby.Count)) StartMatch();
        }

        // ---------------------------------------------------------------- local player

        private PlayerInput _localInput;
        private bool _hasLocalInput;

        /// <summary>This phone's player input (the Unity character's position, view, gait, mic level).</summary>
        public void SubmitLocalInput(in PlayerInput input)
        {
            _localInput = input;
            _hasLocalInput = true;
        }

        /// <summary>A player action; the player id is filled in (and checked by the master).</summary>
        public void SendCommand(MatchCommand c)
        {
            if (LocalPlayerId == null || Match == null) return;
            c.PlayerId = LocalPlayerId;
            if (Acting) { _commands.Enqueue(c); return; }
            if (!NetCodec.ClientMayIssue(c.Kind)) return;
            uint seq = ++_commandSeq;
            _pendingCommands.Add((seq, c));
            SendCommandMsg(seq, c);
        }

        /// <summary>The app is going to the background: tell the master so an AI takes over at once (best effort).</summary>
        public void NotifyBackground()
        {
            _backgrounded = true;
            if (Acting && Phase == NetPhase.Playing && Story != null)
            {
                // D-21: the master's own Warden is out of play ("away") before the role goes to another phone
                if (LocalPlayerId != null) Story.Background(LocalPlayerId, "away");
                PublishStoryEvents();
                SendStoryFrame(NetTarget.Others);
                int next = Successor();
                if (next >= 0) Session.HandOverMaster(next);
                Note("master_handover", $"app going to the background (story); to peer {next}");
                return;
            }
            if (Acting && Phase == NetPhase.Playing && Match != null)
            {
                // the master is leaving the stage: its own Warden is out of play ("away", not a lost link), everyone gets the
                // latest state, and the role goes to another phone now
                if (LocalPlayerId != null) Match.Background(LocalPlayerId, "away");
                PublishEvents();
                SendDigest();
                SendKeyframe(NetTarget.Others);
                int to = Successor();
                Session.HandOverMaster(to);
                Note("master_handover", $"app going to the background; to peer {to}");
                return;
            }
            if (Acting || LocalPlayerId == null) return;
            _w.Reset();
            _w.Byte((byte)NetMsg.Away);
            Send(NetTarget.Master, NetChannel.Reliable);
        }

        /// <summary>A correction to apply to the local character (client prediction), once.</summary>
        public bool TakeCorrection(out Vec2 delta) => _reconciler.Take(out delta);

        /// <summary>The entity's pose ~100 ms in the past, smoothly interpolated (non-master phones). False on the master
        /// (views use the live match there) or before the first digests.</summary>
        public bool EntityPose(out Vec2 pos, out float facing)
        {
            pos = default; facing = 0;
            return Match != null && !Acting && _entityPoses.Sample(out pos, out facing);
        }

        /// <summary>A Warden's pose (by index in Match.Players) ~100 ms in the past, as for the entity.</summary>
        public bool PlayerPose(int index, out Vec2 pos, out float facing)
        {
            pos = default; facing = 0;
            return Match != null && !Acting && index >= 0 && index < _playerPoses.Length && _playerPoses[index].Sample(out pos, out facing);
        }

        // ---------------------------------------------------------------- messages

        private void OnMessage(int sender, NetChannel ch, ArraySegment<byte> data)
        {
            if (data.Count == 0) return;
            if (Acting) HeardFrom(sender);
            _r.Begin(data);
            NetMsg type;
            try
            {
                type = (NetMsg)_r.Byte();
                switch (type)
                {
                    case NetMsg.Hello: OnHello(sender, _r); break;
                    case NetMsg.Lobby: if (!Session.IsMaster && sender == Session.MasterPeerId) ReadLobby(_r); break;
                    case NetMsg.Ready: if (Session.IsMaster) SetLobbyReady(sender, _r.Bool()); break;
                    case NetMsg.Start: OnStart(sender, _r); break;
                    case NetMsg.Refused:
                        if (sender != Session.MasterPeerId) break;
                        var why = _r.Remaining > 0 ? (JoinFailure)_r.Byte() : JoinFailure.Full;
                        if (why != JoinFailure.LeftThisCase) why = JoinFailure.Full;
                        Phase = NetPhase.Failed; LastJoin = new JoinResult { Failure = why }; Session.Leave(); JoinCompleted?.Invoke(LastJoin);
                        break;
                    case NetMsg.Input: if (Acting) OnInput(sender, _r); break;
                    case NetMsg.Command: if (Acting) OnCommand(sender, _r); break;
                    case NetMsg.Away: if (Acting) OnAway(sender); break;
                    case NetMsg.Bye: if (Acting) OnBye(sender); break;
                    case NetMsg.Profile: OnProfile(sender, _r); break;
                    case NetMsg.Digest: OnDigest(sender, data); break;
                    case NetMsg.Events: OnEvents(sender, _r); break;
                    case NetMsg.Keyframe: OnKeyframe(sender, data); break;
                    case NetMsg.StoryStart: OnStoryStart(sender, data); break;
                    case NetMsg.StoryInput: if (Acting && Story != null) OnStoryInput(sender, _r); break;
                    case NetMsg.StoryCommand: if (Acting && Story != null) OnStoryCommand(sender, _r); break;
                    case NetMsg.StoryFrame: OnStoryFrame(sender, data); break;
                    case NetMsg.StoryEvents: OnStoryEvents(sender, _r); break;
                    case NetMsg.StoryEnd: OnStoryEnd(sender, data); break;
                }
            }
            catch (Exception e)
            {
                Note("bad_message", $"from {sender}: {e.GetType().Name} {e.Message}");
                // a malformed or foreign message: drop it (never crash the match over one packet)
            }
        }

        /// <summary>Accept master traffic from the current epoch's author, or adopt a newer epoch.</summary>
        private bool FromAuthority(int sender, int epoch)
        {
            // only the phone the cloud says is master may start a new epoch (no peer can claim authority by itself)
            if ((epoch > _epoch || (epoch == _epoch && sender != _author)) && sender == Session.MasterPeerId)
            {
                if (Acting && sender != Session.LocalPeerId) StepDown();
                _epoch = epoch;
                _author = sender;
                return true;
            }
            return epoch == _epoch && sender == _author;
        }

        private void OnPeerJoined(NetPeer p) => LobbyChanged?.Invoke();

        private void OnPeerLeft(NetPeer p)
        {
            if (Phase == NetPhase.Lobby && Session.IsMaster)
            {
                for (int i = Lobby.Count - 1; i >= 0; i--) if (Lobby[i].PeerId == p.Id) Lobby.RemoveAt(i);
                BroadcastLobby();
            }
            if (Phase == NetPhase.Playing && Acting) SeatLost(p.Id);
            LobbyChanged?.Invoke();
        }

        private void OnMasterChanged(int master)
        {
            _masterChangedAt = _now;
            if (Phase == NetPhase.Lobby && master == Session.LocalPeerId)
            {
                // the lobby's host left: keep everyone who is still here
                for (int i = Lobby.Count - 1; i >= 0; i--)
                {
                    bool here = false;
                    foreach (var p in Session.Peers) if (p.Id == Lobby[i].PeerId) here = true;
                    if (!here) Lobby.RemoveAt(i);
                }
                BroadcastLobby();
            }
            if (Phase != NetPhase.Playing) return;
            if (master == Session.LocalPeerId && !Acting) BecomeMaster();
            else if (master != Session.LocalPeerId && Acting) StepDown();
            if (!Acting) ResendCommands(all: true);   // the new master dedupes what it already has
        }

        /// <summary>Most recent session events for telemetry, e.g. "master 3 -> 5 in 2.2 s".</summary>
        private void Note(string kind, string detail) => Telemetry?.NetEvent(kind, detail);
    }
}
