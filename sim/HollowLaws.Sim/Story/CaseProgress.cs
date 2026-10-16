using System.Collections.Generic;
using HollowLaws.Sim.State;

namespace HollowLaws.Sim.Story
{
    /// <summary>How far a case has got (research/31 §4.5: saved at the end of every stage).</summary>
    public enum CaseStage : byte { New = 0, TomorrowDone = 1, TodayDone = 2, Finished = 3 }

    /// <summary>
    /// A case's save: the stage reached, the clues read in Tomorrow, the interventions of the last living run, its outcome,
    /// every outcome ever reached (the "files" in the drawer), and optionally a mid-session snapshot to resume from.
    /// Versioned binary in the StateWriter encoding (the same as match snapshots), so it can be sent to guests online.
    ///
    /// Format: "HLC" + version byte, case id, stage, runs, clues (sorted), interventions (in order), outcome, files
    /// (sorted), then a length-prefixed resume snapshot (0 = none).
    /// </summary>
    public sealed class CaseProgress
    {
        public const byte FormatVersion = 1;
        private const byte M0 = (byte)'H', M1 = (byte)'L', M2 = (byte)'C';

        public string CaseId = "";
        public CaseStage Stage = CaseStage.New;
        /// <summary>Living sessions played to the end (replays from Today count).</summary>
        public int Runs;
        public SortedSet<string> Clues { get; } = new SortedSet<string>(System.StringComparer.Ordinal);
        public List<string> Interventions { get; } = new List<string>();
        public string? OutcomeId;
        public SortedSet<string> Files { get; } = new SortedSet<string>(System.StringComparer.Ordinal);
        /// <summary>A <see cref="StorySnapshot"/> to resume a session from (the Today -> Deadline save point), or null.</summary>
        public byte[]? Resume;

        public CaseProgress() { }
        public CaseProgress(string caseId) { CaseId = caseId; }

        public CaseProgress Clone()
        {
            var c = new CaseProgress(CaseId) { Stage = Stage, Runs = Runs, OutcomeId = OutcomeId, Resume = Resume };
            foreach (var x in Clues) c.Clues.Add(x);
            c.Interventions.AddRange(Interventions);
            foreach (var x in Files) c.Files.Add(x);
            return c;
        }

        public byte[] Save()
        {
            var w = new StateWriter(512);
            Write(w, includeResume: true);
            return w.ToArray();
        }

        internal void Write(StateWriter w, bool includeResume)
        {
            w.Byte(M0); w.Byte(M1); w.Byte(M2); w.Byte(FormatVersion);
            w.Str(CaseId);
            w.Byte((byte)Stage);
            w.Int(Runs);
            w.SortedSet(Clues);
            w.VarU((ulong)Interventions.Count);
            foreach (var i in Interventions) w.Str(i);
            w.Str(OutcomeId);
            w.SortedSet(Files);
            var resume = includeResume ? Resume : null;
            w.VarU(resume == null ? 0UL : (ulong)resume.Length);
            if (resume != null) w.Bytes(resume, 0, resume.Length);
        }

        public static CaseProgress Load(byte[] data)
        {
            var r = new StateReader();
            r.Begin(data, 0, data.Length);
            return Read(r);
        }

        internal static CaseProgress Read(StateReader r)
        {
            if (r.Remaining < 4 || r.Byte() != M0 || r.Byte() != M1 || r.Byte() != M2) throw new StateException("not a case save");
            byte v = r.Byte();
            if (v != FormatVersion) throw new StateException($"case save format {v}, this build reads {FormatVersion}");
            var p = new CaseProgress(r.StrNotNull());
            byte stage = r.Byte();
            if (stage > (byte)CaseStage.Finished) throw new StateException("bad case stage " + stage);
            p.Stage = (CaseStage)stage;
            p.Runs = r.Int();
            for (int n = r.Count(4096); n > 0; n--) p.Clues.Add(r.StrNotNull());
            for (int n = r.Count(4096); n > 0; n--) p.Interventions.Add(r.StrNotNull());
            p.OutcomeId = r.Str();
            for (int n = r.Count(4096); n > 0; n--) p.Files.Add(r.StrNotNull());
            int len = r.Count(1 << 24);
            if (len > 0)
            {
                if (r.Remaining < len) throw new StateException("truncated resume snapshot");
                var bytes = new byte[len];
                for (int i = 0; i < len; i++) bytes[i] = r.Byte();
                p.Resume = bytes;
            }
            return p;
        }
    }
}
