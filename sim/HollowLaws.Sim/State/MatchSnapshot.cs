using System.Collections.Generic;
using HollowLaws.Sim.Data;

namespace HollowLaws.Sim.State
{
    /// <summary>
    /// A versioned binary snapshot of the whole match: players, the entity's brain and memory, every RNG's position,
    /// doors and counters with their timers, clues, items, marks, the director, and the teammate bots. Used for master
    /// migration, late join and reconnect (research/12). Restoring and running on gives the same events and state,
    /// bit for bit, within one runtime (CLAUDE.md rule 3); it is never used for lockstep.
    ///
    /// Format: "HLS" + format version byte, the match options, the setup hash, then the state (StateWriter encoding).
    /// The event history is not included: events are output, sent to peers as they happen.
    /// </summary>
    public static class MatchSnapshot
    {
        /// <summary>Bump whenever the layout changes. Older or newer snapshots are refused, never half-read.</summary>
        public const byte FormatVersion = 3;            // 2: LifeState.Left; away Wardens are out of play (owner 2026-10-15)
                                                        // 3: the Echo (structure travel, imitation, trails, fixtures, map state)
        private const byte M0 = (byte)'H', M1 = (byte)'L', M2 = (byte)'S';

        /// <summary>Write the match into <paramref name="w"/> (which is reset first). Does not allocate once warm.</summary>
        public static void Write(Match m, StateWriter w)
        {
            w.Reset();
            w.Byte(M0); w.Byte(M1); w.Byte(M2); w.Byte(FormatVersion);
            WriteOptions(w, m.Options);
            w.U64(m.SetupHash);
            m.WriteState(w);
        }

        /// <summary>Convenience: a new array holding the snapshot.</summary>
        public static byte[] Take(Match m)
        {
            var w = new StateWriter();
            Write(m, w);
            return w.ToArray();
        }

        /// <summary>Restore into a match built from the same content and options. Throws <see cref="StateException"/>.</summary>
        public static void Restore(Match m, StateReader r)
        {
            var o = ReadHeader(r);
            if (o.Seed != m.Options.Seed || o.MapId != m.Options.MapId || o.BodyId != m.Options.BodyId)
                throw new StateException("snapshot is for another match");
            ulong hash = r.U64();
            if (hash != m.SetupHash) throw new StateException("snapshot setup differs (other content or build)");
            m.ReadState(r);
        }

        public static void Restore(Match m, byte[] data) => Restore(m, Reader(data));

        /// <summary>Build a fresh match from a snapshot alone (late join, reconnect, a new master with no match yet).</summary>
        public static Match Create(Content content, byte[] data, int offset, int count, StateReader? reader = null)
        {
            var r = reader ?? new StateReader();
            r.Begin(data, offset, count);
            var options = ReadHeader(r);
            var m = new Match(content, options);
            r.Begin(data, offset, count);
            Restore(m, r);
            return m;
        }

        public static Match Create(Content content, byte[] data) => Create(content, data, 0, data.Length);

        /// <summary>Read only the options (to show what match a snapshot is from, or to build one).</summary>
        public static MatchOptions ReadHeader(StateReader r)
        {
            if (r.Remaining < 4 || r.Byte() != M0 || r.Byte() != M1 || r.Byte() != M2) throw new StateException("not a match snapshot");
            byte v = r.Byte();
            if (v != FormatVersion) throw new StateException($"snapshot format {v}, this build reads {FormatVersion}");
            return ReadOptions(r);
        }

        private static StateReader Reader(byte[] data)
        {
            var r = new StateReader();
            r.Begin(data, 0, data.Length);
            return r;
        }

        public static void WriteOptions(StateWriter w, MatchOptions o)
        {
            w.U64(o.Seed);
            w.Str(o.BodyId); w.Str(o.MapId); w.Str(o.DirectorId); w.Str(o.ControllerId);
            w.Bool(o.Laws != null);
            if (o.Laws != null) { w.VarU((ulong)o.Laws.Count); foreach (var l in o.Laws) w.Str(l); }
            w.Int(o.Bots); w.Int(o.Humans);
            w.Bool(o.ScenarioMode); w.Bool(o.LogTransitions);
            w.Str(o.MapState);
            w.VarU((ulong)(o.Fixtures?.Count ?? 0));
            if (o.Fixtures != null)
                foreach (var f in o.Fixtures)
                {
                    w.Str(f.Id); w.Str(f.Kind); w.Str(f.Room); w.Str(f.Name);
                    w.Bool(f.Pos != null && f.Pos.Count >= 2);
                    if (f.Pos != null && f.Pos.Count >= 2) { w.Float(f.Pos[0]); w.Float(f.Pos[1]); }
                    w.Float(f.RadiusM); w.Bool(f.Ticking); w.Bool(f.Lit);
                }
            w.VarU((ulong)(o.VictimRoute?.Count ?? 0));
            if (o.VictimRoute != null)
                foreach (var s in o.VictimRoute) { w.Int(s.AtTick); w.Str(s.Room); w.Str(s.Cue); }
            w.Bool(o.ClueRooms != null);
            if (o.ClueRooms != null) { w.VarU((ulong)o.ClueRooms.Count); foreach (var r in o.ClueRooms) w.Str(r); }
        }

        public static MatchOptions ReadOptions(StateReader r)
        {
            var o = new MatchOptions { Seed = r.U64() };
            o.BodyId = r.StrNotNull(); o.MapId = r.StrNotNull(); o.DirectorId = r.StrNotNull(); o.ControllerId = r.StrNotNull();
            if (r.Bool())
            {
                o.Laws = new List<string>();
                for (int n = r.Count(16); n > 0; n--) o.Laws.Add(r.StrNotNull());
            }
            o.Bots = r.Int(); o.Humans = r.Int();
            o.ScenarioMode = r.Bool(); o.LogTransitions = r.Bool();
            o.MapState = r.Str();
            int fixtures = r.Count(256);
            if (fixtures > 0)
            {
                o.Fixtures = new List<FixtureDef>();
                for (int i = 0; i < fixtures; i++)
                {
                    var f = new FixtureDef { Id = r.StrNotNull(), Kind = r.StrNotNull(), Room = r.StrNotNull(), Name = r.Str() };
                    if (r.Bool()) f.Pos = new List<float> { r.Float(), r.Float() };
                    f.RadiusM = r.Float(); f.Ticking = r.Bool(); f.Lit = r.Bool();
                    o.Fixtures.Add(f);
                }
            }
            int route = r.Count(256);
            if (route > 0)
            {
                o.VictimRoute = new List<RouteStopDef>();
                for (int i = 0; i < route; i++) o.VictimRoute.Add(new RouteStopDef { AtTick = r.Int(), Room = r.StrNotNull(), Cue = r.Str() });
            }
            if (r.Bool())
            {
                o.ClueRooms = new List<string>();
                for (int n = r.Count(1024); n > 0; n--) o.ClueRooms.Add(r.StrNotNull());
            }
            return o;
        }
    }
}
