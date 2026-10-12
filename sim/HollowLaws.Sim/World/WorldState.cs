using System.Collections.Generic;
using HollowLaws.Sim.Data;

namespace HollowLaws.Sim.World
{
    /// <summary>Everything about the map that changes during a match.</summary>
    public sealed class WorldState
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
                case "lit": return 1.0f;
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
