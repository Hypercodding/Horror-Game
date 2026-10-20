using System.Collections.Generic;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.State;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// A versioned binary snapshot of a story session, in the same StateWriter encoding as <see cref="MatchSnapshot"/>:
    /// the options, the case's hash, the case progress (without its own resume copy), then the session state. In Tomorrow
    /// that is the scene match's own snapshot (embedded, length-prefixed) plus the story's; in the living session the
    /// flags, fired events, used lines, interventions, conversations, players, people (with their walking routes) and the
    /// bots. Restoring and running on gives the same events and state, bit for bit within one runtime (CLAUDE.md rule 3).
    /// Used for the Today -> Deadline save point, mid-stage saves, and (later) host migration and late join.
    /// </summary>
    public static class StorySnapshot
    {
        public const byte FormatVersion = 5;              // 2: the Echo (understood sounds, unsecured clues); 3: D-21 seats, dropped items, the wait; 4: Tomorrow's unease; 5: Today's leads and stuck nudges
        private const byte M0 = (byte)'H', M1 = (byte)'L', M2 = (byte)'T';

        public static byte[] Take(StoryMatch m)
        {
            var w = new StateWriter();
            Write(m, w);
            return w.ToArray();
        }

        public static void Write(StoryMatch m, StateWriter w)
        {
            w.Reset();
            w.Byte(M0); w.Byte(M1); w.Byte(M2); w.Byte(FormatVersion);
            WriteOptions(w, m.Options);
            w.U64(m.Scenario.Hash());
            m.Progress.Write(w, includeResume: false);
            m.WriteState(w);
        }

        public static StoryMatch Create(Content content, byte[] data)
        {
            var r = new StateReader();
            r.Begin(data, 0, data.Length);
            if (r.Remaining < 4 || r.Byte() != M0 || r.Byte() != M1 || r.Byte() != M2) throw new StateException("not a story snapshot");
            byte v = r.Byte();
            if (v != FormatVersion) throw new StateException($"story snapshot format {v}, this build reads {FormatVersion}");
            var options = ReadOptions(r);
            ulong hash = r.U64();
            var progress = CaseProgress.Read(r);
            var m = new StoryMatch(content, options, progress);
            if (m.Scenario.Hash() != hash) throw new StateException("story snapshot is for another build of the case");
            m.ReadState(r, content);
            return m;
        }

        /// <summary>
        /// Restore a snapshot into a running session of the same case and kind (Tomorrow or living): the network replica
        /// (a guest's copy of the host's session, research/31 §9) takes the host's state without building a new session.
        /// Throws <see cref="StateException"/> when the snapshot is for another case, kind or build.
        /// </summary>
        public static void Restore(StoryMatch m, byte[] data, int offset, int count)
        {
            var r = new StateReader();
            r.Begin(data, offset, count);
            if (r.Remaining < 4 || r.Byte() != M0 || r.Byte() != M1 || r.Byte() != M2) throw new StateException("not a story snapshot");
            byte v = r.Byte();
            if (v != FormatVersion) throw new StateException($"story snapshot format {v}, this build reads {FormatVersion}");
            var options = ReadOptions(r);
            if (options.ScenarioId != m.Options.ScenarioId || (options.Stage == Stage.Tomorrow) != (m.Options.Stage == Stage.Tomorrow)
                || options.Humans + options.Bots != m.Options.Humans + m.Options.Bots)
                throw new StateException("story snapshot is for another session");
            if (r.U64() != m.Scenario.Hash()) throw new StateException("story snapshot is for another build of the case");
            m.ReplaceProgress(CaseProgress.Read(r));
            m.ReadState(r, m.Content);
        }

        /// <summary>The options a snapshot was taken with (to build a replica before restoring into it).</summary>
        public static StoryOptions PeekOptions(byte[] data, int offset, int count)
        {
            var r = new StateReader();
            r.Begin(data, offset, count);
            if (r.Remaining < 4 || r.Byte() != M0 || r.Byte() != M1 || r.Byte() != M2) throw new StateException("not a story snapshot");
            if (r.Byte() != FormatVersion) throw new StateException("story snapshot format differs");
            return ReadOptions(r);
        }

        private static void WriteOptions(StateWriter w, StoryOptions o)
        {
            w.U64(o.Seed);
            w.Str(o.ScenarioId);
            w.Str(o.MapId);
            w.Byte((byte)o.Stage);
            w.Int(o.Humans);
            w.Int(o.Bots);
            w.VarU((ulong)o.BotPlan.Count);
            foreach (var s in o.BotPlan) w.Str(s);
            w.Bool(o.BotsLeaveWhenUnderstood);
            w.Int(o.BotSkill);
        }

        private static StoryOptions ReadOptions(StateReader r)
        {
            var o = new StoryOptions { Seed = r.U64(), ScenarioId = r.StrNotNull(), MapId = r.Str() };
            byte stage = r.Byte();
            if (stage > (byte)Stage.Deadline) throw new StateException("bad stage " + stage);
            o.Stage = (Stage)stage;
            o.Humans = r.Int();
            o.Bots = r.Int();
            o.BotPlan = new List<string>();
            for (int n = r.Count(64); n > 0; n--) o.BotPlan.Add(r.StrNotNull());
            o.BotsLeaveWhenUnderstood = r.Bool();
            o.BotSkill = r.Int();
            return o;
        }
    }
}
