using System;
using System.Collections.Generic;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;

namespace HollowLaws.Sim.World
{
    /// <summary>A placed world object (clock, mirror, safelight) with its position resolved on this map.</summary>
    public sealed class Fixture
    {
        public FixtureDef Def { get; }
        public Room Room { get; }
        public Vec2 Pos { get; }
        public string Id => Def.Id;
        public string Kind => Def.Kind;

        public Fixture(FixtureDef def, Room room, Vec2 pos) { Def = def; Room = room; Pos = pos; }
    }

    /// <summary>
    /// The Echo's world objects (Tomorrow's Files): clocks that tick or stand stopped (a Warden can wind one: it runs for a
    /// while, then stops again), hall mirrors, the darkroom's safelight (switched on for a while). Ordinal order everywhere.
    /// </summary>
    public sealed partial class WorldState
    {
        private readonly List<Fixture> _fixtures = new List<Fixture>();
        private readonly Dictionary<string, Fixture> _fixtureById = new Dictionary<string, Fixture>(StringComparer.Ordinal);
        public IReadOnlyList<Fixture> Fixtures => _fixtures;
        public HashSet<string> ClocksTicking { get; } = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> SafelightsOn { get; } = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>Rooms a map state keeps dim (state.tomorrow: the lobby, the kitchen, the case floor's corridor).</summary>
        public HashSet<string> DimRooms { get; } = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _clockLeft = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _safelightLeft = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Place the fixtures (once, at setup). A position outside its room is pulled inside it.</summary>
        public void PlaceFixtures(IEnumerable<FixtureDef>? defs)
        {
            if (defs == null) return;
            foreach (var d in defs)
            {
                if (!Map.TryRoom(d.Room, out var room)) throw new KeyNotFoundException($"fixture {d.Id}: no room {d.Room}");
                var at = d.Pos != null && d.Pos.Count >= 2 ? room.Clamp(new Vec2(d.Pos[0], d.Pos[1], room.Floor)) : room.Center;
                if (d.Pos != null && d.Pos.Count >= 2 && room.Contains(new Vec2(d.Pos[0], d.Pos[1], room.Floor)))
                    at = new Vec2(d.Pos[0], d.Pos[1], room.Floor);
                var f = new Fixture(d, room, at);
                _fixtures.Add(f);
                _fixtureById[d.Id] = f;
                if (d.Kind == "clock" && d.Ticking) ClocksTicking.Add(d.Id);
                if (d.Kind == "safelight" && d.Lit) SafelightsOn.Add(d.Id);
            }
        }

        public Fixture? Fixture(string? id) => id != null && _fixtureById.TryGetValue(id, out var f) ? f : null;

        /// <summary>A clock in this room is ticking.</summary>
        public bool ClockTickingIn(Room room)
        {
            if (ClocksTicking.Count == 0) return false;
            foreach (var f in _fixtures)
                if (f.Room == room && f.Kind == "clock" && ClocksTicking.Contains(f.Id)) return true;
            return false;
        }

        /// <summary>The ticking clock of this room, if any (for events).</summary>
        public Fixture? TickingClockIn(Room room)
        {
            foreach (var f in _fixtures)
                if (f.Room == room && f.Kind == "clock" && ClocksTicking.Contains(f.Id)) return f;
            return null;
        }

        /// <summary>Wind a stopped clock: it ticks for this many ticks (0 or less: for good). False if it already ticks.</summary>
        public bool WindClock(string id, int ticks) => Start(ClocksTicking, _clockLeft, id, ticks);

        /// <summary>Switch a safelight on for this many ticks. False if it is already on.</summary>
        public bool SafelightOn(string id, int ticks) => Start(SafelightsOn, _safelightLeft, id, ticks);

        /// <summary>A safelight is on in this room (the whole room is in its red light).</summary>
        public bool SafelightIn(Room room)
        {
            if (SafelightsOn.Count == 0) return false;
            foreach (var f in _fixtures)
                if (f.Room == room && f.Kind == "safelight" && SafelightsOn.Contains(f.Id)) return true;
            return false;
        }

        /// <summary>The mirror whose reflected light reaches this point, if any.</summary>
        public Fixture? MirrorAt(Vec2 p)
        {
            foreach (var f in _fixtures)
                if (f.Kind == "mirror" && f.Pos.Floor == p.Floor && Vec2.Distance(f.Pos, p) <= f.Def.RadiusM && f.Room.Contains(p)) return f;
            return null;
        }

        /// <summary>Fixtures of one kind in a room (data order).</summary>
        public Fixture? FirstIn(Room room, string kind)
        {
            foreach (var f in _fixtures) if (f.Room == room && f.Kind == kind) return f;
            return null;
        }

        private void TickFixtures()
        {
            Wear(ClocksTicking, _clockLeft, "clock_stopped");
            Wear(SafelightsOn, _safelightLeft, "safelight_off");
        }

        private void WriteFixtureState(State.StateWriter w)
        {
            w.SortedSet(ClocksTicking);
            w.SortedMap(_clockLeft);
            w.SortedSet(SafelightsOn);
            w.SortedMap(_safelightLeft);
            w.SortedSet(DimRooms);
        }

        private void ReadFixtureState(State.StateReader r)
        {
            ReadSet(r, ClocksTicking);
            AI.Bots.ReadMap(r, _clockLeft);
            ReadSet(r, SafelightsOn);
            AI.Bots.ReadMap(r, _safelightLeft);
            ReadSet(r, DimRooms);
        }
    }
}
