#nullable enable
using System;
using System.Collections.Generic;

namespace HollowLaws.Net
{
    public enum NetConnectionState { Disconnected, Connecting, InRoom, Leaving, Failed }

    /// <summary>Unreliable: may drop or reorder (inputs, digests). Reliable: arrives once, in order per sender.</summary>
    public enum NetChannel : byte { Unreliable = 0, Reliable = 1 }

    /// <summary>Message targets besides a peer id.</summary>
    public static class NetTarget
    {
        /// <summary>Every other peer in the room.</summary>
        public const int Others = -1;
        /// <summary>Whoever is master when the message reaches the cloud.</summary>
        public const int Master = -2;
    }

    /// <summary>One phone in the room. Fusion: a PlayerRef (Id = PlayerRef.PlayerId).</summary>
    public struct NetPeer
    {
        public int Id;
        public string Name;
        public bool IsLocal;
        public NetPeer(int id, string name, bool isLocal) { Id = id; Name = name; IsLocal = isLocal; }
        public override string ToString() => $"{Name}#{Id}";
    }

    /// <summary>Who is joining. The token identifies the player across reconnects (later: the UGS account id).</summary>
    public sealed class NetJoinRequest
    {
        public string PlayerName = "Warden";
        /// <summary>The body and uniform tint chosen in the Warden Room.</summary>
        public WardenLook Look;
        public string PlayerToken = "";
        /// <summary><see cref="NetVersion.BuildKey"/> of this build.</summary>
        public string BuildKey = "";
    }

    public struct JoinResult
    {
        public bool Ok => Failure == JoinFailure.None;
        public JoinFailure Failure;
        public RoomCode Code;
        /// <summary>This peer created the room (and is its first master).</summary>
        public bool Created;
        public bool QuickPlay;
        /// <summary>Extra for the message: the room's real region for WrongRegion, a code error for InvalidCode.</summary>
        public string? Detail;
    }

    /// <summary>
    /// Everything the game needs from the network, so the transport can be swapped: <c>LoopbackNetSession</c> (tests and
    /// the dev -loopback mode, in process) and <c>FusionNetSession</c> (Photon Fusion 2.1, Shared Mode: one cloud room,
    /// one master client that runs the authoritative match). The game logic on top is <see cref="NetMatchDriver"/>.
    /// All callbacks are raised from <see cref="Poll"/> on the caller's thread, never from a socket thread.
    /// The payload passed to <see cref="MessageReceived"/> is only valid during the callback (buffers are reused).
    /// </summary>
    public interface INetSession : IDisposable
    {
        NetConnectionState State { get; }
        /// <summary>The last failure (None while fine). Fusion: mapped from StartGameResult.ShutdownReason / OnShutdown.</summary>
        JoinFailure LastFailure { get; }
        /// <summary>The room we are in (default when none). Fusion: region = FixedRegion, key = SessionName.</summary>
        RoomCode Room { get; }
        bool IsQuickPlayRoom { get; }
        /// <summary>Photon region token we are connected to ("eu").</summary>
        string Region { get; }
        int LocalPeerId { get; }
        /// <summary>The master's peer id (-1 unknown). Fusion: the shared-mode master client's PlayerRef.</summary>
        int MasterPeerId { get; }
        /// <summary>Fusion: Runner.IsSharedModeMasterClient.</summary>
        bool IsMaster { get; }
        /// <summary>Everyone in the room, local peer included, in join order. Fusion: Runner.ActivePlayers.</summary>
        IReadOnlyList<NetPeer> Peers { get; }
        /// <summary>Round trip to the cloud in ms (-1 unknown). Fusion: Runner.GetPlayerRtt(LocalPlayer).</summary>
        int RttMs { get; }
        /// <summary>Regions and their pings, best first when known (quick play and the region label).</summary>
        IReadOnlyList<RegionPing> RegionPings { get; }

        /// <summary>Make a new invite-only room in this Photon region ("eu"); a code is generated. JoinCompleted follows.</summary>
        void CreateRoom(string region, bool quickPlay, NetJoinRequest who);
        /// <summary>Join by code: connects to the code's region. Never creates. JoinCompleted follows.</summary>
        void JoinRoom(RoomCode code, NetJoinRequest who);
        /// <summary>Best region; join an open quick-play room of this build or create one. JoinCompleted follows.</summary>
        void QuickPlay(NetJoinRequest who);
        void Leave();
        /// <summary>Master only: stop new players joining (Fusion: SessionInfo.IsOpen).</summary>
        void SetRoomOpen(bool open);
        /// <summary>
        /// Ask the cloud to make this peer the master because the current one stopped responding (Fusion 2.1 master
        /// reassign request; the master can also hand over with Runner.SetMasterClient).
        /// </summary>
        void RequestMasterTakeover();
        /// <summary>
        /// Master only: give the master role to another peer now (the app is going to the background, e.g. a phone call).
        /// Fusion: Runner.SetMasterClient(another player). Without it, a paused master whose transport keeps the connection
        /// alive is only replaced when Photon times it out (~10 s), because a reassign request needs a 2 s idle connection.
        /// </summary>
        void HandOverMaster(int toPeer);

        /// <summary>Send bytes to a peer id, <see cref="NetTarget.Others"/> or <see cref="NetTarget.Master"/>. Copied before return.</summary>
        void Send(int target, NetChannel channel, byte[] data, int offset, int count);

        /// <summary>Deliver what has arrived and raise the events below. Call once per frame.</summary>
        void Poll();

        event Action<NetConnectionState>? StateChanged;
        event Action<JoinResult>? JoinCompleted;
        event Action<NetPeer>? PeerJoined;
        event Action<NetPeer>? PeerLeft;
        /// <summary>The new master's peer id (also raised on the old master if it is still connected).</summary>
        event Action<int>? MasterChanged;
        /// <summary>(sender peer id, channel, payload valid during the call).</summary>
        event Action<int, NetChannel, ArraySegment<byte>>? MessageReceived;
    }
}
