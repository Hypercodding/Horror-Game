using System;
using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;

namespace HollowLaws.Sim.World
{
    public sealed class Room
    {
        public RoomDef Def { get; }
        public int Index { get; }
        public string Id => Def.Id;
        public int Floor => Def.Floor;
        public float X => Def.Rect[0];
        public float Y => Def.Rect[1];
        public float W => Def.Rect[2];
        public float D => Def.Rect[3];
        public Vec2 Center => new Vec2(X + W / 2, Y + D / 2, Floor);
        public List<Door> Doors { get; } = new List<Door>();
        public int Feature(string name) => Def.Features != null && Def.Features.TryGetValue(name, out var n) ? n : 0;

        public Room(RoomDef def, int index) { Def = def; Index = index; }

        public bool Contains(Vec2 p) =>
            p.Floor == Floor && p.X >= X - 0.01f && p.X <= X + W + 0.01f && p.Y >= Y - 0.01f && p.Y <= Y + D + 0.01f;

        public Vec2 Clamp(Vec2 p) =>
            new Vec2(Math.Max(X + 0.3f, Math.Min(X + W - 0.3f, p.X)), Math.Max(Y + 0.3f, Math.Min(Y + D - 0.3f, p.Y)), Floor);
    }

    public sealed class Door
    {
        public DoorDef Def { get; }
        public int Index { get; }
        public string Id => Def.Id;
        public Room A { get; }
        public Room B { get; }
        public bool Backstage => Def.Kind == "backstage";
        public bool Stairs => Def.Kind == "stairs";
        /// <summary>Door point on each side (stairs connect different floors).</summary>
        public Vec2 PointIn(Room r) => new Vec2(Def.Pos[0], Def.Pos[1], r.Floor);
        public Room Other(Room r) => r == A ? B : A;

        public Door(DoorDef def, int index, Room a, Room b) { Def = def; Index = index; A = a; B = b; }
    }

    /// <summary>Static map geometry as a room graph. Built once per match from a MapDef.</summary>
    public sealed class WorldMap
    {
        public MapDef Def { get; }
        public IReadOnlyList<Room> Rooms => _rooms;
        public IReadOnlyList<Door> Doors => _doors;
        public Room Entry { get; }
        public Room Hub { get; }
        public Room Escape { get; }

        private readonly List<Room> _rooms = new List<Room>();
        private readonly List<Door> _doors = new List<Door>();
        private readonly Dictionary<string, Room> _roomById = new Dictionary<string, Room>();
        private readonly Dictionary<string, Door> _doorById = new Dictionary<string, Door>();
        private RoomNav[]? _nav;

        /// <summary>Furniture footprints (data/obstacles/): walkers steer around them inside rooms (RoomNav).</summary>
        public void SetObstacles(ObstacleSetDef set)
        {
            _nav = new RoomNav[_rooms.Count];
            for (int i = 0; i < _rooms.Count; i++) _nav[i] = new RoomNav(_rooms[i]);
            foreach (var b in set.Boxes)
            {
                if (b.Count < 5) continue;
                int floor = (int)Math.Round(b[0]);
                foreach (var r in _rooms)
                    if (r.Floor == floor && b[1] < r.X + r.W && b[3] > r.X && b[2] < r.Y + r.D && b[4] > r.Y)
                        _nav[r.Index].Add(b[1], b[2], b[3], b[4]);
            }
        }

        /// <summary>
        /// Where a walker at <paramref name="from"/> should head to reach <paramref name="to"/> (the next waypoint of a
        /// FindPath route) without walking through furniture. Same point when nothing is in the way or no room holds both.
        /// </summary>
        public bool Blocked(Vec2 p)
        {
            if (_nav == null) return false;
            foreach (var r in _rooms) if (r.Contains(p) && _nav[r.Index].Blocked(p)) return true;
            return false;
        }

        public Vec2 Steer(Vec2 from, Vec2 to)
        {
            if (_nav == null || from.Floor != to.Floor) return to;
            foreach (var r in _rooms)
                if (r.Contains(from) && r.Contains(to) && _nav[r.Index].HasObstacles) return _nav[r.Index].Steer(from, to);
            return to;
        }

        public WorldMap(MapDef def)
        {
            Def = def;
            foreach (var r in def.Rooms)
            {
                var room = new Room(r, _rooms.Count);
                _rooms.Add(room);
                _roomById[r.Id] = room;
            }
            foreach (var d in def.Doors)
            {
                var door = new Door(d, _doors.Count, _roomById[d.A], _roomById[d.B]);
                _doors.Add(door);
                _doorById[d.Id] = door;
                door.A.Doors.Add(door);
                door.B.Doors.Add(door);
            }
            Entry = _roomById[def.EntryRoom];
            Hub = _roomById[def.HubRoom];
            Escape = _roomById[def.EscapeRoom];
        }

        public Room Room(string id) => _roomById.TryGetValue(id, out var r) ? r : throw new KeyNotFoundException("room " + id);
        public Door Door(string id) => _doorById.TryGetValue(id, out var d) ? d : throw new KeyNotFoundException("door " + id);
        public bool TryRoom(string id, out Room r) => _roomById.TryGetValue(id, out r!);

        public Room? RoomAt(Vec2 p)
        {
            foreach (var r in _rooms) if (r.Contains(p)) return r;
            return null;
        }

        /// <summary>Nearest room to a point (for points on door thresholds).</summary>
        public Room NearestRoom(Vec2 p)
        {
            var inside = RoomAt(p);
            if (inside != null) return inside;
            Room best = _rooms[0];
            float bestD = float.MaxValue;
            foreach (var r in _rooms)
            {
                if (r.Floor != p.Floor) continue;
                float d = Vec2.Distance(r.Clamp(p), p);
                if (d < bestD) { bestD = d; best = r; }
            }
            return best;
        }

        /// <summary>
        /// Shortest walking route between two points through doors.
        /// Returns waypoints (door points then the goal) or null if unreachable.
        /// </summary>
        private bool[]? _seen;
        private int[]? _queue;

        /// <summary>
        /// How many rooms can be walked to from <paramref name="from"/> through doors that pass the test (stairs count as
        /// doors). Allocation-free after the first call. Used to keep every room connected when the world changes.
        /// </summary>
        public int ReachableRooms(Room from, Func<Door, bool> passable)
        {
            if (_seen == null || _seen.Length != _rooms.Count) { _seen = new bool[_rooms.Count]; _queue = new int[_rooms.Count]; }
            Array.Clear(_seen, 0, _seen.Length);
            int head = 0, tail = 0, count = 1;
            _seen[from.Index] = true;
            _queue![tail++] = from.Index;
            while (head < tail)
            {
                var r = _rooms[_queue[head++]];
                foreach (var d in r.Doors)
                {
                    if (!passable(d)) continue;
                    var o = d.Other(r);
                    if (_seen[o.Index]) continue;
                    _seen[o.Index] = true;
                    _queue[tail++] = o.Index;
                    count++;
                }
            }
            return count;
        }

        public List<Vec2>? FindPath(Vec2 from, Vec2 to, Func<Door, bool> passable)
        {
            // Points on a wall edge or doorway belong to every room they touch; search from all of
            // them and stop at any room containing the goal, so the route never flip-flops.
            var starts = RoomsTouching(from);
            var goals = RoomsTouching(to);
            foreach (var g in goals) if (starts.Contains(g)) return new List<Vec2> { to };

            int n = _rooms.Count;
            var dist = Enumerable.Repeat(float.MaxValue, n).ToArray();
            var prevDoor = new Door?[n];
            var entryPoint = new Vec2[n];
            var done = new bool[n];
            foreach (var s0 in starts) { dist[s0.Index] = 0; entryPoint[s0.Index] = from; }
            Room? reached = null;
            for (int iter = 0; iter < n; iter++)
            {
                int u = -1;
                float best = float.MaxValue;
                for (int i = 0; i < n; i++) if (!done[i] && dist[i] < best) { best = dist[i]; u = i; }
                if (u < 0) break;
                done[u] = true;
                var ru = _rooms[u];
                if (goals.Contains(ru)) { reached = ru; break; }
                foreach (var door in ru.Doors)
                {
                    if (!passable(door)) continue;
                    var rv = door.Other(ru);
                    var exitPt = door.PointIn(ru);
                    float cost = Vec2.Distance(entryPoint[u], exitPt) + (door.Stairs ? 4f : 0f);
                    if (dist[u] + cost < dist[rv.Index])
                    {
                        dist[rv.Index] = dist[u] + cost;
                        prevDoor[rv.Index] = door;
                        entryPoint[rv.Index] = door.PointIn(rv);
                    }
                }
            }
            if (reached == null) return null;

            var path = new List<Vec2> { to };
            var cur = reached;
            while (prevDoor[cur.Index] != null)
            {
                var door = prevDoor[cur.Index]!;
                var prev = door.Other(cur);
                path.Add(door.PointIn(cur));
                path.Add(door.PointIn(prev));
                cur = prev;
            }
            path.Reverse();
            return path;
        }

        /// <summary>All rooms whose rectangle contains the point (edges count); the nearest room if none.</summary>
        public List<Room> RoomsTouching(Vec2 p)
        {
            var list = new List<Room>(2);
            foreach (var r in _rooms) if (r.Contains(p)) list.Add(r);
            if (list.Count == 0) list.Add(NearestRoom(p));
            return list;
        }

        public float PathLength(Vec2 from, Vec2 to, Func<Door, bool> passable, out int doorsCrossed)
        {
            doorsCrossed = 0;
            var path = FindPath(from, to, passable);
            if (path == null) return float.MaxValue;
            float len = 0;
            var p = from;
            foreach (var w in path) { len += Vec2.Distance(p, w); p = w; }
            doorsCrossed = Math.Max(0, (path.Count - 1) / 2);
            return len;
        }

        /// <summary>
        /// Approximate line of sight: same room, or adjacent rooms on the same floor
        /// joined by a non-backstage door that the sight line passes through.
        /// </summary>
        public bool LineOfSight(Vec2 a, Vec2 b, Func<Door, bool> doorOpen)
        {
            if (a.Floor != b.Floor) return false;
            var ra = NearestRoom(a);
            var rb = NearestRoom(b);
            if (ra == rb) return true;
            foreach (var door in ra.Doors)
            {
                if (door.Backstage || door.Stairs || door.Other(ra) != rb || !doorOpen(door)) continue;
                var dp = door.PointIn(ra);
                if (DistanceToSegment(dp, a, b) <= 1.25f) return true;
            }
            return false;
        }

        public static float DistanceToSegment(Vec2 p, Vec2 a, Vec2 b)
        {
            float vx = b.X - a.X, vy = b.Y - a.Y;
            float len2 = vx * vx + vy * vy;
            float t = len2 < 1e-6f ? 0 : Math.Max(0, Math.Min(1, ((p.X - a.X) * vx + (p.Y - a.Y) * vy) / len2));
            float cx = a.X + t * vx, cy = a.Y + t * vy;
            float dx = p.X - cx, dy = p.Y - cy;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
