#nullable enable
using System;
using System.Collections.Generic;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;

namespace HollowLaws.Net.Loopback
{
    /// <summary>
    /// A scripted Warden for a fake phone: walks real paths on its replica (doors respected) to the lair, then around
    /// it, like a player looking for trouble. It only produces input; the master's match decides what happens.
    /// </summary>
    public sealed class FakeWarden
    {
        public Vec2 Pos;
        public bool Placed;
        public float Speed = 1.6f;
        private List<Vec2>? _path;
        private int _repathTick = -1;
        private int _leg;

        public PlayerInput Next(Match replica, string playerId, float dt)
        {
            var me = replica.PlayerById(playerId);
            if (me == null) return default;
            if (!Placed) { Pos = me.Pos; Placed = true; }
            if (replica.Tick >= _repathTick)
            {
                _repathTick = replica.Tick + SimTime.Seconds(2);
                var rooms = replica.Map.Rooms;
                // first the lair (to meet her), then a slow round of the rooms next to it
                var goalRoom = _leg == 0 && replica.LairRoomId.Length > 0 ? replica.Map.Room(replica.LairRoomId) : rooms[(_leg * 3 + me.Index) % rooms.Count];
                if (Vec2.Distance(Pos, goalRoom.Center) < 1.5f) _leg++;
                _path = replica.Map.FindPath(Pos, goalRoom.Center, replica.World.DoorOpenForPlayers);
            }
            float step = Speed * dt;
            while (_path != null && _path.Count > 0 && step > 0)
            {
                var w = _path[0];
                if (w.Floor != Pos.Floor) { Pos = w; _path.RemoveAt(0); continue; }
                float d = Vec2.Distance(Pos, w);
                if (d <= step) { Pos = w; _path.RemoveAt(0); step -= d; continue; }
                var dir = (w - Pos).Normalized();
                Pos = new Vec2(Pos.X + dir.X * step, Pos.Y + dir.Y * step, Pos.Floor);
                step = 0;
            }
            float facing = _path != null && _path.Count > 0 ? Vec2.Heading(Pos, _path[0]) : me.Facing;
            return new PlayerInput { Pos = Pos, Facing = facing, VoiceLevel = (replica.Tick / 60 + me.Index) % 7 == 0 ? 0.4f : 0f };
        }

        /// <summary>The master moved us (clamp, stagger, hiding, waking at the entry): take it.</summary>
        public void Correct(Vec2 delta)
        {
            Pos = new Vec2(Pos.X + delta.X, Pos.Y + delta.Y, delta.Floor);
            _path = null;
            _repathTick = -1;
        }
    }

    /// <summary>One fake phone: a session, a driver and a scripted Warden (or a real player's input from outside).</summary>
    public sealed class FakePhone
    {
        public readonly LoopbackNetSession Session;
        public readonly NetMatchDriver Driver;
        public readonly FakeWarden Warden = new FakeWarden();
        /// <summary>False: the outside feeds input (the person on the dev phone).</summary>
        public bool Scripted = true;
        public bool AutoReady = true;
        /// <summary>A scripted host: starts the match once at least two are in and everyone is ready.</summary>
        public bool AutoStart;

        public FakePhone(LoopbackNetSession session, NetMatchDriver driver)
        {
            Session = session;
            Driver = driver;
            driver.MatchStarted += () => Warden.Placed = false;
        }

        /// <summary>Tests: the app is frozen (a phone call): it neither polls nor sends, but the cloud still counts it in.</summary>
        public bool Frozen;

        public void Update(float dt)
        {
            if (Session.IsDead || Frozen) return;
            var m = Driver.Match;
            if (Scripted && Driver.Phase == NetPhase.Playing && m != null && Driver.LocalPlayerId != null)
            {
                Driver.SubmitLocalInput(Warden.Next(m, Driver.LocalPlayerId, dt));
            }
            Driver.Update(dt);
            if (Scripted && Driver.TakeCorrection(out var delta)) Warden.Correct(delta);
            if (AutoReady && Driver.Phase == NetPhase.Lobby && !Driver.LocalReady && !Session.IsMaster) Driver.SetReady(true);
            if (AutoStart && Session.IsMaster && Driver.Phase == NetPhase.Lobby && Driver.Lobby.Count >= 2 && Driver.AllReady) Driver.StartMatch();
        }
    }

    /// <summary>
    /// The loopback world for tests and the dev -loopback mode: a cloud, phones on it, and rooms that make each join
    /// failure easy to trigger by hand (a full one, a closed one, one from another build, one in another region).
    /// </summary>
    public sealed class LoopbackRig
    {
        public readonly LoopbackCloud Cloud;
        public readonly Content Content;
        public readonly string BuildKey;
        public readonly List<FakePhone> Phones = new List<FakePhone>();
        public MatchOptions BaseOptions = new MatchOptions();
        private int _names;
        private ulong _seed;

        public LoopbackRig(Content content, string buildKey, ulong seed = 1)
        {
            Cloud = new LoopbackCloud(seed);
            Content = content;
            BuildKey = buildKey;
            _seed = seed;
        }

        /// <summary>A phone on the cloud. Token defaults to its name (stable, so it can reconnect to its seat).</summary>
        public FakePhone AddPhone(string? name = null, LinkProfile? link = null, string? token = null, bool scripted = true, WardenLook look = default)
        {
            name ??= "Warden " + (char)('A' + _names++);
            var session = Cloud.Connect(name, link);
            var settings = new NetMatchSettings
            {
                Who = new NetJoinRequest { PlayerName = name, PlayerToken = token ?? "token-" + name, BuildKey = BuildKey, Look = look },
                BaseOptions = BaseOptions,
                NewSeed = () => _seed,
            };
            var phone = new FakePhone(session, new NetMatchDriver(session, Content, settings)) { Scripted = scripted };
            Phones.Add(phone);
            return phone;
        }

        /// <summary>Rooms for trying each failure by hand; returns (label, code) pairs to show on the join screen.</summary>
        public List<(string label, RoomCode code)> AddFailureRooms()
        {
            var list = new List<(string, RoomCode)>();
            list.Add(("full", Cloud.AddRoom("eu", BuildKey, ghosts: 5).Code));
            list.Add(("closed", Cloud.AddRoom("eu", BuildKey, open: false).Code));
            list.Add(("other build", Cloud.AddRoom("eu", BuildKey + "-old").Code));
            var far = Cloud.AddRoom("us", BuildKey);
            list.Add(("wrong region (try it with EU-)", far.Code));
            return list;
        }

        /// <summary>Advance the virtual cloud and every phone by real seconds.</summary>
        public void Update(float dt)
        {
            Cloud.Advance(dt);
            foreach (var p in Phones) p.Update(dt);
        }

        /// <summary>Run for this many seconds in fixed frames (tests).</summary>
        public void Run(float seconds, float frame = 1f / 60f, Func<bool>? until = null)
        {
            for (float t = 0; t < seconds; t += frame)
            {
                Update(frame);
                if (until != null && until()) return;
            }
        }

        /// <summary>The phone running the match (skipping <paramref name="except"/>, e.g. a frozen old master).</summary>
        public FakePhone? Master(FakePhone? except = null)
        {
            foreach (var p in Phones) if (p != except && !p.Session.IsDead && !p.Frozen && p.Driver.Acting) return p;
            return null;
        }
    }
}
