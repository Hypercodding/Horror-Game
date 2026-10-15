using System.Collections.Generic;
using HollowLaws.Sim.State;

namespace HollowLaws.Sim.AI
{
    /// <summary>The teammate bots' memory (rooms, lures, hiding timers, chatter) in a snapshot.</summary>
    public sealed partial class Bots
    {
        internal void WriteState(StateWriter w)
        {
            var keys = w.SortedKeys(_roomOf);
            w.VarU((ulong)keys.Count);
            foreach (var k in keys) { w.Str(k); w.Str(_roomOf[k]); }
            w.SortedMap(_enteredRoomTick);
            w.SortedMap(_lureUntil);
            keys = w.SortedKeys(_lureGoal);
            w.VarU((ulong)keys.Count);
            foreach (var k in keys) { w.Str(k); w.Vec(_lureGoal[k]); }
            w.SortedMap(_hideUntil);
            w.SortedMap(_nextTalkTick);
            w.Bool(_nameSaidByAccident);
            w.Float(MisreadChance);
        }

        internal void ReadState(StateReader r)
        {
            _roomOf.Clear();
            for (int n = r.Count(); n > 0; n--) _roomOf[r.StrNotNull()] = r.StrNotNull();
            ReadMap(r, _enteredRoomTick);
            ReadMap(r, _lureUntil);
            _lureGoal.Clear();
            for (int n = r.Count(); n > 0; n--) _lureGoal[r.StrNotNull()] = r.Vec();
            ReadMap(r, _hideUntil);
            ReadMap(r, _nextTalkTick);
            _nameSaidByAccident = r.Bool();
            MisreadChance = r.Float();
        }

        internal static void ReadMap(StateReader r, Dictionary<string, int> map)
        {
            map.Clear();
            for (int n = r.Count(); n > 0; n--) map[r.StrNotNull()] = r.Int();
        }
    }
}
