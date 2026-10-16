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
        /// <summary>Door point on each side (stairs connect different floors; a dog-leg stair's two ends are apart: PosB).</summary>
        public Vec2 PointIn(Room r) => r == B && Def.PosB != null && Def.PosB.Count >= 2
            ? new Vec2(Def.PosB[0], Def.PosB[1], r.Floor) : new Vec2(Def.Pos[0], Def.Pos[1], r.Floor);
        /// <summary>May this kind of walker pass (DoorDef.Walkers; everyone when none are listed)?</summary>
        /// <summary>Route cost of going through, beyond the walk to it on each side: a stair's own length (DoorDef.TravelM),
        /// else 4 m for any stair and nothing for a doorway.</summary>
        public float HopCost => Def.TravelM ?? (Stairs ? 4f : 0f);
        public bool Allows(Walker w) => Def.Walkers == null || Def.Walkers.Count == 0 || Def.Walkers.Contains(Walkers.Name(w));
        public Room Other(Room r) => r == A ? B : A;

        public Door(DoorDef def, int index, Room a, Room b) { Def = def; Index = index; A = a; B = b; }
    }

    /// <summary>Static map geometry as a room graph. Built once per match from a MapDef.</summary>
    public sealed partial class WorldMap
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

        /// <summary>Furniture footprints (data/obstacles/): walkers steer around them inside rooms (RoomNav). The map's
        /// own solids (stair rails, a stair hole) are always there too.</summary>
        public void SetObstacles(ObstacleSetDef set) => BuildNav(set);

        private void BuildNav(ObstacleSetDef? set)
        {
            if (set == null && Def.Solids.Count == 0) { _nav = null; return; }
            _nav = new RoomNav[_rooms.Count];
            for (int i = 0; i < _rooms.Count; i++) _nav[i] = new RoomNav(_rooms[i]);
            foreach (var sd in Def.Solids)
                if (sd.Box.Count >= 4) AddBox(sd.Floor, sd.Box[0], sd.Box[1], sd.Box[2], sd.Box[3]);
            if (set == null) return;
            foreach (var b in set.Boxes)
                if (b.Count >= 5) AddBox((int)Math.Round(b[0]), b[1], b[2], b[3], b[4]);
        }

        private void AddBox(int floor, float x0, float y0, float x1, float y1)
        {
            foreach (var r in _rooms)
                if (r.Floor == floor && x0 < r.X + r.W && x1 > r.X && y0 < r.Y + r.D && y1 > r.Y)
                    _nav![r.Index].Add(x0, y0, x1, y1);
        }

        /// <summary>The nearest point a walker can stand on: the point itself unless it is inside furniture or a solid
        /// (a search corner over the stair hole), else the nearest free spot of the room it is in.</summary>
        public Vec2 Unblock(Vec2 p)
        {
            if (_nav == null) return p;
            foreach (var r in _rooms) if (r.Contains(p) && _nav[r.Index].Blocked(p)) return _nav[r.Index].NearestFreePoint(p);
            return p;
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
            BuildNav(null);
            BuildLinks();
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

        /// <summary>How far from a stair's head a point outside every room (its landing) still counts as the room the
        /// stair opens into.</summary>
        public const float DoorwayReach = 5.2f;

        /// <summary>Nearest room to a point (for points on door thresholds).</summary>
        public Room NearestRoom(Vec2 p)
        {
            var inside = RoomAt(p);
            if (inside != null) return inside;
            // just through a doorway into space no room covers (the stair landing beside the upper ward): the doorway's room
            // on this floor, not whichever room's wall happens to be nearer (that was the office, over the stair hole)
            Room? byDoor = null;
            float doorD = DoorwayReach;
            foreach (var d in _doors)
            {
                if (!d.Stairs) continue;
                var r = d.A.Floor == p.Floor ? d.A : d.B.Floor == p.Floor ? d.B : null;
                if (r == null) continue;
                float dd = Vec2.Distance(p, d.PointIn(r));
                if (dd < doorD) { doorD = dd; byDoor = r; }
            }
            if (byDoor != null) return byDoor;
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

        public List<Vec2>? FindPath(Vec2 from, Vec2 to, Func<Door, bool> passable) => FindPath(from, to, passable, out _);

        /// <summary>
        /// Shortest walking route between two points through doors: waypoints (for each doorway a step in front of it, the
        /// doorway, a step past it) then the goal; null if unreachable. Walkers cross a doorway square to its wall, never
        /// along the wall line (owner 2026-10-16: teammates went from the stair head along the ward wall and, once on the
        /// Matron's office edge, straight through the stair rail into it). A goal inside furniture or a solid is moved to
        /// the nearest free spot.
        /// </summary>
        public List<Vec2>? FindPath(Vec2 from, Vec2 to, Func<Door, bool> passable, out int doorsCrossed)
        {
            doorsCrossed = 0;
            to = Unblock(to);
            // A point inside a room's rectangle is in that room; a point on a shared edge is in every room it touches, so
            // search from all of them and stop at any room containing the goal (the route never flip-flops). Except a
            // doorway's own point: it belongs to that doorway's rooms only (the stair head at the ward wall is not in the
            // stairwell below's neighbour, the lower ward, and is not a way into it through the wall).
            var atDoor = DoorAt(from);
            var starts = atDoor != null ? DoorRooms(atDoor, from.Floor) : RoomsTouching(from);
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
                    float cost = Vec2.Distance(entryPoint[u], exitPt) + door.HopCost;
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
            Door? first = null;
            while (prevDoor[cur.Index] != null)
            {
                var door = prevDoor[cur.Index]!;
                var prev = door.Other(cur);
                if (Approach(door, cur, out var past)) path.Add(past);
                path.Add(door.PointIn(cur));
                path.Add(door.PointIn(prev));
                // line up in front of it, unless already there (between that spot and the doorway: no stepping back)
                bool lined = prevDoor[prev.Index] == null && Vec2.Distance(from, door.PointIn(prev)) <= ApproachM + 0.05f;
                if (!lined && Approach(door, prev, out var before)) path.Add(before);
                doorsCrossed++;
                first = door;
                cur = prev;
            }
            // standing in another doorway (just came up the stair): step off it into the room first
            if (atDoor != null && atDoor != first && Approach(atDoor, cur, out var off)) path.Add(off);
            path.Reverse();
            return path;
        }

        /// <summary>How far in front of a doorway walkers line up to cross it.</summary>
        public const float ApproachM = 0.5f;

        /// <summary>The spot <see cref="ApproachM"/> in from a doorway, square to the wall it is in, inside room
        /// <paramref name="r"/>; false when there is no free floor there (then the doorway point itself serves).</summary>
        public bool Approach(Door d, Room r, out Vec2 at)
        {
            var p = d.PointIn(r);
            float l = Math.Abs(p.X - r.X), rt = Math.Abs(p.X - (r.X + r.W)), b = Math.Abs(p.Y - r.Y), t = Math.Abs(p.Y - (r.Y + r.D));
            float m = Math.Min(Math.Min(l, rt), Math.Min(b, t));
            at = m == l ? new Vec2(p.X + ApproachM, p.Y, p.Floor) : m == rt ? new Vec2(p.X - ApproachM, p.Y, p.Floor)
               : m == b ? new Vec2(p.X, p.Y + ApproachM, p.Floor) : new Vec2(p.X, p.Y - ApproachM, p.Floor);
            return m < 0.05f && r.Contains(at) && !Blocked(at);
        }

        /// <summary>The doorway whose point this is (on that floor), if any.</summary>
        public Door? DoorAt(Vec2 p)
        {
            foreach (var d in _doors)
            {
                if (d.A.Floor != p.Floor && d.B.Floor != p.Floor) continue;
                var at = d.PointIn(d.A.Floor == p.Floor ? d.A : d.B);
                float dx = p.X - at.X, dy = p.Y - at.Y;
                if (dx * dx + dy * dy < 0.0025f) return d;
                if (d.Def.PosB == null || d.A.Floor != d.B.Floor || d.B.Floor != p.Floor) continue;
                at = d.PointIn(d.B);
                dx = p.X - at.X; dy = p.Y - at.Y;
                if (dx * dx + dy * dy < 0.0025f) return d;
            }
            return null;
        }

        private static List<Room> DoorRooms(Door d, int floor)
        {
            var list = new List<Room>(2);
            if (d.A.Floor == floor) list.Add(d.A);
            if (d.B.Floor == floor) list.Add(d.B);
            return list;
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
            var path = FindPath(from, to, passable, out doorsCrossed);
            if (path == null) return float.MaxValue;
            float len = 0;
            var p = from;
            foreach (var w in path) { len += Vec2.Distance(p, w); p = w; }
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
