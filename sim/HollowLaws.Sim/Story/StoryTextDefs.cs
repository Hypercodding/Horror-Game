using System.Collections.Generic;

namespace HollowLaws.Sim.Story
{
    // Plain data mirroring schemas/story_text.schema.json (data/scenarios/<case>_text.yaml): the words the office shows
    // for a case (research/31 §4.4, §8): the desk phone's calls and voicemails, the evening paper per outcome and the
    // case photo's caption per outcome. Text only, no rules: CaseDesk decides when each is shown.

    public sealed class StoryTextDef
    {
        /// <summary>scenario_text.&lt;case&gt;, pairing with scenario.&lt;case&gt;.</summary>
        public string Id { get; set; } = "";
        public List<CallDef> Calls { get; set; } = new List<CallDef>();
        public List<PaperDef> Papers { get; set; } = new List<PaperDef>();
        public List<PhotoCaptionDef> Photos { get; set; } = new List<PhotoCaptionDef>();

        /// <summary>The case id this text belongs to (scenario_text.x -> scenario.x).</summary>
        public string CaseId => Id.StartsWith(Prefix, System.StringComparison.Ordinal) ? "scenario." + Id.Substring(Prefix.Length) : Id;
        public const string Prefix = "scenario_text.";

        public CallDef? Call(string? id)
        {
            if (id == null) return null;
            foreach (var c in Calls) if (c.Id == id) return c;
            return null;
        }

        public PaperDef? Paper(string? outcome)
        {
            if (outcome == null) return null;
            foreach (var p in Papers) if (p.Outcome == outcome) return p;
            return null;
        }

        public PhotoCaptionDef? Photo(string? outcome)
        {
            if (outcome == null) return null;
            foreach (var p in Photos) if (p.Outcome == outcome) return p;
            return null;
        }
    }

    /// <summary>A story call. kind "call": rings on the desk phone at its `when` (the opening call before the case).
    /// kind "voicemail": left on the machine after an outcome (an outcome's `voicemail` names it).</summary>
    public sealed class CallDef
    {
        public string Id { get; set; } = "";
        public string Kind { get; set; } = "voicemail";
        /// <summary>kind call: when it rings. before_case (default): before the case is opened; after_tomorrow: back from
        /// Tomorrow, before Today; after_today: at the save point before the Deadline.</summary>
        public string When { get; set; } = "before_case";
        /// <summary>Rings only if this clue was read in Tomorrow (a variant), or only if it was not.</summary>
        public string? IfClue { get; set; }
        public string? UnlessClue { get; set; }
        /// <summary>Who is calling, as the phone shows it ("Unknown caller", "Irene Vale").</summary>
        public string From { get; set; } = "";
        public List<CallLineDef> Lines { get; set; } = new List<CallLineDef>();
    }

    public sealed class CallLineDef
    {
        /// <summary>Stable voice id of a spoken line (the recording is keyed to it); null for a sound or narration.</summary>
        public string? Id { get; set; }
        public string Who { get; set; } = "";
        public string Text { get; set; } = "";
        /// <summary>An optional presentation cue played with the line (sound.footsteps_outside, a pause...).</summary>
        public string? Cue { get; set; }
        /// <summary>Said at this story minute (an engagement's lines in the case data).</summary>
        public string? At { get; set; }
    }

    /// <summary>The evening paper on the desk after an outcome.</summary>
    public sealed class PaperDef
    {
        public string Outcome { get; set; } = "";
        public string Headline { get; set; } = "";
        public string? Sub { get; set; }
        public string? Body { get; set; }
    }

    public sealed class PhotoCaptionDef
    {
        public string Outcome { get; set; } = "";
        public string Caption { get; set; } = "";
    }
}
