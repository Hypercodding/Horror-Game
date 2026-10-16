using System.Collections.Generic;
using HollowLaws.Sim.Data;

namespace HollowLaws.Sim.World
{
    /// <summary>Everything about the map that changes during a match.</summary>
    public sealed partial class WorldState
    {
        public WorldMap Map { get; }
        public HashSet<string> ValvesOn { get; } = new HashSet<string>();
        /// <summary>Doors with running water forced on directly (tests and scripted events).</summary>
        public HashSet<string> WaterDoorsForced { get; } = new HashSet<string>();
        public HashSet<string> SaltLines { get; } = new HashSet<string>();
        public HashSet<string> CandlesLit { get; } = new HashSet<string>();
        public HashSet<string> LightsOff { get; } = new HashSet<string>();
        public HashSet<string> LockedDoors { get; } = new HashSet<string>();
        public bool BellRinging { get; set; }
        public int BellRingTicksLeft { get; set; }
        /// <summary>Increments each time a room's beds are rearranged.</summary>
        public Dictionary<string, int> BedLayoutVersion { get; } = new Dictionary<string, int>();

        public WorldState(WorldMap map)
        {
            Map = map;
            foreach (var v in map.Def.Valves) if (v.DefaultOn) ValvesOn.Add(v.Id);
            foreach (var d in map.Doors) if (d.Def.StartsLocked) LockedDoors.Add(d.Id);
        }

        public bool RunningWater(Door door) =>
            WaterDoorsForced.Contains(door.Id) ||
            (door.Def.WaterChannel != null && ValvesOn.Contains(door.Def.WaterChannel));

        public bool Salted(Door door) => SaltLines.Contains(door.Id);

        // Counters are windows, not walls: things Wardens set up wear off (reports/playtest_ai_v3).
        private readonly Dictionary<string, int> _saltLeft = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _candleLeft = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _valveLeft = new Dictionary<string, int>();
        /// <summary>Raised when a timed counter wears off: (kind, id).</summary>
        public System.Action<string, string>? Expired;

        /// <summary>Lay a salt line on a door for this many ticks (0 or less = permanent).</summary>
        public bool LaySalt(string doorId, int ticks) => Start(SaltLines, _saltLeft, doorId, ticks);
        /// <summary>Light a room's candles for this many ticks (0 or less = permanent).</summary>
        public bool LightCandles(string roomId, int ticks) => Start(CandlesLit, _candleLeft, roomId, ticks);
        /// <summary>
        /// Open a valve for this many ticks. The plumbing feeds one channel at a time, so any other running channel stops
        /// (playtest v2/v3: two channels together caged her for good).
        /// </summary>
        public bool OpenValve(string valveId, int ticks)
        {
            if (ValvesOn.Contains(valveId)) return false;
            // ordinal order, not hash-set order: a restored snapshot must close them (and raise events) the same way
            var others = new List<string>(ValvesOn);
            others.Sort(System.StringComparer.Ordinal);
            foreach (var other in others)
            {
                ValvesOn.Remove(other);
                _valveLeft.Remove(other);
                Expired?.Invoke("valve_closed", other);
            }
            return Start(ValvesOn, _valveLeft, valveId, ticks);
        }

        private static bool Start(HashSet<string> set, Dictionary<string, int> left, string id, int ticks)
        {
            bool added = set.Add(id);
            if (added && ticks > 0) left[id] = ticks;
            return added;
        }

        private void Wear(HashSet<string> set, Dictionary<string, int> left, string kind)
        {
            if (left.Count == 0) return;
            List<string>? done = null;
            foreach (var key in new List<string>(left.Keys))
                if (--left[key] <= 0) (done ??= new List<string>()).Add(key);
            if (done == null) return;
            if (done.Count > 1) done.Sort(System.StringComparer.Ordinal);   // independent of dictionary history (snapshots)
            foreach (var id in done)
            {
                left.Remove(id);
                set.Remove(id);
                Expired?.Invoke(kind, id);
            }
        }

        /// <summary>
        /// Switch a timed counter on or off without a player (a new master merging the last published state): on starts
        /// it with <paramref name="ticks"/> to run, off removes it and its timer. kind: salt, candles, valve.
        /// </summary>
        public void SetTimed(string kind, string id, bool on, int ticks)
        {
            var (set, left) = kind switch
            {
                "salt" => (SaltLines, _saltLeft),
                "candles" => (CandlesLit, _candleLeft),
                _ => (ValvesOn, _valveLeft),
            };
            if (on) { if (set.Add(id) && ticks > 0) left[id] = ticks; }
            else { set.Remove(id); left.Remove(id); }
        }

        /// <summary>Doors temporarily blocked for players (e.g. rearranged beds), with ticks remaining.</summary>
        public Dictionary<string, int> BlockedForPlayers { get; } = new Dictionary<string, int>();

        public void BlockForPlayers(string doorId, int ticks) => BlockedForPlayers[doorId] = ticks;

        public bool DoorOpenForPlayers(Door door) =>
            !door.Backstage && !LockedDoors.Contains(door.Id) && !BlockedForPlayers.ContainsKey(door.Id);

        /// <summary>0..1 ambient light in a room (lit 1.0, dim 0.6, dark 0.25; lights-off forces dark).</summary>
        public float AmbientLight(Room room)
        {
            if (LightsOff.Contains(room.Id)) return 0.25f;
            switch (room.Def.Light)
            {
                case "lit": return DimRooms.Contains(room.Id) ? 0.6f : 1.0f;
                case "dark": return 0.25f;
                default: return 0.6f;
            }
        }

        public bool IsDark(Room room) => AmbientLight(room) <= 0.3f;

        public void RingBell(int ticks)
        {
            BellRinging = true;
            BellRingTicksLeft = ticks;
        }

        public void Tick()
        {
            if (BellRingTicksLeft > 0 && --BellRingTicksLeft == 0) BellRinging = false;
            Wear(SaltLines, _saltLeft, "salt_faded");
            Wear(CandlesLit, _candleLeft, "candles_out");
            Wear(ValvesOn, _valveLeft, "valve_closed");
            TickFixtures();
            if (BlockedForPlayers.Count > 0)
            {
                var expired = new List<string>();
                foreach (var key in new List<string>(BlockedForPlayers.Keys))
                    if (--BlockedForPlayers[key] <= 0) expired.Add(key);
                foreach (var k in expired) BlockedForPlayers.Remove(k);
            }
        }
    }
}
