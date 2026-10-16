using System.Collections.Generic;
using HollowLaws.Sim.State;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// What the desk phone has played (research/31 §8): call ids heard, and voicemails heard per run ("id@run", so the same
    /// outcome reached again on a replay leaves a new message). Saved beside the case saves ("HLD" v1, StateWriter encoding).
    /// </summary>
    public sealed class DeskLog
    {
        public const byte FormatVersion = 1;
        private const byte M0 = (byte)'H', M1 = (byte)'L', M2 = (byte)'D';

        public SortedSet<string> Heard { get; } = new SortedSet<string>(System.StringComparer.Ordinal);

        public bool HasHeard(string key) => Heard.Contains(key);
        public void MarkHeard(string key) { if (!string.IsNullOrEmpty(key)) Heard.Add(key); }

        public byte[] Save()
        {
            var w = new StateWriter(256);
            w.Byte(M0); w.Byte(M1); w.Byte(M2); w.Byte(FormatVersion);
            w.SortedSet(Heard);
            return w.ToArray();
        }

        public static DeskLog Load(byte[]? data)
        {
            var log = new DeskLog();
            if (data == null || data.Length == 0) return log;
            var r = new StateReader();
            r.Begin(data, 0, data.Length);
            if (r.Remaining < 4 || r.Byte() != M0 || r.Byte() != M1 || r.Byte() != M2) throw new StateException("not a desk log");
            byte v = r.Byte();
            if (v != FormatVersion) throw new StateException($"desk log format {v}, this build reads {FormatVersion}");
            for (int n = r.Count(4096); n > 0; n--) log.Heard.Add(r.StrNotNull());
            return log;
        }
    }

    /// <summary>A call the phone can play, with the key it is marked heard under.</summary>
    public struct DeskCall
    {
        public string Key;
        public CallDef Call;
        /// <summary>The outcome that left this voicemail (null for a call).</summary>
        public string? Outcome;
    }

    /// <summary>The evening paper on the desk.</summary>
    public sealed class DeskPaper
    {
        public string Outcome = "";
        public string Headline = "";
        public string? Sub;
        public string? Body;
        public string Photo = "";
        public string? Caption;
        public bool Best;
    }

    /// <summary>
    /// The office's story props, as rules over the case save, the desk log and the case's text (research/31 §4.4, §8):
    /// the phone rings for the opening call before a case is opened, and with the outcome's voicemail after a Deadline;
    /// the voicemail list holds every message left; the paper's headline is the latest outcome's. Text missing from
    /// data/scenarios/*_text.yaml falls back to a placeholder (and the headline to the case YAML's), so the writers' text
    /// drops in without code changes.
    /// </summary>
    public static class CaseDesk
    {
        /// <summary>The call ringing now, or null. Calls of kind "call" ring (in file order) until heard at their `when`:
        /// before_case while the case is unopened, after_tomorrow back from Tomorrow, after_today at the Deadline's save
        /// point; a call with if_clue / unless_clue rings only if that clue was (not) read. Then an outcome's voicemail.</summary>
        public static DeskCall? Ringing(CaseDef c, StoryTextDef? text, CaseProgress? p, DeskLog log)
        {
            var stage = p?.Stage ?? CaseStage.New;
            if (text != null && stage != CaseStage.Finished)
                foreach (var call in text.Calls)
                    if (call.Kind == "call" && RingsAt(call, stage) && Applies(call, p) && !log.HasHeard(call.Id))
                        return new DeskCall { Key = call.Id, Call = call };
            if (p != null && p.Stage == CaseStage.Finished && p.OutcomeId != null)
            {
                var o = FindOutcome(c, p.OutcomeId);
                if (o != null && o.Voicemail.Length > 0)
                {
                    string key = VoicemailKey(o.Voicemail, p.Runs);
                    if (!log.HasHeard(key)) return new DeskCall { Key = key, Call = CallText(text, o.Voicemail, "voicemail"), Outcome = o.Id };
                }
            }
            return null;
        }

        /// <summary>A story call (not a voicemail) is ringing: it is answered before the file opens (BEGIN, CONTINUE).</summary>
        public static bool OpeningPending(CaseDef c, StoryTextDef? text, CaseProgress? p, DeskLog log)
        {
            var r = Ringing(c, text, p, log);
            return r.HasValue && r.Value.Outcome == null;
        }

        private static bool RingsAt(CallDef call, CaseStage stage)
        {
            switch (call.When)
            {
                case "after_tomorrow": return stage == CaseStage.TomorrowDone;
                case "after_today": return stage == CaseStage.TodayDone;
                default: return stage == CaseStage.New;
            }
        }

        private static bool Applies(CallDef call, CaseProgress? p)
        {
            bool read(string id) => p != null && p.Clues.Contains(id);
            if (call.IfClue != null && !read(call.IfClue)) return false;
            if (call.UnlessClue != null && read(call.UnlessClue)) return false;
            return true;
        }

        public static string VoicemailKey(string voicemailId, int run) => voicemailId + "@" + run;

        /// <summary>The machine's messages, newest first: heard calls, then the voicemail of every outcome on file
        /// (the latest run's is the newest).</summary>
        public static List<DeskCall> Messages(CaseDef c, StoryTextDef? text, CaseProgress? p, DeskLog log)
        {
            var list = new List<DeskCall>();
            if (p != null)
            {
                var seen = new HashSet<string>(System.StringComparer.Ordinal);
                if (p.OutcomeId != null)
                {
                    var last = FindOutcome(c, p.OutcomeId);
                    if (last != null && last.Voicemail.Length > 0 && seen.Add(last.Voicemail))
                        list.Add(new DeskCall { Key = VoicemailKey(last.Voicemail, p.Runs), Call = CallText(text, last.Voicemail, "voicemail"), Outcome = last.Id });
                }
                foreach (var oid in p.Files)
                {
                    var o = FindOutcome(c, oid);
                    if (o == null || o.Voicemail.Length == 0 || !seen.Add(o.Voicemail)) continue;
                    list.Add(new DeskCall { Key = o.Voicemail, Call = CallText(text, o.Voicemail, "voicemail"), Outcome = o.Id });
                }
            }
            if (text != null)
                foreach (var call in text.Calls)
                    if (call.Kind == "call" && log.HasHeard(call.Id)) list.Add(new DeskCall { Key = call.Id, Call = call });
            return list;
        }

        /// <summary>The paper after the latest outcome, or null before any (the desk shows an old, unrelated paper).</summary>
        public static DeskPaper? Paper(CaseDef c, StoryTextDef? text, CaseProgress? p)
        {
            if (p == null || p.OutcomeId == null) return null;
            var o = FindOutcome(c, p.OutcomeId);
            if (o == null) return null;
            var t = text?.Paper(o.Id);
            return new DeskPaper
            {
                Outcome = o.Id,
                Headline = t != null && t.Headline.Length > 0 ? t.Headline : o.Headline,
                Sub = t?.Sub,
                Body = t?.Body ?? o.Summary,
                Photo = o.Photo,
                Caption = text?.Photo(o.Id)?.Caption,
                Best = o.Best,
            };
        }

        /// <summary>A call's text, or a placeholder naming the id while the writers' text is not in yet.</summary>
        public static CallDef CallText(StoryTextDef? text, string id, string kind)
        {
            var c = text?.Call(id);
            if (c != null) return c;
            var placeholder = new CallDef { Id = id, Kind = kind, From = "Unknown caller" };
            placeholder.Lines.Add(new CallLineDef { Who = "", Text = "(" + id + ")" });
            return placeholder;
        }

        public static OutcomeDef? FindOutcome(CaseDef c, string id)
        {
            foreach (var o in c.Outcomes) if (o.Id == id) return o;
            return null;
        }
    }
}
