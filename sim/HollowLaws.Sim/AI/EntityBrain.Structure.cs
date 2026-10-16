using System;
using System.Collections.Generic;
using System.Globalization;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim.AI
{
    /// <summary>
    /// The Echo in the building's structure (research/31 §6): between floors it never takes the stairs; it climbs the lift
    /// shaft, the dumbwaiter, the rubbish chute (down only), the 1B wall cavity, by the openings P2's map allows it
    /// (<see cref="LinkState.EdgePassable"/>) and its Laws allow. Inside a shaft it sees nothing, cannot be seen or watched,
    /// and is heard: "echo_enter" at the opening it goes in by, "echo_travel" every few seconds (cable creak, rope,
    /// chute rattle), then at the opening it comes out of it knocks for at least 0.6 s ("echo_windup") before "echo_emerge".
    /// Its position moves continuously along the shaft (never a jump), and it never appears anywhere else.
    /// Event details carry the sound's place: "&lt;link&gt; &lt;node&gt; x y h" (h = height in storeys).
    /// Out of a shaft, it rests in a lair room (the lift pit, the motor room) when it has had nobody in mind for a while.
    /// </summary>
    public sealed partial class EntityBrain
    {
        public const float MinEmergeWindupS = 0.6f;
        private List<Room>? _structureRooms;

        /// <summary>Rooms the Echo can get to from its lair through the doors and shafts it may use (static data).</summary>
        private List<Room> StructureRooms()
        {
            if (_structureRooms != null) return _structureRooms;
            var from = _m.Map.Room(_m.LairRoomId.Length > 0 ? _m.LairRoomId : _m.Map.Hub.Id);
            _structureRooms = new List<Room>();
            foreach (var id in _m.Links!.Reachable(from, Walker.Echo))
            {
                var r = _m.Map.Room(id);
                if (r.Def.Kind != "entry") _structureRooms.Add(r);
            }
            if (_structureRooms.Count == 0) _structureRooms.Add(from);
            return _structureRooms;
        }

        /// <summary>Where it rests: the lair room farthest from every Warden (the lift pit or the motor room).</summary>
        private Room RestRoom(List<Player> active)
        {
            Room? best = null;
            float bestD = -1f;
            foreach (var r in _m.Map.Rooms)
            {
                if (!r.Def.LairCandidate) continue;
                float near = 1000f;
                foreach (var p in active) near = Math.Min(near, Vec2.Distance(p.Pos, r.Center));
                if (near > bestD) { bestD = near; best = r; }
            }
            return best ?? _m.Map.Room(_m.LairRoomId.Length > 0 ? _m.LairRoomId : _m.Map.Hub.Id);
        }

        /// <summary>Walk the route (doors on a floor; a shaft between floors), entering a shaft at its opening.</summary>
        private void WalkStructure(float speed, bool backstage)
        {
            if (E.Path == null || E.Path.Count == 0 || _m.Tick % 10 == 0)
            {
                E.Path = _m.EntityRoute(E.Pos, E.Goal!.Value, backstage, E.PathEdges);
                if (E.Path == null) { E.Goal = null; E.PathEdges.Clear(); return; }   // unreachable (a Law, a locked door)
            }
            float step = speed * SimTime.Dt;
            while (step > 0 && E.Path.Count > 0)
            {
                var w = E.Path[0];
                int edge = E.PathEdges.Count > 0 ? E.PathEdges[0] : -1;
                if (w.Floor != E.Pos.Floor) { E.Path = null; E.PathEdges.Clear(); return; }   // never between floors on foot
                var aim = _m.Map.Steer(E.Pos, w);
                if (aim.X != w.X || aim.Y != w.Y)
                {
                    var dirA = (aim - E.Pos).Normalized();
                    float stepA = Math.Min(step, Vec2.Distance(E.Pos, aim));
                    E.Facing = (float)Math.Atan2(dirA.Y, dirA.X);
                    E.Pos = new Vec2(E.Pos.X + dirA.X * stepA, E.Pos.Y + dirA.Y * stepA, E.Pos.Floor);
                    step -= stepA;
                    if (stepA < 1e-4f) break;
                    continue;
                }
                float d = Vec2.Distance(E.Pos, w);
                if (d <= step && edge >= 0 && E.State == EntityState.Attack) { E.Pos = w; return; }   // a lunge stops at a hatch
                if (d <= step)
                {
                    E.Pos = w;
                    step -= d;
                    E.Path.RemoveAt(0);
                    if (E.PathEdges.Count > 0) E.PathEdges.RemoveAt(0);
                    if (edge < 0) continue;
                    // at the opening: in it goes; the opening it comes out of is the next waypoint
                    if (E.Path.Count > 0) { E.Path.RemoveAt(0); if (E.PathEdges.Count > 0) E.PathEdges.RemoveAt(0); }
                    EnterShaft(edge);
                    return;
                }
                var dir = (w - E.Pos).Normalized();
                E.Facing = (float)Math.Atan2(dir.Y, dir.X);
                E.Pos = new Vec2(E.Pos.X + dir.X * step, E.Pos.Y + dir.Y * step, E.Pos.Floor);
                step = 0;
            }
        }

        private void EnterShaft(int edgeIndex)
        {
            var e = _m.Map.EdgeAt(edgeIndex)!;
            var st = E.Body.Structure;
            E.ShaftEdge = edgeIndex;
            E.ShaftTick = 0;
            E.ShaftTicks = ShaftTicksFor(e);
            E.EmergeAtTick = -1;
            E.NextShaftSoundTick = _m.Tick + SimTime.Seconds((st?.SoundEveryS ?? 1.5f) * 0.5f);
            _m.Emit("echo_enter", "entity", Where(e.Link, e.From, e.From.Pos));
        }

        private int ShaftTicksFor(LinkEdge e)
        {
            float climb = Math.Max(0.2f, E.Body.Structure?.ClimbMps ?? 1.2f);
            return Math.Max(1, SimTime.Seconds(Vec2.Distance(e.From.Pos, e.To.Pos) / climb));
        }

        /// <summary>One tick inside a shaft: climb on, make its sounds, knock at the way out, come out.
        /// ShaftTick &lt; ShaftTicks: climbing; == ShaftTicks: at the far opening; &gt; ShaftTicks: waiting there (blocked).</summary>
        private void TravelShaft()
        {
            var e = _m.Map.EdgeAt(E.ShaftEdge)!;
            var st = E.Body.Structure;
            if (E.EmergeAtTick < 0)
            {
                var a = e.From.Pos;
                var b = e.To.Pos;
                if (E.ShaftTick < E.ShaftTicks)
                {
                    E.ShaftTick++;
                    float t = E.ShaftTick / (float)E.ShaftTicks;
                    E.Pos = new Vec2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, t < 0.5f ? a.Floor : b.Floor);
                    if (_m.Tick >= E.NextShaftSoundTick && E.ShaftTick < E.ShaftTicks)
                    {
                        _m.Emit("echo_travel", "entity", e.Link.Kind + " " + Where(e.Link, null, E.Pos, Height(a, b, t)));
                        E.NextShaftSoundTick = _m.Tick + SimTime.Seconds(st?.SoundEveryS ?? 1.5f);
                        LiftRattle(e, Height(a, b, t));
                    }
                    if (E.ShaftTick < E.ShaftTicks) return;
                }
                else if (E.ShaftTick > E.ShaftTicks && _m.Tick < E.NextShaftSoundTick) return;   // waiting at a shut way out
                if (ClimbOn(e)) return;
                if (!CanEmerge(e)) { TurnBack(e); return; }
                // the windup: it knocks at the hatch before it comes out, never less than 0.6 s
                float windup = Math.Max(MinEmergeWindupS, st?.EmergeWindupS ?? 0.9f);
                E.ShaftTick = E.ShaftTicks;
                E.EmergeAtTick = _m.Tick + Math.Max(SimTime.Seconds(MinEmergeWindupS), SimTime.Seconds(windup));
                _m.Emit("echo_windup", "entity", Where(e.Link, e.To, e.To.Pos));
                return;
            }
            if (_m.Tick < E.EmergeAtTick) return;
            if (ClimbOn(e)) { E.EmergeAtTick = -1; return; }                 // it knocked, and went on climbing
            if (!CanEmerge(e)) { TurnBack(e); return; }                       // a clock was wound while it knocked
            E.Pos = e.To.Pos;
            E.ShaftEdge = -1;
            E.EmergeAtTick = -1;
            E.Path = null;
            E.PathEdges.Clear();
            _m.Emit("echo_emerge", "entity", Where(e.Link, e.To, e.To.Pos));
        }

        private readonly List<int> _onEdges = new List<int>();

        /// <summary>At an opening, where its way goes on through the same shaft (its goal changed on the way): it climbs on
        /// instead of coming out and going straight back in.</summary>
        private bool ClimbOn(LinkEdge e)
        {
            if (E.Goal == null) return false;
            bool backstage = E.State == EntityState.Retreat || E.State == EntityState.Reposition;
            var route = _m.EntityRoute(e.To.Pos, E.Goal.Value, backstage, _onEdges);
            if (route == null || _onEdges.Count == 0 || _onEdges[0] < 0) return false;
            var next = _m.Map.EdgeAt(_onEdges[0])!;
            if (next.From != e.To) return false;
            E.ShaftEdge = _onEdges[0];
            E.ShaftTick = 0;
            E.ShaftTicks = ShaftTicksFor(next);
            E.Path = null;
            E.PathEdges.Clear();
            return true;
        }

        /// <summary>May it come out of this edge's far opening into its room now (the opening, the Laws)?</summary>
        private bool CanEmerge(LinkEdge e)
        {
            if (_m.Links != null && (_m.Links.LockedNodes.Contains(e.To.Id) || !e.To.Allows(Walker.Echo))) return false;
            foreach (var l in _m.Laws) if (!l.CanEnterRoom(_m, e.To.Room)) return false;
            return true;
        }

        /// <summary>It cannot come out here: it goes back the way it came, or on to another opening of the same shaft.</summary>
        private void TurnBack(LinkEdge e)
        {
            int pick = -1;
            var all = _m.Map.AllLinkEdges;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c.From != e.To || c.To == e.To || !_m.Links!.EdgePassable(c, Walker.Echo)) continue;
                bool ok = true;
                foreach (var l in _m.Laws) if (!l.CanEnterRoom(_m, c.To.Room)) { ok = false; break; }
                if (!ok) continue;
                if (pick < 0 || c.To == e.From) pick = i;
                if (c.To == e.From) break;
            }
            _m.Emit("echo_turned_back", "entity", Where(e.Link, e.To, e.To.Pos));
            E.TurnedBackTick = _m.Tick;
            E.Path = null;
            E.PathEdges.Clear();
            E.EmergeAtTick = -1;
            if (pick < 0)
            {
                // nowhere to go: it waits in the shaft at this opening and tries again in a few seconds (with a new windup)
                E.ShaftTick = E.ShaftTicks + 1;
                E.NextShaftSoundTick = _m.Tick + SimTime.Seconds(3);
                return;
            }
            var next = all[pick];
            E.ShaftEdge = pick;
            E.ShaftTick = 0;
            E.ShaftTicks = ShaftTicksFor(next);
        }

        /// <summary>The lift is stuck in tomorrow: something climbing past it makes the car shudder ("lift_rattle").</summary>
        private void LiftRattle(LinkEdge e, float h)
        {
            if (e.Link.Kind != "lift" || _m.Links == null) return;
            var car = _m.Links.LiftOf(e.Link);
            if (car == null || !car.Stuck) return;
            float carH = car.HeightM / Math.Max(0.1f, _m.Map.Def.StoreyHeightM);
            if (Math.Abs(carH - h) <= 0.6f) _m.Emit("lift_rattle", "entity", e.Link.Id + " " + carH.ToString("0.00", CultureInfo.InvariantCulture));
        }

        private static float Height(Vec2 a, Vec2 b, float t) => a.Floor + (b.Floor - a.Floor) * t;

        private static string Where(MapLink link, LinkNode? node, Vec2 p, float? h = null)
        {
            var inv = CultureInfo.InvariantCulture;
            return link.Id + " " + (node?.Id ?? "-") + " " + p.X.ToString("0.00", inv) + " " + p.Y.ToString("0.00", inv) + " "
                   + (h ?? p.Floor).ToString("0.00", inv);
        }
    }
}
