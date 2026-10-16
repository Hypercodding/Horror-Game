using System;
using System.Collections.Generic;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;

namespace HollowLaws.Sim.World
{
    /// <summary>
    /// What changes about a building's doors and vertical links during play (Harrow Court): locked doors and hatches,
    /// police tape, the lift cars, and the map state (state.today / state.tomorrow) they start from. Deterministic: ticked
    /// at 20 Hz, sorted iteration. The rules for who may go where:
    /// - a door: the walker is allowed (DoorDef.Walkers), it is not locked; a lift's landing gate lets riders through only
    ///   while the car stands there with the gate open (route planning: while the lift works, they can call it);
    /// - a link edge: both openings allow the walker and neither is locked; riding the lift needs a car that is not stuck
    ///   (the Echo climbs the shaft either way).
    /// </summary>
    public sealed class LinkState
    {
        public WorldMap Map { get; }
        public MapStateDef? State { get; }
        public HashSet<string> LockedDoors { get; } = new HashSet<string>();
        public HashSet<string> LockedNodes { get; } = new HashSet<string>();
        public HashSet<string> TapedDoors { get; } = new HashSet<string>();
        private readonly List<LiftCar> _lifts = new List<LiftCar>();
        private readonly Dictionary<MapLink, LiftCar> _liftOf = new Dictionary<MapLink, LiftCar>();

        public IReadOnlyList<LiftCar> Lifts => _lifts;

        public LinkState(WorldMap map, string? stateId = null)
        {
            Map = map;
            foreach (var d in map.Doors) if (d.Def.StartsLocked) LockedDoors.Add(d.Id);
            foreach (var link in map.Links)
                if (link.Kind == "lift" && link.Stops.Count > 0)
                {
                    var car = new LiftCar(link, map.Def.StoreyHeightM);
                    _lifts.Add(car);
                    _liftOf[link] = car;
                }
            if (stateId == null) return;
            State = map.Def.States.Find(s => s.Id == stateId) ?? throw new KeyNotFoundException("map state " + stateId);
            foreach (var d in State.LockedDoors) LockedDoors.Add(d);
            foreach (var d in State.TapedDoors) TapedDoors.Add(d);
            if (State.LiftStuckBetween.Count == 2)
            {
                var a = map.Node(State.LiftStuckBetween[0]);
                var b = map.Node(State.LiftStuckBetween[1]);
                LiftOf(a.Link)!.JamBetween(Math.Min(a.StopIndex, b.StopIndex));
            }
        }

        public LiftCar? LiftOf(MapLink link) => _liftOf.TryGetValue(link, out var c) ? c : null;

        /// <summary>The car whose landing gate this door is, and that stop's index.</summary>
        public LiftCar? GateOf(Door door, out int stop)
        {
            stop = -1;
            if (door.Def.Kind != "lift_gate") return null;
            foreach (var car in _lifts)
                foreach (var s in car.Link.Stops)
                    if (s.Def.Gate == door.Id) { stop = s.StopIndex; return car; }
            return null;
        }

        public void Tick()
        {
            foreach (var car in _lifts) car.Tick();
        }

        /// <summary>Can this walker go through the door now?</summary>
        public bool DoorOpenNow(Door door, Walker w)
        {
            if (!door.Allows(w) || LockedDoors.Contains(door.Id)) return false;
            var car = GateOf(door, out int stop);
            return car == null || w == Walker.Echo || car.OpenAt(stop);
        }

        /// <summary>Will this walker be able to go through the door on the way (route planning)? A working lift's gates count
        /// as passable: the walker calls the car and waits.</summary>
        public bool DoorForRoute(Door door, Walker w)
        {
            if (!door.Allows(w) || LockedDoors.Contains(door.Id)) return false;
            var car = GateOf(door, out _);
            return car == null || w == Walker.Echo || !car.Stuck;
        }

        /// <summary>May this walker use the link edge (route planning and now: links have no timing of their own)?</summary>
        public bool EdgePassable(LinkEdge e, Walker w)
        {
            if (!e.Allows(w) || LockedNodes.Contains(e.From.Id) || LockedNodes.Contains(e.To.Id)) return false;
            if (e.Link.Kind == "lift" && w != Walker.Echo)
            {
                var car = LiftOf(e.Link);
                return car != null && !car.Stuck && e.From.StopIndex >= 0 && e.To.StopIndex >= 0;
            }
            return true;
        }

        /// <summary>This walker's route from one point to another as things stand (null: no way).</summary>
        public List<Vec2>? Route(Vec2 from, Vec2 to, Walker w) =>
            Map.FindRoute(from, to, w, d => DoorForRoute(d, w), e => EdgePassable(e, w), out _);

        /// <summary>Every room this walker could reach from a room as things stand (sorted ids).</summary>
        public List<string> Reachable(Room from, Walker w) =>
            Map.ReachableRoomIds(from, w, d => DoorForRoute(d, w), e => EdgePassable(e, w));
    }
}
