#nullable enable
using System;
using System.Collections.Generic;

namespace HollowLaws.Net.Fusion
{
    /// <summary>
    /// STUB until the Photon Fusion 2.1 SDK is imported (the owner downloads it with their Photon login; the App IDs are
    /// in the git-ignored config/photon.secret.json). It compiles with no Photon types and fails every join with
    /// <see cref="JoinFailure.OnlineUnavailable"/>, so release builds say "online play needs the Photon SDK" instead of
    /// crashing. Everything above the transport (NetMatchDriver, the Friends screens, codes, quick play, migration,
    /// prediction) is done and tested over LoopbackNetSession; this class is the only piece left.
    ///
    /// What the real adapter must do (docs/netcode.md §6 has the full table):
    /// <list type="number">
    /// <item>One NetworkRunner (DontDestroyOnLoad) with <c>GameMode.Shared</c>. PhotonAppSettings: AppIdFusion and
    /// AppIdVoice from config/photon.secret.json (copied into the settings asset by an editor script, never committed),
    /// <c>AppVersion = NetVersion.PhotonAppVersion</c>, <c>FixedRegion</c> = the code's region (join) or the chosen
    /// region (create / quick play; best region from the name server's ping list -> RegionPings).</item>
    /// <item>CreateRoom: <c>StartGame(SessionName = RoomCode.Generate(region, crypto).Key, PlayerCount = 5,
    /// IsVisible = quickPlay, IsOpen = true, SessionProperties = { "v": BuildKey, "qp": quickPlay })</c>. If the session
    /// already had players (a code collision), leave and retry with a new code.</item>
    /// <item>JoinRoom: <c>EnableClientSessionCreation = false</c> so a missing room fails instead of being created.
    /// Map <c>StartGameResult.ShutdownReason</c>: GameNotFound -> NotFound, GameIsFull -> Full, GameClosed -> Closed,
    /// PhotonCloudTimeout / ConnectionRefused / ConnectionTimeout / OperationTimeout -> Network, InvalidRegion -> WrongRegion,
    /// anything else -> Network. After joining, compare the session property "v" with our BuildKey: different -> leave
    /// and report WrongVersion. On NotFound, optionally probe the other regions for the same key -> WrongRegion(detail).</item>
    /// <item>QuickPlay: best region; <c>StartGame</c> with <c>SessionProperties</c> filter {"v": BuildKey, "qp": true}
    /// and <c>MatchmakingMode.FillRoom</c>; creates a visible room if none (JoinResult.Created = true).</item>
    /// <item>Peers / PeerJoined / PeerLeft: <c>Runner.ActivePlayers</c>, INetworkRunnerCallbacks.OnPlayerJoined/Left
    /// (Id = PlayerRef.PlayerId, Name from a networked player property or the Hello message).</item>
    /// <item>IsMaster: <c>Runner.IsSharedModeMasterClient</c>; MasterPeerId: the shared-mode master client PlayerRef.
    /// Raise MasterChanged whenever that changes (poll it in Poll(); Fusion 2.1 also has a master-client-changed
    /// callback). RequestMasterTakeover: the Fusion 2.1 master reassign request (the master can hand over with
    /// <c>Runner.SetMasterClient</c>).</item>
    /// <item>Send: reliable -> <c>Runner.SendReliableDataToPlayer(player, key, bytes)</c> (one call per target; the
    /// 1 Hz keyframe is ~1.3-1.6 KB); unreliable -> an unreliable RPC on a session-wide NetworkObject
    /// (<c>[Rpc(RpcSources.All, RpcTargets.All, Channel = RpcChannel.Unreliable)]</c> with a byte[] payload, the
    /// ~150-200 B digest and ~60 B input). NetTarget.Master resolves to the current master PlayerRef.
    /// MessageReceived: from <c>OnReliableDataReceived</c> and the RPC; pass the bytes as an ArraySegment.</item>
    /// <item>Poll: Fusion raises callbacks on the main thread during its own update; buffer them and raise our events
    /// from Poll so NetMatchDriver sees one order. RttMs = <c>Runner.GetPlayerRtt(Runner.LocalPlayer)</c> in ms.</item>
    /// <item>Leave: <c>Runner.Shutdown()</c>. On app pause the game calls NetMatchDriver.NotifyBackground, then on
    /// resume always tears down and rejoins with the stored room and token (research/12 rule 6).</item>
    /// </list>
    /// Do not sync physics or NetworkTransforms for the entity: the master's digest is the only source (no lockstep).
    /// </summary>
    public sealed class FusionNetSession : INetSession
    {
        /// <summary>Set to true by the real adapter. NetService shows the "needs the Photon SDK" message while false.</summary>
        public const bool SdkPresent = false;

        private readonly List<NetPeer> _none = new List<NetPeer>();
        private readonly List<RegionPing> _pings = new List<RegionPing>();
        private bool _failPending;

        public NetConnectionState State { get; private set; } = NetConnectionState.Disconnected;
        public JoinFailure LastFailure { get; private set; }
        public RoomCode Room => default;
        public bool IsQuickPlayRoom => false;
        public string Region => "";
        public int LocalPeerId => -1;
        public int MasterPeerId => -1;
        public bool IsMaster => false;
        public IReadOnlyList<NetPeer> Peers => _none;
        public int RttMs => -1;
        public IReadOnlyList<RegionPing> RegionPings => _pings;

        public event Action<NetConnectionState>? StateChanged;
        public event Action<JoinResult>? JoinCompleted;
#pragma warning disable 67   // raised by the real adapter
        public event Action<NetPeer>? PeerJoined;
        public event Action<NetPeer>? PeerLeft;
        public event Action<int>? MasterChanged;
        public event Action<int, NetChannel, ArraySegment<byte>>? MessageReceived;
#pragma warning restore 67

        public void CreateRoom(string region, bool quickPlay, NetJoinRequest who) => Unavailable();
        public void JoinRoom(RoomCode code, NetJoinRequest who) => Unavailable();
        public void QuickPlay(NetJoinRequest who) => Unavailable();

        private void Unavailable()
        {
            State = NetConnectionState.Connecting;
            StateChanged?.Invoke(State);
            _failPending = true;     // reported from Poll, like a real connection attempt
        }

        public void Poll()
        {
            if (!_failPending) return;
            _failPending = false;
            LastFailure = JoinFailure.OnlineUnavailable;
            State = NetConnectionState.Failed;
            StateChanged?.Invoke(State);
            JoinCompleted?.Invoke(new JoinResult { Failure = JoinFailure.OnlineUnavailable });
        }

        public void Leave() { State = NetConnectionState.Disconnected; }
        public void SetRoomOpen(bool open) { }
        public void RequestMasterTakeover() { }
        public void Send(int target, NetChannel channel, byte[] data, int offset, int count) { }
        public void Dispose() => Leave();
    }
}
