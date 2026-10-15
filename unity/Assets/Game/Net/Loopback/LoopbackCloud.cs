#nullable enable
using System;
using System.Collections.Generic;
using HollowLaws.Sim.Core;

namespace HollowLaws.Net.Loopback
{
    /// <summary>One phone's link to the cloud: one-way latency, jitter and packet loss.</summary>
    public sealed class LinkProfile
    {
        public float LatencyMs = 20f;
        public float JitterMs;
        /// <summary>0..1 chance a packet is lost (unreliable: dropped; reliable: resent one round trip later).</summary>
        public float Loss;
        /// <summary>No connection at all (joins fail with Network).</summary>
        public bool Offline;

        public LinkProfile() { }
        public LinkProfile(float latencyMs, float jitterMs = 0f, float loss = 0f) { LatencyMs = latencyMs; JitterMs = jitterMs; Loss = loss; }
    }

    /// <summary>A room in the loopback cloud.</summary>
    public sealed class LoopbackRoom
    {
        public RoomCode Code;
        public string Region = "";
        public string BuildKey = "";
        public bool QuickPlay;
        public bool Open = true;
        public int MaxPlayers = HollowLaws.Net.QuickPlay.MaxPlayers;
        /// <summary>Seats taken by nobody (dev and test rooms that look full).</summary>
        public int Ghosts;
        public int MasterId = -1;
        /// <summary>When the master last sent anything (the cloud's view of whether it is alive).</summary>
        public double MasterActiveAt;
        internal readonly List<LoopbackNetSession> Members = new List<LoopbackNetSession>();
        public int Count => Members.Count + Ghosts;
    }

    /// <summary>
    /// An in-process stand-in for Photon Cloud: rooms per region with a build key, master assignment, latency, jitter and
    /// loss per link, and silent app kills that the cloud only notices after <see cref="DisconnectTimeoutS"/>. Time is
    /// virtual: whoever owns the cloud calls <see cref="Advance"/> (tests: fixed steps; the dev rig: frame time).
    /// Randomness is seeded (CLAUDE.md: no unseeded RNG).
    /// </summary>
    public sealed class LoopbackCloud
    {
        public double Now { get; private set; }
        /// <summary>How long a silent peer stays in its room before the cloud drops it (Photon's default is ~10 s).</summary>
        public float DisconnectTimeoutS = 10f;
        public bool Offline;
        /// <summary>Fusion 2.1's rule: a reassign request is refused unless the master has been silent this long.</summary>
        public float ReassignThresholdS = 2f;
        public readonly List<RegionPing> RegionPings = new List<RegionPing> { new RegionPing("eu", 30), new RegionPing("us", 110), new RegionPing("asia", 220) };
        public readonly List<LoopbackRoom> Rooms = new List<LoopbackRoom>();

        internal readonly Rng Rng;
        private readonly List<LoopbackNetSession> _sessions = new List<LoopbackNetSession>();
        private readonly List<(double at, long seq, Action act)> _actions = new List<(double, long, Action)>();
        private long _seq;
        private int _nextPeerId = 1;
        private readonly Stack<byte[]> _pool = new Stack<byte[]>();

        public LoopbackCloud(ulong seed = 1) { Rng = new Rng(seed, 77); }

        /// <summary>A new phone with its own link. It joins nothing until asked.</summary>
        public LoopbackNetSession Connect(string name, LinkProfile? link = null)
        {
            var s = new LoopbackNetSession(this, _nextPeerId++, name, link ?? new LinkProfile());
            _sessions.Add(s);
            return s;
        }

        /// <summary>Move virtual time on: runs cloud actions and drops peers that went silent too long ago.</summary>
        public void Advance(float seconds)
        {
            Now += seconds;
            while (_actions.Count > 0 && _actions[0].at <= Now)
            {
                var a = _actions[0];
                _actions.RemoveAt(0);
                a.act();
            }
            foreach (var room in Rooms)
                for (int i = room.Members.Count - 1; i >= 0; i--)
                {
                    var m = room.Members[i];
                    if (m.Dead && Now - m.DeadAt >= DisconnectTimeoutS) RemoveMember(room, m);
                }
        }

        /// <summary>The app was killed or suspended: it says nothing and hears nothing; the cloud notices only after the timeout.</summary>
        public void Kill(LoopbackNetSession s)
        {
            if (s.Dead) return;
            s.Dead = true;
            s.DeadAt = Now;
        }

        /// <summary>A room with no real players (dev rig and failure tests): ghosts fill seats.</summary>
        public LoopbackRoom AddRoom(string region, string buildKey, bool quickPlay = false, bool open = true, int ghosts = 1, string? key = null)
        {
            var code = key != null ? new RoomCode(NetRegions.ToPrefix(region)!, key) : NewCode(region);
            var room = new LoopbackRoom { Code = code, Region = region, BuildKey = buildKey, QuickPlay = quickPlay, Open = open, Ghosts = ghosts };
            Rooms.Add(room);
            return room;
        }

        public LoopbackRoom? FindRoom(RoomCode code)
        {
            foreach (var r in Rooms) if (r.Code.Equals(code)) return r;
            return null;
        }

        internal RoomCode NewCode(string region)
        {
            while (true)
            {
                var c = RoomCode.Generate(region, () => Rng.NextUInt());
                bool taken = false;
                foreach (var r in Rooms) if (r.Region == region && r.Code.Key == c.Key) taken = true;
                if (!taken) return c;
            }
        }

        internal void Schedule(double at, Action act)
        {
            var item = (at, _seq++, act);
            int i = _actions.Count;
            while (i > 0 && _actions[i - 1].at > at) i--;
            _actions.Insert(i, item);
        }

        internal float OneWay(LinkProfile link) => link.LatencyMs / 1000f + (link.JitterMs > 0 ? Rng.Range(0f, link.JitterMs) / 1000f : 0f);

        internal byte[] Rent(int size)
        {
            if (size <= 4096 && _pool.Count > 0) return _pool.Pop();
            return new byte[Math.Max(size, 4096)];
        }

        internal void Return(byte[] buf)
        {
            if (buf.Length == 4096 && _pool.Count < 512) _pool.Push(buf);
        }

        // ---------------------------------------------------------------- room membership (run as cloud actions)

        internal void DoCreate(LoopbackNetSession s, string region, bool quickPlay, NetJoinRequest who)
        {
            if (Offline || s.Link.Offline || s.Dead) { s.DeliverJoin(Fail(JoinFailure.Network)); return; }
            if (!HasRegion(region)) { s.DeliverJoin(Fail(JoinFailure.WrongRegion)); return; }
            var room = new LoopbackRoom { Code = NewCode(region), Region = region, BuildKey = who.BuildKey, QuickPlay = quickPlay };
            Rooms.Add(room);
            AddMember(room, s, created: true);
        }

        internal void DoJoin(LoopbackNetSession s, RoomCode code, NetJoinRequest who)
        {
            if (Offline || s.Link.Offline || s.Dead) { s.DeliverJoin(Fail(JoinFailure.Network)); return; }
            string region = code.PhotonRegion;
            if (!HasRegion(region)) { s.DeliverJoin(Fail(JoinFailure.WrongRegion)); return; }
            LoopbackRoom? room = null;
            string? elsewhere = null;
            foreach (var r in Rooms)
            {
                if (r.Code.Key != code.Key) continue;
                if (r.Region == region) room = r; else elsewhere = r.Region;
            }
            if (room == null)
            {
                s.DeliverJoin(elsewhere != null ? Fail(JoinFailure.WrongRegion, elsewhere) : Fail(JoinFailure.NotFound));
                return;
            }
            if (room.BuildKey != who.BuildKey) { s.DeliverJoin(Fail(JoinFailure.WrongVersion)); return; }
            if (!room.Open) { s.DeliverJoin(Fail(JoinFailure.Closed)); return; }
            if (room.Count >= room.MaxPlayers) { s.DeliverJoin(Fail(JoinFailure.Full)); return; }
            AddMember(room, s, created: false);
        }

        internal void DoQuickPlay(LoopbackNetSession s, NetJoinRequest who)
        {
            if (Offline || s.Link.Offline || s.Dead) { s.DeliverJoin(Fail(JoinFailure.Network)); return; }
            var region = QuickPlay.BestRegion(RegionPings);
            if (region == null) { s.DeliverJoin(Fail(JoinFailure.Network)); return; }
            var listings = new List<RoomListing>();
            foreach (var r in Rooms)
                listings.Add(new RoomListing { Key = r.Code.Key, Region = r.Region, BuildKey = r.BuildKey, QuickPlay = r.QuickPlay, Open = r.Open, Players = r.Count, MaxPlayers = r.MaxPlayers });
            int pick = QuickPlay.PickRoom(listings, who.BuildKey, region);
            if (pick >= 0) { AddMember(Rooms[pick], s, created: false); return; }
            var room = new LoopbackRoom { Code = NewCode(region), Region = region, BuildKey = who.BuildKey, QuickPlay = true };
            Rooms.Add(room);
            AddMember(room, s, created: true);
        }

        internal void DoLeave(LoopbackNetSession s)
        {
            var room = RoomOf(s);
            if (room != null) RemoveMember(room, s);
        }

        internal void DoTakeover(LoopbackNetSession s)
        {
            var room = RoomOf(s);
            if (room == null || s.Dead || room.MasterId == s.Id) return;
            if (Now - room.MasterActiveAt < ReassignThresholdS) return;   // the master is fine: no false takeover
            room.MasterId = s.Id;
            room.MasterActiveAt = Now;
            foreach (var m in room.Members) m.DeliverMasterChanged(s.Id);
        }

        internal void DoHandOver(LoopbackNetSession s, int toPeer)
        {
            var room = RoomOf(s);
            if (room == null || room.MasterId != s.Id) return;
            int next = -1;
            foreach (var m in room.Members)
                if (m != s && !m.Dead && (toPeer < 0 ? next < 0 || m.Id < next : m.Id == toPeer)) next = m.Id;
            if (next < 0) return;
            room.MasterId = next;
            room.MasterActiveAt = Now;
            foreach (var m in room.Members) m.DeliverMasterChanged(next);
        }

        internal LoopbackRoom? RoomOf(LoopbackNetSession s)
        {
            foreach (var r in Rooms) if (r.Members.Contains(s)) return r;
            return null;
        }

        private bool HasRegion(string region)
        {
            foreach (var p in RegionPings) if (p.Region == region) return true;
            return false;
        }

        private static JoinResult Fail(JoinFailure f, string? detail = null) => new JoinResult { Failure = f, Detail = detail };

        private void AddMember(LoopbackRoom room, LoopbackNetSession s, bool created)
        {
            room.Members.Add(s);
            if (room.MasterId < 0 || created) { room.MasterId = s.Id; room.MasterActiveAt = Now; }
            var peers = new NetPeer[room.Members.Count];
            for (int i = 0; i < peers.Length; i++) peers[i] = new NetPeer(room.Members[i].Id, room.Members[i].Name, false);
            s.DeliverJoin(new JoinResult { Code = room.Code, Created = created, QuickPlay = room.QuickPlay }, room, peers);
            foreach (var m in room.Members)
                if (m != s) m.DeliverPeer(new NetPeer(s.Id, s.Name, false), joined: true);
        }

        private void RemoveMember(LoopbackRoom room, LoopbackNetSession s)
        {
            if (!room.Members.Remove(s)) return;
            foreach (var m in room.Members) m.DeliverPeer(new NetPeer(s.Id, s.Name, false), joined: false);
            if (room.MasterId == s.Id)
            {
                room.MasterId = -1;
                foreach (var m in room.Members) if (room.MasterId < 0 || m.Id < room.MasterId) room.MasterId = m.Id;
                room.MasterActiveAt = Now;
                if (room.MasterId >= 0) foreach (var m in room.Members) m.DeliverMasterChanged(room.MasterId);
            }
            if (room.Members.Count == 0 && room.Ghosts == 0) Rooms.Remove(room);
        }

        // ---------------------------------------------------------------- messages

        internal void Route(LoopbackNetSession from, int target, NetChannel ch, byte[] data, int offset, int count)
        {
            if (from.Dead) return;
            var room = RoomOf(from);
            if (room == null) return;
            if (from.Id == room.MasterId) room.MasterActiveAt = Now;
            if (target == NetTarget.Master) target = room.MasterId;
            foreach (var to in room.Members)
            {
                if (to == from || to.Dead) continue;
                if (target >= 0 && to.Id != target) continue;
                double at = Now + OneWay(from.Link) + OneWay(to.Link);
                if (ch == NetChannel.Unreliable)
                {
                    float keep = (1f - from.Link.Loss) * (1f - to.Link.Loss);
                    if (Rng.NextFloat() >= keep) continue;
                }
                else
                {
                    // a lost reliable packet is resent after a round trip until it gets through
                    float loss = 1f - (1f - from.Link.Loss) * (1f - to.Link.Loss);
                    for (int tries = 0; tries < 20 && Rng.NextFloat() < loss; tries++) at += 2 * (from.Link.LatencyMs + to.Link.LatencyMs) / 1000f;
                }
                var buf = Rent(count);
                Buffer.BlockCopy(data, offset, buf, 0, count);
                to.Enqueue(at, from.Id, ch, buf, count);
            }
        }
    }
}
