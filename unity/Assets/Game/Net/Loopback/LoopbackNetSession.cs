#nullable enable
using System;
using System.Collections.Generic;

namespace HollowLaws.Net.Loopback
{
    /// <summary>
    /// One phone on the <see cref="LoopbackCloud"/>: implements <see cref="INetSession"/> in process, with the link's
    /// latency, jitter and loss applied to everything it sends and receives. For tests and the dev -loopback mode.
    /// </summary>
    public sealed class LoopbackNetSession : INetSession
    {
        private enum Kind : byte { Message, Join, PeerJoined, PeerLeft, Master }

        private struct Delivery
        {
            public double At;
            public long Seq;
            public Kind Kind;
            public int Sender;
            public NetChannel Channel;
            public byte[]? Buf;
            public int Len;
            public NetPeer Peer;
            public JoinResult Join;
            public NetPeer[]? Peers;
            public LoopbackRoom? Room;
        }

        private readonly LoopbackCloud _cloud;
        private readonly List<Delivery> _inbox = new List<Delivery>();
        private readonly Dictionary<int, double> _lastReliable = new Dictionary<int, double>();
        private readonly List<NetPeer> _peers = new List<NetPeer>();
        private long _seq;
        private LoopbackRoom? _room;

        public int Id { get; }
        public string Name { get; }
        public LinkProfile Link { get; }
        internal bool Dead;
        internal double DeadAt;

        internal LoopbackNetSession(LoopbackCloud cloud, int id, string name, LinkProfile link)
        {
            _cloud = cloud;
            Id = id;
            Name = name;
            Link = link;
        }

        public NetConnectionState State { get; private set; } = NetConnectionState.Disconnected;
        public JoinFailure LastFailure { get; private set; }
        public RoomCode Room { get; private set; }
        public bool IsQuickPlayRoom { get; private set; }
        public string Region => Room.IsValid ? Room.PhotonRegion : "";
        public int LocalPeerId => Id;
        public int MasterPeerId { get; private set; } = -1;
        public bool IsMaster => State == NetConnectionState.InRoom && MasterPeerId == Id;
        public IReadOnlyList<NetPeer> Peers => _peers;
        public int RttMs => (int)(2 * Link.LatencyMs + Link.JitterMs);
        public IReadOnlyList<RegionPing> RegionPings => _cloud.RegionPings;
        /// <summary>The app was killed (tests): it neither sends nor receives.</summary>
        public bool IsDead => Dead;

        public event Action<NetConnectionState>? StateChanged;
        public event Action<JoinResult>? JoinCompleted;
        public event Action<NetPeer>? PeerJoined;
        public event Action<NetPeer>? PeerLeft;
        public event Action<int>? MasterChanged;
        public event Action<int, NetChannel, ArraySegment<byte>>? MessageReceived;

        private double Up => _cloud.OneWay(Link);

        public void CreateRoom(string region, bool quickPlay, NetJoinRequest who)
        {
            if (!BeginConnect()) return;
            _cloud.Schedule(_cloud.Now + Up, () => _cloud.DoCreate(this, region, quickPlay, who));
        }

        public void JoinRoom(RoomCode code, NetJoinRequest who)
        {
            if (!BeginConnect()) return;
            if (!code.IsValid) { Fail(JoinFailure.InvalidCode); return; }
            _cloud.Schedule(_cloud.Now + Up, () => _cloud.DoJoin(this, code, who));
        }

        public void QuickPlay(NetJoinRequest who)
        {
            if (!BeginConnect()) return;
            _cloud.Schedule(_cloud.Now + Up + 0.1, () => _cloud.DoQuickPlay(this, who));   // + region pings
        }

        private bool BeginConnect()
        {
            if (State == NetConnectionState.Connecting || State == NetConnectionState.InRoom || Dead) return false;
            LastFailure = JoinFailure.None;
            SetState(NetConnectionState.Connecting);
            return true;
        }

        private void Fail(JoinFailure f) => Fail(new JoinResult { Failure = f });

        private void Fail(JoinResult r)
        {
            LastFailure = r.Failure;
            LastDetail = r.Detail;
            SetState(NetConnectionState.Failed);
            JoinCompleted?.Invoke(r);
        }

        public void Leave()
        {
            if (State == NetConnectionState.Disconnected) return;
            _cloud.Schedule(_cloud.Now + Up, () => _cloud.DoLeave(this));
            Reset(JoinFailure.Left);
        }

        public void SetRoomOpen(bool open)
        {
            var room = _room;
            if (room != null && IsMaster) _cloud.Schedule(_cloud.Now + Up, () => room.Open = open);
        }

        public void RequestMasterTakeover()
        {
            if (State != NetConnectionState.InRoom || IsMaster || Dead) return;
            _cloud.Schedule(_cloud.Now + Up, () => _cloud.DoTakeover(this));
        }

        public void HandOverMaster(int toPeer)
        {
            if (!IsMaster || Dead) return;
            _cloud.Schedule(_cloud.Now + Up, () => _cloud.DoHandOver(this, toPeer));
        }

        public void Send(int target, NetChannel channel, byte[] data, int offset, int count)
        {
            if (State != NetConnectionState.InRoom || Dead) return;
            _cloud.Route(this, target, channel, data, offset, count);
        }

        public void Poll()
        {
            if (Dead) { Drain(); return; }
            int n = 0;
            while (n < _inbox.Count && _inbox[n].At <= _cloud.Now) n++;
            if (n == 0) return;
            // take the due ones out first: callbacks may send, which never adds to our own inbox but may re-enter Poll
            var due = _due;
            due.Clear();
            for (int i = 0; i < n; i++) due.Add(_inbox[i]);
            _inbox.RemoveRange(0, n);
            foreach (var d in due) Dispatch(d);
            due.Clear();
        }

        private readonly List<Delivery> _due = new List<Delivery>();

        private void Dispatch(in Delivery d)
        {
            switch (d.Kind)
            {
                case Kind.Message:
                    if (State == NetConnectionState.InRoom)
                        MessageReceived?.Invoke(d.Sender, d.Channel, new ArraySegment<byte>(d.Buf!, 0, d.Len));
                    _cloud.Return(d.Buf!);
                    break;
                case Kind.Join:
                    if (State != NetConnectionState.Connecting) break;
                    if (!d.Join.Ok) { Fail(d.Join); break; }
                    _room = d.Room;
                    Room = d.Join.Code;
                    IsQuickPlayRoom = d.Join.QuickPlay;
                    MasterPeerId = d.Room!.MasterId;
                    _peers.Clear();
                    foreach (var p in d.Peers!) _peers.Add(new NetPeer(p.Id, p.Name, p.Id == Id));
                    SetState(NetConnectionState.InRoom);
                    JoinCompleted?.Invoke(d.Join);
                    break;
                case Kind.PeerJoined:
                    if (State != NetConnectionState.InRoom) break;
                    _peers.Add(d.Peer);
                    PeerJoined?.Invoke(d.Peer);
                    break;
                case Kind.PeerLeft:
                    if (State != NetConnectionState.InRoom) break;
                    for (int i = 0; i < _peers.Count; i++) if (_peers[i].Id == d.Peer.Id) { _peers.RemoveAt(i); break; }
                    PeerLeft?.Invoke(d.Peer);
                    break;
                case Kind.Master:
                    if (State != NetConnectionState.InRoom) break;
                    MasterPeerId = d.Sender;
                    MasterChanged?.Invoke(d.Sender);
                    break;
            }
        }

        /// <summary>The detail of the last failed join (the room's real region for WrongRegion).</summary>
        public string? LastDetail { get; private set; }

        private void Drain()
        {
            foreach (var d in _inbox) if (d.Buf != null) _cloud.Return(d.Buf);
            _inbox.Clear();
        }

        private void Reset(JoinFailure why)
        {
            _room = null;
            Room = default;
            MasterPeerId = -1;
            _peers.Clear();
            Drain();
            _lastReliable.Clear();
            LastFailure = why;
            SetState(NetConnectionState.Disconnected);
        }

        private void SetState(NetConnectionState s)
        {
            if (State == s) return;
            State = s;
            StateChanged?.Invoke(s);
        }

        public void Dispose() => Leave();

        // ---------------------------------------------------------------- from the cloud

        internal void Enqueue(double at, int sender, NetChannel ch, byte[] buf, int len)
        {
            if (ch == NetChannel.Reliable)
            {
                if (_lastReliable.TryGetValue(sender, out var last) && at < last) at = last;   // in order per sender
                _lastReliable[sender] = at;
            }
            Insert(new Delivery { At = at, Kind = Kind.Message, Sender = sender, Channel = ch, Buf = buf, Len = len });
        }

        private double FromCloud()
        {
            double at = _cloud.Now + _cloud.OneWay(Link);
            if (_lastReliable.TryGetValue(0, out var last) && at < last) at = last;
            _lastReliable[0] = at;
            return at;
        }

        internal void DeliverJoin(JoinResult r, LoopbackRoom? room = null, NetPeer[]? peers = null) =>
            Insert(new Delivery { At = FromCloud(), Kind = Kind.Join, Join = r, Room = room, Peers = peers });

        internal void DeliverPeer(NetPeer p, bool joined) =>
            Insert(new Delivery { At = FromCloud(), Kind = joined ? Kind.PeerJoined : Kind.PeerLeft, Peer = p });

        internal void DeliverMasterChanged(int master) =>
            Insert(new Delivery { At = FromCloud(), Kind = Kind.Master, Sender = master });

        private void Insert(Delivery d)
        {
            d.Seq = _seq++;
            int i = _inbox.Count;
            while (i > 0 && _inbox[i - 1].At > d.At) i--;
            _inbox.Insert(i, d);
        }
    }
}
