using System;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim.Story
{
    /// <summary>Where an incident happens: a room, a point in it, and what it acts on (a door, a clock, a lift stop).</summary>
    public struct UneaseSpot
    {
        public Room Room;
        public Vec2 At;
        /// <summary>A door id (door_light, door_behind), a fixture id (the clock) or a lift stop id; null otherwise.</summary>
        public string? Ref;
    }

    /// <summary>
    /// The place rules of data/scenarios/*_unease.yaml (see its header): from the scene match's rooms, doors, lift stops,
    /// fixtures and lit rooms, and the Wardens' positions and facing. Read only; no allocation (index loops). The Echo's
    /// position is never read here (the holds are UneaseScheduler's). Ties go to the nearest candidate, then data order,
    /// so the same scene gives the same place on every phone.
    /// </summary>
    public static class UneasePlaces
    {
        public static bool TryPlace(Match m, UneaseViewDef view, UneasePlaceDef p, Player t, out UneaseSpot spot)
        {
            spot = default;
            var map = m.Map;
            var here = map.RoomAt(t.Pos) ?? map.NearestRoom(t.Pos);
            switch (p.Rule)
            {
                case "here_lamp":
                    if (!m.World.DimRooms.Contains(here.Id) || !KindOk(p, here)) return false;
                    spot = new UneaseSpot { Room = here, At = here.Center };
                    return true;
                case "room":
                    if (here.Id != p.Room) return false;
                    if (p.ClockStopped != null)
                    {
                        var f = m.World.Fixture(p.ClockStopped);
                        if (f == null || m.World.ClocksTicking.Contains(f.Id)) return false;     // a wound clock is the Law's, not ours
                        spot = new UneaseSpot { Room = here, At = f.Pos, Ref = f.Id };
                        return true;
                    }
                    spot = new UneaseSpot { Room = here, At = here.Center };
                    return true;
                case "self":
                    if (WardenNear(m, t.Pos, p.ClearM, t)) return false;
                    spot = new UneaseSpot { Room = here, At = t.Pos };
                    return true;
                case "above":
                {
                    var at = new Vec2(t.Pos.X, t.Pos.Y, t.Pos.Floor + 1);
                    var r = map.RoomAt(at);
                    if (r == null || !KindOk(p, r) || WardenNear(m, at, p.ClearM, null)) return false;
                    spot = new UneaseSpot { Room = r, At = at };
                    return true;
                }
                case "room_near": return RoomNear(m, view, p, t, here, out spot);
                case "lift_landing": return LiftLanding(m, p, t, out spot);
                case "door_light": return DoorLight(m, view, p, t, here, out spot);
                case "door_behind": return DoorBehind(m, view, p, t, out spot);
            }
            return false;
        }

        private static bool KindOk(UneasePlaceDef p, Room r) => p.Kinds.Count == 0 || p.Kinds.Contains(r.Def.Kind);

        /// <summary>The view rule from where the Warden looks: seen, unseen (another floor counts), behind, any.</summary>
        public static bool ViewOk(UneaseViewDef v, string rule, Player t, Vec2 to)
        {
            if (rule == "any") return true;
            if (to.Floor != t.Pos.Floor) return rule == "unseen";
            float deg = Angles.Delta(Vec2.Heading(t.Pos, to), t.Facing) / Angles.Deg2Rad;
            switch (rule)
            {
                case "seen": return deg <= v.SeenDeg;
                case "unseen": return deg >= v.UnseenDeg;
                case "behind": return deg >= v.BehindDeg;
            }
            return false;
        }

        /// <summary>Another Warden in play within <paramref name="metres"/> of a point (0: never).</summary>
        private static bool WardenNear(Match m, Vec2 at, float metres, Player? except)
        {
            if (metres <= 0f) return false;
            for (int i = 0; i < m.Players.Count; i++)
            {
                var o = m.Players[i];
                if (o == except || !o.Active) continue;
                if (o.Pos.Floor == at.Floor && Vec2.Distance(o.Pos, at) < metres) return true;
            }
            return false;
        }

        private static bool Occupied(Match m, Room r)
        {
            for (int i = 0; i < m.Players.Count; i++)
                if (m.Players[i].Active && r.Contains(m.Players[i].Pos)) return true;
            return false;
        }

        private static bool InRange(UneasePlaceDef p, float d) => d >= p.MinM && d <= p.MaxM;

        private static bool RoomNear(Match m, UneaseViewDef v, UneasePlaceDef p, Player t, Room here, out UneaseSpot spot)
        {
            spot = default;
            float best = float.MaxValue;
            var rooms = m.Map.Rooms;
            for (int i = 0; i < rooms.Count; i++)
            {
                var r = rooms[i];
                if (r == here || r.Floor != t.Pos.Floor || !KindOk(p, r)) continue;
                var c = r.Center;
                float d = Vec2.Distance(t.Pos, c);
                if (!InRange(p, d) || d >= best || !ViewOk(v, p.View, t, c) || Occupied(m, r)) continue;
                best = d;
                spot = new UneaseSpot { Room = r, At = c };
            }
            return best < float.MaxValue;
        }

        private static bool LiftLanding(Match m, UneasePlaceDef p, Player t, out UneaseSpot spot)
        {
            spot = default;
            float best = float.MaxValue;
            var links = m.Map.Links;
            for (int i = 0; i < links.Count; i++)
            {
                if (links[i].Kind != "lift") continue;
                var stops = links[i].Stops;
                for (int k = 0; k < stops.Count; k++)
                {
                    var s = stops[k];
                    if (s.Room.Floor != t.Pos.Floor) continue;
                    var at = s.Pos;
                    float d = Vec2.Distance(t.Pos, at);
                    if (!InRange(p, d) || d >= best || Occupied(m, s.Room)) continue;
                    best = d;
                    spot = new UneaseSpot { Room = s.Room, At = at, Ref = s.Id };
                }
            }
            return best < float.MaxValue;
        }

        private static Vec2 DoorPos(Door d, int floor) => new Vec2(d.Def.Pos[0], d.Def.Pos[1], floor);

        /// <summary>A shut-able door with a lamp-lit room behind it and the Warden on the dark side, looking at it.</summary>
        private static bool DoorLight(Match m, UneaseViewDef v, UneasePlaceDef p, Player t, Room here, out UneaseSpot spot)
        {
            spot = default;
            float best = float.MaxValue;
            var dim = m.World.DimRooms;
            var doors = m.Map.Doors;
            for (int i = 0; i < doors.Count; i++)
            {
                var d = doors[i];
                if (d.Def.Kind != "door" || d.A.Floor != t.Pos.Floor || d.B.Floor != t.Pos.Floor) continue;
                bool litA = dim.Contains(d.A.Id), litB = dim.Contains(d.B.Id);
                if (litA == litB) continue;
                var lit = litA ? d.A : d.B;
                var dark = litA ? d.B : d.A;
                if (dark != here) continue;
                var at = DoorPos(d, t.Pos.Floor);
                float dist = Vec2.Distance(t.Pos, at);
                if (!InRange(p, dist) || dist >= best || !ViewOk(v, p.View, t, at) || Occupied(m, lit)) continue;
                best = dist;
                spot = new UneaseSpot { Room = lit, At = at, Ref = d.Id };
            }
            return best < float.MaxValue;
        }

        /// <summary>The nearest door (kind door) on the Warden's floor in range and behind them.</summary>
        private static bool DoorBehind(Match m, UneaseViewDef v, UneasePlaceDef p, Player t, out UneaseSpot spot)
        {
            spot = default;
            float best = float.MaxValue;
            var doors = m.Map.Doors;
            string view = p.View == "any" ? "behind" : p.View;
            for (int i = 0; i < doors.Count; i++)
            {
                var d = doors[i];
                if (d.Def.Kind != "door" || d.A.Floor != t.Pos.Floor || d.B.Floor != t.Pos.Floor) continue;
                var at = DoorPos(d, t.Pos.Floor);
                float dist = Vec2.Distance(t.Pos, at);
                if (!InRange(p, dist) || dist >= best || !ViewOk(v, view, t, at)) continue;
                best = dist;
                spot = new UneaseSpot { Room = d.A.Contains(t.Pos) ? d.B : d.A, At = at, Ref = d.Id };
            }
            return best < float.MaxValue;
        }
    }
}
