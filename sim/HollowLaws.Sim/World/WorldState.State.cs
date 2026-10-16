using HollowLaws.Sim.AI;
using HollowLaws.Sim.State;

namespace HollowLaws.Sim.World
{
    /// <summary>Doors, counters and their timers in a snapshot. Sets are written in ordinal order (canonical).</summary>
    public sealed partial class WorldState
    {
        internal void WriteState(StateWriter w)
        {
            w.SortedSet(ValvesOn);
            w.SortedSet(WaterDoorsForced);
            w.SortedSet(SaltLines);
            w.SortedSet(CandlesLit);
            w.SortedSet(LightsOff);
            w.SortedSet(LockedDoors);
            w.Bool(BellRinging);
            w.Int(BellRingTicksLeft);
            w.SortedMap(BedLayoutVersion);
            w.SortedMap(_saltLeft);
            w.SortedMap(_candleLeft);
            w.SortedMap(_valveLeft);
            w.SortedMap(BlockedForPlayers);
            WriteFixtureState(w);
        }

        internal void ReadState(StateReader r)
        {
            ReadSet(r, ValvesOn);
            ReadSet(r, WaterDoorsForced);
            ReadSet(r, SaltLines);
            ReadSet(r, CandlesLit);
            ReadSet(r, LightsOff);
            ReadSet(r, LockedDoors);
            BellRinging = r.Bool();
            BellRingTicksLeft = r.Int();
            Bots.ReadMap(r, BedLayoutVersion);
            Bots.ReadMap(r, _saltLeft);
            Bots.ReadMap(r, _candleLeft);
            Bots.ReadMap(r, _valveLeft);
            Bots.ReadMap(r, BlockedForPlayers);
            ReadFixtureState(r);
        }

        internal static void ReadSet(StateReader r, System.Collections.Generic.HashSet<string> set)
        {
            set.Clear();
            for (int n = r.Count(); n > 0; n--) set.Add(r.StrNotNull());
        }
    }
}
