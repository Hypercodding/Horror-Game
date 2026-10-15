using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using Fusion.Sockets;
using UnityEngine;

namespace HollowLaws.Net.Fusion
{
    /// <summary>
    /// <see cref="INetSession"/> over Photon Fusion 2.1 in Shared Mode (docs/netcode.md §7). One NetworkRunner per room
    /// on a DontDestroyOnLoad object; the master client runs the authoritative match (NetMatchDriver), Fusion carries
    /// bytes: static RPCs for small messages (reliable and unreliable), reliable data streams for keyframes. Fusion's
    /// callbacks are buffered and raised from <see cref="Poll"/>, so the driver always sees one order on one thread.
    /// App IDs come from <see cref="PhotonSecrets"/> at runtime and go into a copy of the settings, never an asset.
    /// </summary>
    public sealed class FusionNetSession : INetSession, INetworkRunnerCallbacks
    {
        /// <summary>The Fusion SDK is in the project; online play also needs App IDs (<see cref="PhotonSecrets"/>).</summary>
        public const bool SdkPresent = true;
        /// <summary>Above this, a reliable message goes as a reliable data stream instead of an RPC.</summary>
        public const int MaxRpcBytes = 400;
        /// <summary>Tests: several runners in one process (Fusion multi-peer mode).</summary>
        public static bool MultiPeer;

        private enum Kind : byte { Message, Join, PeerJoined, PeerLeft, Master, Lost }

        private struct Pending
        {
            public Kind Kind;
            public int Sender;
            public NetChannel Channel;
            public byte[] Buf;
            public int Len;
            public NetPeer Peer;
            public JoinResult Join;
        }

        private static readonly Dictionary<NetworkRunner, FusionNetSession> ByRunner = new Dictionary<NetworkRunner, FusionNetSession>();

        private readonly List<Pending> _queue = new List<Pending>();
        private readonly List<Pending> _drain = new List<Pending>();
        private readonly Stack<byte[]> _pool = new Stack<byte[]>();
        private readonly List<NetPeer> _peers = new List<NetPeer>();
        private readonly List<RegionPing> _pings = new List<RegionPing>();
        private NetworkRunner _runner;
        private GameObject _host;
        private bool _joining, _quickPlay, _created;
        private string _key = "";
        private string _buildKey = "";
        private int _master = -1;
        private int _generation;
        private readonly List<PlayerRef> _players = new List<PlayerRef>();
        private ushort _chunkId;
        private readonly byte[] _chunk = new byte[MaxRpcBytes];
        private readonly Dictionary<int, (ushort id, int count, int got, byte[] buf, int len)> _assembly =
            new Dictionary<int, (ushort, int, int, byte[], int)>();

        /// <summary>Voice for this room (null when off or no Voice App ID). Set up before the runner starts.</summary>
        public FusionVoice Voice { get; private set; }
        /// <summary>Whether to start voice in the next room (rule 12: off with strangers by default).</summary>
        public Func<bool, bool> WantVoice = quickPlay => !quickPlay;

        public NetConnectionState State { get; private set; } = NetConnectionState.Disconnected;
        public JoinFailure LastFailure { get; private set; }
        public RoomCode Room { get; private set; }
        public bool IsQuickPlayRoom => _quickPlay;
        public string Region { get; private set; } = "";
        public int LocalPeerId => _runner != null && _runner.IsRunning ? _runner.LocalPlayer.PlayerId : -1;
        public int MasterPeerId => _master;
        public bool IsMaster => State == NetConnectionState.InRoom && _runner != null && _runner.IsSharedModeMasterClient;
        public IReadOnlyList<NetPeer> Peers => _peers;
        public int RttMs => _runner != null && _runner.IsRunning ? (int)(_runner.GetPlayerRtt(_runner.LocalPlayer) * 1000) : -1;
        public IReadOnlyList<RegionPing> RegionPings => _pings;

        public event Action<NetConnectionState> StateChanged;
        public event Action<JoinResult> JoinCompleted;
        public event Action<NetPeer> PeerJoined;
        public event Action<NetPeer> PeerLeft;
        public event Action<int> MasterChanged;
        public event Action<int, NetChannel, ArraySegment<byte>> MessageReceived;

        // ---------------------------------------------------------------- joining

        public void CreateRoom(string region, bool quickPlay, NetJoinRequest who) =>
            Start(who, quickPlay, create: true, region: region, key: NewKey());

        public void JoinRoom(RoomCode code, NetJoinRequest who)
        {
            if (!code.IsValid) { FailNow(JoinFailure.InvalidCode); return; }
            Start(who, quickPlay: false, create: false, region: code.PhotonRegion, key: code.Key);
        }

        public void QuickPlay(NetJoinRequest who) => Start(who, quickPlay: true, create: true, region: "", key: null);

        private static string NewKey()
        {
            using (var rng = RandomNumberGenerator.Create())
            {
                var b = new byte[4];
                return RoomCode.Generate("eu", () => { rng.GetBytes(b); return BitConverter.ToUInt32(b, 0); }).Key;
            }
        }

        private void FailNow(JoinFailure f, string detail = null)
        {
            LastFailure = f;
            SetState(NetConnectionState.Failed);
            Enqueue(new Pending { Kind = Kind.Join, Join = new JoinResult { Failure = f, Detail = detail } });
        }

        private async void Start(NetJoinRequest who, bool quickPlay, bool create, string region, string key)
        {
            if (State == NetConnectionState.Connecting || State == NetConnectionState.InRoom) return;
            Teardown();                                              // a runner left over from a lost connection
            int generation = ++_generation;
            if (!PhotonSecrets.HasFusion) { FailNow(JoinFailure.OnlineUnavailable, "no Photon App ID in this build (config/photon.secret.json)"); return; }
            LastFailure = JoinFailure.None;
            _joining = true;
            _quickPlay = quickPlay;
            _created = false;
            _buildKey = who.BuildKey;
            SetState(NetConnectionState.Connecting);

            for (int attempt = 0; attempt < 3; attempt++)
            {
                CreateRunner(quickPlay);
                var settings = PhotonAppSettings.Global.AppSettings.GetCopy();
                settings.AppIdFusion = PhotonSecrets.FusionAppId;
                settings.AppIdVoice = PhotonSecrets.VoiceAppId;
                settings.AppVersion = NetVersion.PhotonAppVersion;
                settings.FixedRegion = !string.IsNullOrEmpty(region) ? region : PhotonSecrets.Region;
                var config = NetworkProjectConfig.Deserialize(NetworkProjectConfig.Serialize(NetworkProjectConfig.Global));   // a copy: the asset is untouched
                config.AllowMasterClientReassignRequest = true;      // the 2 s stall rule: a phone may ask to take over
                config.MasterClientRequestReassignThreshold = 2f;
                if (MultiPeer) config.PeerMode = NetworkProjectConfig.PeerModes.Multiple;
                var props = new Dictionary<string, SessionProperty>
                {
                    [NetVersion.PropertyKey] = who.BuildKey,
                    [NetVersion.QuickPlayKey] = quickPlay ? 1 : 0,
                };
                var args = new StartGameArgs
                {
                    GameMode = GameMode.Shared,
                    SessionName = key,
                    SessionNameGenerator = key == null ? () => NewKey() : null,
                    PlayerCount = global::HollowLaws.Net.QuickPlay.MaxPlayers,
                    IsVisible = quickPlay,
                    IsOpen = true,
                    EnableClientSessionCreation = create,
                    CustomPhotonAppSettings = settings,
                    Config = config,
                    SceneManager = _host.GetComponent<NetworkSceneManagerDefault>(),
                };
                if (quickPlay)
                {
                    args.SessionProperties = props;       // also the matchmaking filter: same build, quick play only
                    args.MatchmakingMode = global::Photon.Realtime.MatchmakingMode.FillRoom;
                }
                else args.SessionProperties = props;

                StartGameResult result;
                var runner = _runner;
                try { result = await runner.StartGame(args); }
                catch (Exception e) { Debug.LogWarning("[Fusion] StartGame threw: " + e.Message); result = null; }
                if (generation != _generation || _runner != runner)  // left (or started again) while connecting
                {
                    if (runner != null && runner.IsRunning) { ByRunner.Remove(runner); runner.RemoveCallbacks(this); runner.Shutdown(); }
                    return;
                }
                if (result == null || !result.Ok)
                {
                    var reason = result != null ? result.ShutdownReason : ShutdownReason.Error;
                    Debug.Log($"[Fusion] start failed: {reason} {(result != null ? result.ErrorMessage : "")}");
                    Teardown();
                    FailNow(Map(reason), reason == ShutdownReason.InvalidRegion ? region : null);
                    return;
                }
                // a fresh code that turned out to be taken (someone else's room): leave and draw another
                if (create && key != null && _runner.SessionInfo.PlayerCount > 1 && !quickPlay)
                {
                    Teardown();
                    key = NewKey();
                    continue;
                }
                // a room by code from another build: say so instead of mixing builds (rule 3)
                if (_runner.SessionInfo.Properties != null && _runner.SessionInfo.Properties.TryGetValue(NetVersion.PropertyKey, out var v)
                    && (string)v != who.BuildKey)
                {
                    Teardown();
                    FailNow(JoinFailure.WrongVersion);
                    return;
                }
                OnStarted(create, quickPlay);
                return;
            }
            Teardown();
            FailNow(JoinFailure.Network, "could not find a free room code");
        }

        private void CreateRunner(bool quickPlay)
        {
            _host = new GameObject("FusionRunner");
            UnityEngine.Object.DontDestroyOnLoad(_host);
            _runner = _host.AddComponent<NetworkRunner>();
            _runner.ProvideInput = false;
            _host.AddComponent<NetworkSceneManagerDefault>();
            _host.AddComponent<FusionRelay>();
            Voice = PhotonSecrets.HasVoice && WantVoice(quickPlay) ? FusionVoice.Attach(_host) : null;
            _runner.AddCallbacks(this);
            ByRunner[_runner] = this;
        }

        /// <summary>Diagnostics for logs and tests: the Fusion session as the cloud reports it.</summary>
        public string Describe() => _runner == null ? "no runner" :
            $"running={_runner.IsRunning} cloud={_runner.IsCloudReady} session={_runner.SessionInfo?.Name} region={_runner.SessionInfo?.Region} " +
            $"open={_runner.SessionInfo?.IsOpen} visible={_runner.SessionInfo?.IsVisible} players={_runner.SessionInfo?.PlayerCount} master={_runner.IsSharedModeMasterClient}";

        private void OnStarted(bool create, bool quickPlay)
        {
            Region = _runner.SessionInfo.Region ?? "";
            _key = _runner.SessionInfo.Name ?? "";
            var prefix = NetRegions.ToPrefix(Region) ?? Region.ToUpperInvariant();
            Room = new RoomCode(prefix, _key);
            _created = _runner.SessionInfo.PlayerCount <= 1 && create;
            _peers.Clear();
            _players.Clear();
            foreach (var p in _runner.ActivePlayers) { _peers.Add(Peer(p)); _players.Add(p); }
            _master = _runner.GetMasterClient().PlayerId;
            _joining = false;
            SetState(NetConnectionState.InRoom);
            Debug.Log("[Fusion] in room " + Room + ": " + Describe());
            Enqueue(new Pending { Kind = Kind.Join, Join = new JoinResult { Code = Room, Created = _created, QuickPlay = quickPlay } });
        }

        private NetPeer Peer(PlayerRef p) => new NetPeer(p.PlayerId, "Warden " + p.PlayerId, p == _runner.LocalPlayer);

        private static JoinFailure Map(ShutdownReason r)
        {
            switch (r)
            {
                case ShutdownReason.GameNotFound: return JoinFailure.NotFound;
                case ShutdownReason.GameIsFull: return JoinFailure.Full;
                case ShutdownReason.GameClosed: return JoinFailure.Closed;
                case ShutdownReason.InvalidRegion: return JoinFailure.WrongRegion;
                case ShutdownReason.IncompatibleConfiguration: return JoinFailure.WrongVersion;
                case ShutdownReason.InvalidAuthentication:
                case ShutdownReason.CustomAuthenticationFailed: return JoinFailure.OnlineUnavailable;
                default: return JoinFailure.Network;   // timeouts, refused, max CCU, cancelled, errors
            }
        }

        public void Leave()
        {
            _generation++;
            if (_runner == null && State == NetConnectionState.Disconnected) return;
            Teardown();
            LastFailure = JoinFailure.Left;
            SetState(NetConnectionState.Disconnected);
        }

        private void Teardown()
        {
            var r = _runner;
            _runner = null;
            _peers.Clear();
            _players.Clear();
            _assembly.Clear();
            _master = -1;
            _joining = false;
            Room = default;
            if (r != null)
            {
                ByRunner.Remove(r);
                r.RemoveCallbacks(this);
                if (r.IsRunning) r.Shutdown();
            }
            if (_host != null) UnityEngine.Object.Destroy(_host, 1f);
            _host = null;
            Voice = null;
        }

        public void SetRoomOpen(bool open)
        {
            if (_runner != null && _runner.IsRunning && IsMaster) _runner.SessionInfo.IsOpen = open;
        }

        public void HandOverMaster(int toPeer)
        {
            if (_runner == null || !_runner.IsRunning || !IsMaster) return;
            foreach (var p in _players)
                if (p != _runner.LocalPlayer && (toPeer < 0 || p.PlayerId == toPeer)) { _runner.SetMasterClient(p); return; }
        }

        public void RequestMasterTakeover()
        {
            if (_runner != null && _runner.IsRunning && !IsMaster) _runner.RequestMasterClientReassign();
        }

        public void Dispose() => Leave();

        /// <summary>Tests: freeze this phone's runner (no updates, so no traffic), like an app stalled by a phone call.</summary>
        public void FreezeForTests(bool frozen) { if (_host != null) _host.SetActive(!frozen); }

        // ---------------------------------------------------------------- messages

        public void Send(int target, NetChannel channel, byte[] data, int offset, int count)
        {
            if (_runner == null || !_runner.IsRunning || State != NetConnectionState.InRoom) return;
            if (target == NetTarget.Master) { SendTo(_runner.GetMasterClient(), channel, data, offset, count); return; }
            foreach (var p in _players)                      // cached list: no allocation per send
            {
                if (p == _runner.LocalPlayer) continue;
                if (target >= 0 && p.PlayerId != target) continue;
                SendTo(p, channel, data, offset, count);
            }
        }

        /// <summary>
        /// Every message travels as an RPC, so the server stamps who sent it (RpcInfo.Source): nothing a peer writes can
        /// claim another sender. Reliable messages carry a one-byte frame (0 whole, 1 chunk) and big ones (keyframes) are
        /// split into ordered chunks; unreliable ones are sent whole (they are always small).
        /// </summary>
        private void SendTo(PlayerRef p, NetChannel channel, byte[] data, int offset, int count)
        {
            if (p == _runner.LocalPlayer || !p.IsRealPlayer) return;
            if (channel == NetChannel.Unreliable)
            {
                if (count <= MaxRpcBytes) FusionRelay.RpcUnreliable(_runner, p, FusionRelay.Buffer(data, offset, count));
                return;
            }
            const int Whole = MaxRpcBytes - 1, Part = MaxRpcBytes - 7;
            if (count <= Whole)
            {
                _chunk[0] = 0;
                Buffer.BlockCopy(data, offset, _chunk, 1, count);
                FusionRelay.RpcReliable(_runner, p, FusionRelay.Buffer(_chunk, 0, count + 1));
                return;
            }
            int parts = (count + Part - 1) / Part;
            ushort id = ++_chunkId;
            for (int i = 0; i < parts; i++)
            {
                int n = Math.Min(Part, count - i * Part);
                _chunk[0] = 1;
                _chunk[1] = (byte)id; _chunk[2] = (byte)(id >> 8);
                _chunk[3] = (byte)i; _chunk[4] = (byte)(i >> 8);
                _chunk[5] = (byte)parts; _chunk[6] = (byte)(parts >> 8);
                Buffer.BlockCopy(data, offset + i * Part, _chunk, 7, n);
                FusionRelay.RpcReliable(_runner, p, FusionRelay.Buffer(_chunk, 0, n + 7));
            }
        }

        internal static void Deliver(NetworkRunner runner, PlayerRef from, NetChannel ch, byte[] data)
        {
            if (data == null || !ByRunner.TryGetValue(runner, out var s) || !from.IsRealPlayer) return;
            if (ch == NetChannel.Unreliable) { s.EnqueueMessage(from.PlayerId, ch, data, 0, data.Length); return; }
            s.Reassemble(from.PlayerId, data);
        }

        private void Reassemble(int sender, byte[] d)
        {
            if (d.Length < 1) return;
            if (d[0] == 0) { EnqueueMessage(sender, NetChannel.Reliable, d, 1, d.Length - 1); return; }
            if (d[0] != 1 || d.Length < 7) return;
            ushort id = (ushort)(d[1] | d[2] << 8);
            int index = d[3] | d[4] << 8, count = d[5] | d[6] << 8, n = d.Length - 7;
            if (count < 1 || count > 256 || index >= count) return;
            _assembly.TryGetValue(sender, out var a);
            if (index == 0) a = (id, count, 0, a.buf ?? new byte[4096], 0);
            if (a.id != id || a.got != index) { _assembly.Remove(sender); return; }   // a gap: drop (reliable keeps order)
            if (a.buf.Length < a.len + n) Array.Resize(ref a.buf, Math.Max(a.buf.Length * 2, a.len + n));
            Buffer.BlockCopy(d, 7, a.buf, a.len, n);
            a.len += n;
            a.got++;
            if (a.got == a.count) { EnqueueMessage(sender, NetChannel.Reliable, a.buf, 0, a.len); a.got = 0; a.len = 0; a.id = 0; }
            _assembly[sender] = a;
        }

        private void EnqueueMessage(int sender, NetChannel ch, byte[] data, int offset, int count)
        {
            var buf = _pool.Count > 0 && _pool.Peek().Length >= count ? _pool.Pop() : new byte[Math.Max(count, 256)];
            Buffer.BlockCopy(data, offset, buf, 0, count);
            Enqueue(new Pending { Kind = Kind.Message, Sender = sender, Channel = ch, Buf = buf, Len = count });
        }

        private void Enqueue(Pending p) { lock (_queue) _queue.Add(p); }

        // ---------------------------------------------------------------- poll

        public void Poll()
        {
            if (_runner != null && _runner.IsRunning && State == NetConnectionState.InRoom)
            {
                // read Fusion's own state every poll (the callbacks are a hint, this is the truth)
                int m = _runner.IsSharedModeMasterClient ? _runner.LocalPlayer.PlayerId : _runner.GetMasterClient().PlayerId;
                if (m != _master && m > 0)
                {
                    Debug.Log($"[Fusion] master is now {m} (was {_master}; local {_runner.LocalPlayer.PlayerId})");
                    _master = m;
                    Enqueue(new Pending { Kind = Kind.Master, Sender = m });
                }
                if (++_peerSync % 10 == 0) SyncPeers();
            }
            lock (_queue) { _drain.AddRange(_queue); _queue.Clear(); }
            foreach (var p in _drain)
            {
                switch (p.Kind)
                {
                    case Kind.Message:
                        if (State == NetConnectionState.InRoom) MessageReceived?.Invoke(p.Sender, p.Channel, new ArraySegment<byte>(p.Buf, 0, p.Len));
                        if (_pool.Count < 64) _pool.Push(p.Buf);
                        break;
                    case Kind.Join: JoinCompleted?.Invoke(p.Join); break;
                    case Kind.PeerJoined: PeerJoined?.Invoke(p.Peer); break;
                    case Kind.PeerLeft: PeerLeft?.Invoke(p.Peer); break;
                    case Kind.Master: MasterChanged?.Invoke(p.Sender); break;
                    case Kind.Lost: break;
                }
            }
            _drain.Clear();
        }

        private int _peerSync;
        private readonly HashSet<int> _seen = new HashSet<int>();

        /// <summary>Peers from Runner.ActivePlayers: joins and leaves the callbacks may not have reported.</summary>
        private void SyncPeers()
        {
            _seen.Clear();
            _players.Clear();
            foreach (var p in _runner.ActivePlayers)
            {
                _seen.Add(p.PlayerId);
                _players.Add(p);
                bool known = false;
                for (int i = 0; i < _peers.Count; i++) if (_peers[i].Id == p.PlayerId) { known = true; break; }
                if (known) continue;
                var peer = Peer(p);
                _peers.Add(peer);
                Debug.Log($"[Fusion] peer {peer.Id} joined");
                if (!peer.IsLocal) Enqueue(new Pending { Kind = Kind.PeerJoined, Peer = peer });
            }
            for (int i = _peers.Count - 1; i >= 0; i--)
            {
                if (_seen.Contains(_peers[i].Id)) continue;
                var peer = _peers[i];
                _peers.RemoveAt(i);
                Debug.Log($"[Fusion] peer {peer.Id} left");
                Enqueue(new Pending { Kind = Kind.PeerLeft, Peer = peer });
            }
        }

        private void SetState(NetConnectionState s)
        {
            if (State == s) return;
            State = s;
            StateChanged?.Invoke(s);
        }

        // ---------------------------------------------------------------- Fusion callbacks (buffered)

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            if (State != NetConnectionState.InRoom || player == runner.LocalPlayer) return;
            var peer = Peer(player);
            for (int i = 0; i < _peers.Count; i++) if (_peers[i].Id == peer.Id) return;
            _peers.Add(peer);
            Enqueue(new Pending { Kind = Kind.PeerJoined, Peer = peer });
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            for (int i = 0; i < _peers.Count; i++)
                if (_peers[i].Id == player.PlayerId)
                {
                    var peer = _peers[i];
                    _peers.RemoveAt(i);
                    Enqueue(new Pending { Kind = Kind.PeerLeft, Peer = peer });
                    return;
                }
        }

        public void OnShutdown(NetworkRunner runner, ShutdownReason reason)
        {
            if (runner != _runner || _joining) return;       // a failed start is reported by Start()
            Debug.Log("[Fusion] shut down: " + reason);
            Teardown();
            LastFailure = reason == ShutdownReason.Ok ? JoinFailure.Left : Map(reason);
            SetState(reason == ShutdownReason.Ok ? NetConnectionState.Disconnected : NetConnectionState.Failed);
        }

        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            if (runner != _runner || _joining) return;
            Debug.Log("[Fusion] disconnected: " + reason);
            LastFailure = JoinFailure.Network;
            SetState(NetConnectionState.Failed);
        }

        // reliable data streams are not used: their sender cannot be told from the callback (a peer could pose as the master)
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }

        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnInput(NetworkRunner runner, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnSceneLoadDone(NetworkRunner runner) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
    }
}
