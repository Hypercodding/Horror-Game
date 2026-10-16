using System;
using System.Collections.Generic;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;

namespace HollowLaws.Sim.World
{
    /// <summary>An opening of a vertical link on a room's wall (a lift stop, a hatch, a shaft end).</summary>
    public sealed class LinkNode
    {
        public LinkNodeDef Def { get; }
        public MapLink Link { get; }
        public Room Room { get; }
        public string Id => Def.Id;
        public Vec2 Pos => new Vec2(Def.Pos[0], Def.Pos[1], Room.Floor);
        /// <summary>Index among the link's stops (nodes with a landing gate), bottom to top; -1 for other nodes.</summary>
        public int StopIndex { get; internal set; } = -1;
        public bool Allows(Walker w) => Def.Walkers == null || Def.Walkers.Count == 0 || Def.Walkers.Contains(Walkers.Name(w));

        public LinkNode(LinkNodeDef def, MapLink link, Room room) { Def = def; Link = link; Room = room; }
    }

    /// <summary>One way through a link, from one node to another (a pair of nodes gives two edges unless one-way).</summary>
    public sealed class LinkEdge
    {
        public MapLink Link { get; }
        public LinkNode From { get; }
        public LinkNode To { get; }
        /// <summary>Route cost in metres: the distance between the openings (floors 4 m apart, as Vec2 weighs them) plus a
        /// fixed price for using the link at all (getting in and out; waiting for a lift).</summary>
        public float Cost { get; }
        public bool Allows(Walker w) => From.Allows(w) && To.Allows(w);

        public LinkEdge(MapLink link, LinkNode from, LinkNode to)
        {
            Link = link; From = from; To = to;
            Cost = Vec2.Distance(from.Pos, to.Pos) + (link.Kind == "lift" ? 6f : 2f);
        }
    }

    /// <summary>A vertical link (data/maps: links): a lift, a dumbwaiter, a chute, a wall cavity.</summary>
    public sealed class MapLink
    {
        public LinkDef Def { get; }
        public int Index { get; }
        public string Id => Def.Id;
        public string Kind => Def.Kind;
        public List<LinkNode> Nodes { get; } = new List<LinkNode>();
        /// <summary>Lift stops (nodes with a landing gate) bottom to top; empty for other links.</summary>
        public List<LinkNode> Stops { get; } = new List<LinkNode>();
        public List<LinkEdge> Edges { get; } = new List<LinkEdge>();

        public MapLink(LinkDef def, int index) { Def = def; Index = index; }
    }

    public sealed partial class WorldMap
    {
        private readonly List<MapLink> _links = new List<MapLink>();
        private readonly Dictionary<string, LinkNode> _nodeById = new Dictionary<string, LinkNode>();
        private List<LinkEdge>[] _edgesFrom = Array.Empty<List<LinkEdge>>();

        public IReadOnlyList<MapLink> Links => _links;
        public LinkNode Node(string id) => _nodeById.TryGetValue(id, out var n) ? n : throw new KeyNotFoundException("link node " + id);
        public MapLink Link(string id) => _links.Find(l => l.Id == id) ?? throw new KeyNotFoundException("link " + id);
        /// <summary>The link edges leaving a room.</summary>
        public IReadOnlyList<LinkEdge> LinkEdgesFrom(Room r) => _edgesFrom[r.Index];

        /// <summary>Edges between every two nodes that open (painted-shut hatches are passed by), both ways unless the link
        /// is one-way; data order, so routes are the same on every machine.</summary>
        private void BuildLinks()
        {
            _edgesFrom = new List<LinkEdge>[_rooms.Count];
            for (int i = 0; i < _edgesFrom.Length; i++) _edgesFrom[i] = new List<LinkEdge>();
            foreach (var ld in Def.Links)
            {
                var link = new MapLink(ld, _links.Count);
                _links.Add(link);
                foreach (var nd in ld.Nodes)
                {
                    var node = new LinkNode(nd, link, _roomById[nd.Room]);
                    link.Nodes.Add(node);
                    _nodeById[nd.Id] = node;
                    if (nd.Gate != null) { node.StopIndex = link.Stops.Count; link.Stops.Add(node); }
                }
                foreach (var a in link.Nodes)
                    foreach (var b in link.Nodes)
                    {
                        if (a == b || !a.Def.Openable || !b.Def.Openable || a.Room == b.Room) continue;
                        if (ld.OneWay == "down" && b.Room.Floor >= a.Room.Floor) continue;
                        if (ld.OneWay == "up" && b.Room.Floor <= a.Room.Floor) continue;
                        var e = new LinkEdge(link, a, b);
                        link.Edges.Add(e);
                        _edgesFrom[a.Room.Index].Add(e);
                    }
            }
        }

        /// <summary>
        /// The shortest way for this kind of walker from one point to another through the doors it may pass and the
        /// link edges it may use: waypoints like <see cref="FindPath(Vec2, Vec2, Func{Door, bool}, out int)"/> (a step in
        /// front of each doorway, the doorway, a step past it), and for a link its two openings; null if unreachable.
        /// With no links and doors open to everyone it finds the same route as FindPath.
        /// </summary>
        public List<Vec2>? FindRoute(Vec2 from, Vec2 to, Walker walker, Func<Door, bool> doorPassable, Func<LinkEdge, bool>? linkPassable, out int hops)
            => FindRoute(from, to, walker, doorPassable, linkPassable, out hops, null);

        /// <summary>As above; <paramref name="edgesOut"/> (cleared first) gets one entry per waypoint: the link edge that
        /// leaves from that waypoint (a shaft's entry opening), else null. The Echo travels a shaft on such an edge.</summary>
        public List<Vec2>? FindRoute(Vec2 from, Vec2 to, Walker walker, Func<Door, bool> doorPassable, Func<LinkEdge, bool>? linkPassable, out int hops, List<LinkEdge?>? edgesOut)
        {
            edgesOut?.Clear();
            hops = 0;
            to = Unblock(to);
            var atDoor = DoorAt(from);
            var starts = atDoor != null ? DoorRooms(atDoor, from.Floor) : RoomsTouching(from);
            var goals = RoomsTouching(to);
            foreach (var g in goals) if (starts.Contains(g)) { edgesOut?.Add(null); return new List<Vec2> { to }; }

            int n = _rooms.Count;
            var dist = new float[n];
            for (int i = 0; i < n; i++) dist[i] = float.MaxValue;
            var prevDoor = new Door?[n];
            var prevEdge = new LinkEdge?[n];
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
                    if (!door.Allows(walker) || !doorPassable(door)) continue;
                    var rv = door.Other(ru);
                    float cost = Vec2.Distance(entryPoint[u], door.PointIn(ru)) + door.HopCost;
                    if (dist[u] + cost < dist[rv.Index])
                    {
                        dist[rv.Index] = dist[u] + cost;
                        prevDoor[rv.Index] = door;
                        prevEdge[rv.Index] = null;
                        entryPoint[rv.Index] = door.PointIn(rv);
                    }
                }
                foreach (var e in _edgesFrom[u])
                {
                    if (!e.Allows(walker) || (linkPassable != null && !linkPassable(e))) continue;
                    var rv = e.To.Room;
                    float cost = Vec2.Distance(entryPoint[u], e.From.Pos) + e.Cost;
                    if (dist[u] + cost < dist[rv.Index])
                    {
                        dist[rv.Index] = dist[u] + cost;
                        prevDoor[rv.Index] = null;
                        prevEdge[rv.Index] = e;
                        entryPoint[rv.Index] = e.To.Pos;
                    }
                }
            }
            if (reached == null) return null;

            var path = new List<Vec2> { to };
            void Tag(LinkEdge? e) { if (edgesOut != null) { while (edgesOut.Count < path.Count - 1) edgesOut.Add(null); edgesOut.Add(e); } }
            var cur = reached;
            Door? first = null;
            while (prevDoor[cur.Index] != null || prevEdge[cur.Index] != null)
            {
                hops++;
                var edge = prevEdge[cur.Index];
                if (edge != null)
                {
                    path.Add(edge.To.Pos);
                    path.Add(edge.From.Pos);
                    Tag(edge);
                    first = null;
                    cur = edge.From.Room;
                    continue;
                }
                var door = prevDoor[cur.Index]!;
                var prev = door.Other(cur);
                if (Approach(door, cur, out var past)) path.Add(past);
                path.Add(door.PointIn(cur));
                path.Add(door.PointIn(prev));
                bool lined = prevDoor[prev.Index] == null && prevEdge[prev.Index] == null && Vec2.Distance(from, door.PointIn(prev)) <= ApproachM + 0.05f;
                if (!lined && Approach(door, prev, out var before)) path.Add(before);
                first = door;
                cur = prev;
            }
            if (atDoor != null && atDoor != first && Approach(atDoor, cur, out var off)) path.Add(off);
            path.Reverse();
            if (edgesOut != null)
            {
                while (edgesOut.Count < path.Count) edgesOut.Add(null);
                edgesOut.Reverse();
            }
            return path;
        }

        /// <summary>How many rooms this kind of walker can reach from a room through passable doors and link edges.</summary>
        public int ReachableRooms(Room from, Walker walker, Func<Door, bool> doorPassable, Func<LinkEdge, bool>? linkPassable)
        {
            var seen = new bool[_rooms.Count];
            var queue = new int[_rooms.Count];
            int head = 0, tail = 0, count = 1;
            seen[from.Index] = true;
            queue[tail++] = from.Index;
            while (head < tail)
            {
                var r = _rooms[queue[head++]];
                foreach (var d in r.Doors)
                {
                    if (!d.Allows(walker) || !doorPassable(d)) continue;
                    var o = d.Other(r);
                    if (seen[o.Index]) continue;
                    seen[o.Index] = true; queue[tail++] = o.Index; count++;
                }
                foreach (var e in _edgesFrom[r.Index])
                {
                    if (!e.Allows(walker) || (linkPassable != null && !linkPassable(e))) continue;
                    var o = e.To.Room;
                    if (seen[o.Index]) continue;
                    seen[o.Index] = true; queue[tail++] = o.Index; count++;
                }
            }
            return count;
        }

        /// <summary>The ids of every room this kind of walker can reach from a room (sorted, for tests and reports).</summary>
        public List<string> ReachableRoomIds(Room from, Walker walker, Func<Door, bool> doorPassable, Func<LinkEdge, bool>? linkPassable)
        {
            var list = new List<string>();
            var seen = new HashSet<Room> { from };
            var queue = new Queue<Room>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var r = queue.Dequeue();
                list.Add(r.Id);
                foreach (var d in r.Doors)
                    if (d.Allows(walker) && doorPassable(d) && seen.Add(d.Other(r))) queue.Enqueue(d.Other(r));
                foreach (var e in _edgesFrom[r.Index])
                    if (e.Allows(walker) && (linkPassable == null || linkPassable(e)) && seen.Add(e.To.Room)) queue.Enqueue(e.To.Room);
            }
            list.Sort(StringComparer.Ordinal);
            return list;
        }
    }
}
