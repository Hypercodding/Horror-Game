using System.Collections.Generic;

namespace HollowLaws.Sim.Story
{
    // Plain data mirroring schemas/story_leads.schema.json (data/scenarios/<case>_leads.yaml): Today's notebook. Each lead
    // turns clues found in Tomorrow into something to do in Today, with where and by when; the sim resolves it
    // (StoryMatch.Leads) and nudges a stuck Warden toward the most urgent one (StoryMatch.Hints). The words (title,
    // notes, hints) are presentation; the steps' windows and conditions are rules.

    public sealed class LeadsDef
    {
        public string Id { get; set; } = "";
        /// <summary>The case these leads belong to (scenario.*).</summary>
        public string Case { get; set; } = "";
        public StuckDef Stuck { get; set; } = new StuckDef();
        public List<LeadDef> Leads { get; set; } = new List<LeadDef>();
    }

    /// <summary>When a Warden counts as stuck, and who nudges them.</summary>
    public sealed class StuckDef
    {
        /// <summary>Seconds of play (ticks, never the wall clock) with no progress before the first, gentle nudge.</summary>
        public int AfterS { get; set; } = 120;
        /// <summary>Seconds after a nudge before the next (the second and later ones are direct).</summary>
        public int AgainS { get; set; } = 120;
        /// <summary>At most this many nudges in one stuck spell (progress starts a new spell).</summary>
        public int MaxPerSpell { get; set; } = 4;
        /// <summary>Who gives the nudge (the porter).</summary>
        public string Person { get; set; } = "";
        /// <summary>Within this distance on the same floor he calls out to you himself ("near").</summary>
        public float HearM { get; set; } = 10f;
        /// <summary>Otherwise, while he is in this room, the phone there rings and he calls a message up the stairwell ("phone").</summary>
        public string DeskRoom { get; set; } = "";
        /// <summary>The phone's sound (presentation).</summary>
        public string? PhoneCue { get; set; }
    }

    public sealed class LeadDef
    {
        public string Id { get; set; } = "";
        /// <summary>Any one of these, read in Tomorrow, puts the lead in the notebook.</summary>
        public List<string> Clues { get; set; } = new List<string>();
        /// <summary>Short, for the notebook list (words only).</summary>
        public string Title { get; set; } = "";
        /// <summary>What each found clue means here (words only; shown for the clues you have).</summary>
        public List<LeadNoteDef> Notes { get; set; } = new List<LeadNoteDef>();
        /// <summary>What could be changed (words only).</summary>
        public string Change { get; set; } = "";
        /// <summary>People who can help or get in the way (words only).</summary>
        public List<LeadPersonDef> People { get; set; } = new List<LeadPersonDef>();
        /// <summary>What to do, in order. The lead is done when the last step is; it fails when a step fails.</summary>
        public List<LeadStepDef> Steps { get; set; } = new List<LeadStepDef>();
        /// <summary>The stuck nudges for this lead (empty: never nudged toward, e.g. a lead that may be a trap).</summary>
        public List<HintLineDef> Hints { get; set; } = new List<HintLineDef>();
    }

    public sealed class LeadNoteDef
    {
        public string Clue { get; set; } = "";
        public string Text { get; set; } = "";
    }

    public sealed class LeadPersonDef
    {
        public string Person { get; set; } = "";
        /// <summary>"help" or "obstruct".</summary>
        public string Role { get; set; } = "help";
        public string Note { get; set; } = "";
        /// <summary>Shown only when one of these clues was read (it would say too much otherwise). Empty: always.</summary>
        public List<string> IfClueAny { get; set; } = new List<string>();
    }

    public sealed class LeadStepDef
    {
        /// <summary>Imperative, short: the NEXT line names it ("Lock the dumbwaiter hatch").</summary>
        public string Text { get; set; } = "";
        /// <summary>Where (a room id), and the place in words for the HUD.</summary>
        public string Room { get; set; } = "";
        public string Place { get; set; } = "";
        /// <summary>When it can be done, in order. Before the first: waiting; between two: between; after the last: failed.
        /// Never later than the sim allows (tools/validate checks it against the linked intervention).</summary>
        public List<LeadWindowDef> Windows { get; set; } = new List<LeadWindowDef>();
        /// <summary>The intervention this step is (optional): its window bounds the step's.</summary>
        public string? Intervention { get; set; }
        public LeadDoneDef Done { get; set; } = new LeadDoneDef();
        /// <summary>Any of these flags set: the step has failed (too late in another way).</summary>
        public List<string> FailFlags { get; set; } = new List<string>();
        /// <summary>Said in the notebook (and a toast) when it is done or failed (words only).</summary>
        public string DoneText { get; set; } = "";
        public string FailedText { get; set; } = "";
    }

    public sealed class LeadWindowDef
    {
        /// <summary>Opens at (null: from the start of Today).</summary>
        public string? From { get; set; }
        /// <summary>Closes at (exclusive): after this the window has passed.</summary>
        public string By { get; set; } = "";
        /// <summary>Where, in this window, when not the step's room (Irene: the lobby first, then her flat).</summary>
        public string? Room { get; set; }
        public string? Place { get; set; }
    }

    /// <summary>A step is done when every part given holds (latched: it stays done).</summary>
    public sealed class LeadDoneDef
    {
        public List<string> Flags { get; set; } = new List<string>();
        public Dictionary<string, int> TrustAtLeast { get; set; } = new Dictionary<string, int>();
        /// <summary>Someone has made this intervention.</summary>
        public string? Intervention { get; set; }
    }

    /// <summary>A stuck nudge: source "near" (he says it to you) or "phone" (he passes on a message), level 1 gentle, 2 direct.</summary>
    public sealed class HintLineDef
    {
        public string Id { get; set; } = "";
        public string Source { get; set; } = "near";
        public int Level { get; set; } = 1;
        public string Text { get; set; } = "";
    }
}
