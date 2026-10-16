using System.Collections.Generic;

namespace HollowLaws.Sim.Story
{
    /// <summary>What tomorrow looks like after the Deadline: the outcome and the artefacts the office shows (§4.4).</summary>
    public sealed class OutcomeResult
    {
        public OutcomeDef Def = null!;
        public string Id => Def.Id;
        public bool Best => Def.Best;
        public string Headline => Def.Headline;
        public string Photo => Def.Photo;
        public string Voicemail => Def.Voicemail;
    }

    /// <summary>
    /// The end of the Deadline: the first outcome (in data order) whose flags hold. No coin flips (research/31 §4.3):
    /// the same flags always give the same outcome, and the last outcome is the unconditional fallback.
    /// </summary>
    public static class OutcomeEvaluator
    {
        public static OutcomeResult Evaluate(Scenario s, ICollection<string> flags)
        {
            foreach (var o in s.Def.Outcomes)
                if (Holds(o.Requires, o.BlockedBy, flags)) return new OutcomeResult { Def = o };
            return new OutcomeResult { Def = s.Def.Outcomes[s.Def.Outcomes.Count - 1] };
        }

        /// <summary>Every flag in <paramref name="requires"/> set and none in <paramref name="blockedBy"/>.</summary>
        public static bool Holds(List<string> requires, List<string> blockedBy, ICollection<string> flags)
        {
            for (int i = 0; i < requires.Count; i++) if (!flags.Contains(requires[i])) return false;
            for (int i = 0; i < blockedBy.Count; i++) if (flags.Contains(blockedBy[i])) return false;
            return true;
        }
    }
}
