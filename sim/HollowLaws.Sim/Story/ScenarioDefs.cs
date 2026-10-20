using System.Collections.Generic;

namespace HollowLaws.Sim.Story
{
    // Plain data mirroring schemas/story_scenario.schema.json (data/scenarios/*.yaml). Loaded by ScenarioLoader, then
    // compiled into a Scenario (story times turned into whole ticks, ids into indexes).

    public sealed class CaseDef
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public int CaseNumber { get; set; } = 1;
        public string Map { get; set; } = "";
        public string Victim { get; set; } = "";
        public StagesDef Stages { get; set; } = new StagesDef();
        public List<TruthDef> Truths { get; set; } = new List<TruthDef>();
        public List<StoryClueDef> Clues { get; set; } = new List<StoryClueDef>();
        public List<PersonDef> People { get; set; } = new List<PersonDef>();
        public List<TimelineEventDef> Events { get; set; } = new List<TimelineEventDef>();
        public List<InterventionDef> Interventions { get; set; } = new List<InterventionDef>();
        public List<OutcomeDef> Outcomes { get; set; } = new List<OutcomeDef>();
        // ---- words only (the sim's rules ignore them; the HUD and audio read them)
        /// <summary>What each presentation key is (sound, physics, light), for captions and audio.</summary>
        public List<CueDef> Cues { get; set; } = new List<CueDef>();
        /// <summary>The "understood too much" sequence in Tomorrow, as subtitles.</summary>
        public List<CallLineDef> Understood { get; set; } = new List<CallLineDef>();

        public CueDef? Cue(string? key)
        {
            if (key == null) return null;
            foreach (var c in Cues) if (c.Key == key) return c;
            return null;
        }
    }

    /// <summary>A presentation key's meaning (words only).</summary>
    public sealed class CueDef
    {
        public string Key { get; set; } = "";
        public string Kind { get; set; } = "sound";
        public string? At { get; set; }
        public string Text { get; set; } = "";
    }

    /// <summary>What the player reads on inspecting a clue (words only; its `facts` are checked by the tests).</summary>
    public sealed class ClueDocumentDef
    {
        public string Title { get; set; } = "";
        public string Kind { get; set; } = "object";
        /// <summary>Whose handwriting (a person id), if any.</summary>
        public string? Hand { get; set; }
        public List<string> Lines { get; set; } = new List<string>();
    }

    public sealed class StagesDef
    {
        public TomorrowStageDef Tomorrow { get; set; } = new TomorrowStageDef();
        public LivingStageDef Today { get; set; } = new LivingStageDef();
        public LivingStageDef Deadline { get; set; } = new LivingStageDef();
    }

    public sealed class TomorrowStageDef
    {
        public string? Label { get; set; }
        /// <summary>Time of day for presentation (<see cref="StoryLight"/>); the scene is at night.</summary>
        public string Light { get; set; } = StoryLight.Night;
        public int LengthS { get; set; } = 720;
        public string Body { get; set; } = "body.echo";
        public List<string>? Laws { get; set; }
        public string Director { get; set; } = "director.default";
        public string ExitRoom { get; set; } = "";
        public int UnderstoodAfterKeyClues { get; set; } = 3;
        public List<EchoDef> Echoes { get; set; } = new List<EchoDef>();
        /// <summary>The map's state for the scene (Harrow Court: state.tomorrow); ignored on a map without it.</summary>
        public string? MapState { get; set; }
        /// <summary>The scene's world objects the Echo's Laws read: clocks (stopped at the time of death; wind one), mirrors,
        /// the darkroom safelight.</summary>
        public List<Data.FixtureDef> Fixtures { get; set; } = new List<Data.FixtureDef>();
        /// <summary>"Understood too much": the sounds of someone coming in from the street and up the stairs, timed from the
        /// moment, each in a room (for spatial audio). Sound only: it never places the Echo.</summary>
        public List<UnderstoodSoundDef> UnderstoodSounds { get; set; } = new List<UnderstoodSoundDef>();
        /// <summary>Rooms whose clue sockets hold the Echo's Law clues (where the crew will look); empty: any room.</summary>
        public List<string> LawClueRooms { get; set; } = new List<string>();
    }

    /// <summary>The victim's last movements replayed in tomorrow as sound and small physics (presentation only). The Echo
    /// follows them when the case gives it law.repeats_victims_route.</summary>
    public sealed class EchoDef
    {
        public int AtS { get; set; }
        public string Room { get; set; } = "";
        public string Presentation { get; set; } = "";
        /// <summary>[x, y] where the sound or the moving object is (the kettle, the chair); null: the room's centre.</summary>
        public List<float>? Pos { get; set; }
    }

    public sealed class UnderstoodSoundDef
    {
        public string Cue { get; set; } = "";
        public string Room { get; set; } = "";
        public float AtS { get; set; }
    }

    /// <summary>Today or the Deadline: a span of story time and how many sim ticks one story minute lasts. Today may end
    /// before the Deadline begins (case 1: Today 15:00-18:00, then a time jump to 23:10): the hours between are not played.</summary>
    public sealed class LivingStageDef
    {
        public string? Label { get; set; }
        public string From { get; set; } = "21:00";
        public string To { get; set; } = "23:10";
        public int TicksPerMinute { get; set; } = 100;
        /// <summary>Time of day for presentation (Unity lights the stage by it): one of <see cref="StoryLight"/>'s keys.
        /// Null: derived from the stage's start time. The sim's rules never read it.</summary>
        public string? Light { get; set; }
    }

    /// <summary>The time-of-day keys a stage's <c>light</c> can name (presentation only).</summary>
    public static class StoryLight
    {
        public const string Morning = "morning", Day = "day", Afternoon = "afternoon", Dusk = "dusk", Night = "night";
        public static readonly string[] All = { Morning, Day, Afternoon, Dusk, Night };

        /// <summary>A default for a story minute: 06-11 morning, 11-14 day, 14-18 afternoon, 18-20 dusk, else night.</summary>
        public static string For(int minute)
        {
            int h = minute / 60 % 24;
            return h >= 6 && h < 11 ? Morning : h >= 11 && h < 14 ? Day : h >= 14 && h < 18 ? Afternoon : h >= 18 && h < 20 ? Dusk : Night;
        }
    }

    public sealed class TruthDef
    {
        public string Id { get; set; } = "";
        public string Text { get; set; } = "";
    }

    public sealed class StoryClueDef
    {
        public string Id { get; set; } = "";
        public string Room { get; set; } = "";
        public bool Key { get; set; }
        public List<string> Reveals { get; set; } = new List<string>();
        public string Text { get; set; } = "";
        public ClueDocumentDef? Document { get; set; }
    }

    public sealed class AwarenessDef
    {
        public float SightM { get; set; } = 8f;
        public float HearM { get; set; } = 6f;
        /// <summary>A room this person watches through their door while at home (Mrs Rook's peephole).</summary>
        public string? Peephole { get; set; }
    }

    public sealed class ScheduleEntryDef
    {
        public string From { get; set; } = "";
        public string To { get; set; } = "";
        /// <summary>Where to be, or "offsite" (not in the building).</summary>
        public string? Room { get; set; }
        /// <summary>Rooms walked through in order (the porter's rounds).</summary>
        public List<string>? Route { get; set; }
    }

    public sealed class HuntDef
    {
        public string While { get; set; } = "";
        public string? SeekItem { get; set; }
        public List<string> Route { get; set; } = new List<string>();
        public float CatchM { get; set; } = 1.2f;
        public float Speed { get; set; } = 1.9f;
        public List<string> OnCatchSets { get; set; } = new List<string>();
        public List<string> OnCatchClears { get; set; } = new List<string>();
        /// <summary>When he picks his item up off the floor (a Warden who went away dropped it, D-21), or nobody holds it
        /// when the night ends: flags set and cleared.</summary>
        public List<string> OnRecoverSets { get; set; } = new List<string>();
        public List<string> OnRecoverClears { get; set; } = new List<string>();
        /// <summary>What he calls out while he looks for you, and when he catches someone (words and voice ids only;
        /// presentation decides when they are heard, never the rules).</summary>
        public List<CallLineDef> Says { get; set; } = new List<CallLineDef>();
        public CallLineDef? OnCatchSays { get; set; }
    }

    /// <summary>What a person does when they start to see a player in one of these rooms.</summary>
    public sealed class NoticeRuleDef
    {
        public List<string> Rooms { get; set; } = new List<string>();
        public int Trust { get; set; }
        public List<string> Sets { get; set; } = new List<string>();
        public bool Once { get; set; }
        public int? UnlessTrustAtLeast { get; set; }
        /// <summary>What they say when they notice you (words only), its voice id, and how (never shown).</summary>
        public string? Says { get; set; }
        public string? Id { get; set; }
        public string? Action { get; set; }
    }

    public sealed class DialogueChoiceDef
    {
        public string Id { get; set; } = "";
        public string Text { get; set; } = "";
        public int Trust { get; set; }
        public List<string> Sets { get; set; } = new List<string>();
        /// <summary>What the person answers (words only).</summary>
        public string? Reply { get; set; }
    }

    /// <summary>How a line is played in the scene (presentation only; Unity's StoryActors): they finish what they are doing
    /// before they look up, a face, a glance somewhere first.</summary>
    public sealed class DialogueBeatDef
    {
        public float LookAfterS { get; set; }
        /// <summary>neutral, worried or afraid (null: as they are).</summary>
        public string? Face { get; set; }
        /// <summary>[x, y] on their floor they look at first; null with <see cref="GlanceS"/>: a look about.</summary>
        public List<float>? GlanceAt { get; set; }
        public float GlanceS { get; set; }
    }

    /// <summary>Something a person holds or wears in the scene (presentation only; Unity's StoryProps).</summary>
    public sealed class PersonPropDef
    {
        public string Prop { get; set; } = "";
        /// <summary>hand.L, hand.R or chest (the rig's bone).</summary>
        public string At { get; set; } = "hand.R";
        public string? From { get; set; }
        public string? To { get; set; }
        /// <summary>Shown only in these rooms (empty: anywhere).</summary>
        public List<string> Rooms { get; set; } = new List<string>();
        /// <summary>Never shown in these rooms.</summary>
        public List<string> HideIn { get; set; } = new List<string>();
    }

    public sealed class DialogueNodeDef
    {
        public string Id { get; set; } = "";
        public string Line { get; set; } = "";
        /// <summary>What they are doing as they say it: a hint for the scene and the voice, never shown as text.</summary>
        public string? Action { get; set; }
        /// <summary>The part of <see cref="Action"/> the scene plays (presentation only).</summary>
        public DialogueBeatDef? Beat { get; set; }
        public string? From { get; set; }
        public string? To { get; set; }
        public int? MinTrust { get; set; }
        public List<string> Requires { get; set; } = new List<string>();
        public List<string> BlockedBy { get; set; } = new List<string>();
        public List<DialogueChoiceDef> Choices { get; set; } = new List<DialogueChoiceDef>();
    }

    public sealed class PersonDef
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Role { get; set; } = "";
        public string Home { get; set; } = "";
        public string StartRoom { get; set; } = "";
        public int Trust { get; set; }
        public float Speed { get; set; } = 1.4f;
        public AwarenessDef Awareness { get; set; } = new AwarenessDef();
        public List<ScheduleEntryDef> Schedule { get; set; } = new List<ScheduleEntryDef>();
        public HuntDef? Hunt { get; set; }
        public List<NoticeRuleDef> OnNotice { get; set; } = new List<NoticeRuleDef>();
        public List<DialogueNodeDef> Dialogue { get; set; } = new List<DialogueNodeDef>();
        /// <summary>What they hold or wear in the scene (presentation only).</summary>
        public List<PersonPropDef> Props { get; set; } = new List<PersonPropDef>();
    }

    public sealed class MoveDef
    {
        public string Person { get; set; } = "";
        /// <summary>Where the person appears first (comes in at the street door, climbs out of the hatch).</summary>
        public string? From { get; set; }
        public string To { get; set; } = "";
    }

    public sealed class TimelineEventDef
    {
        public string Id { get; set; } = "";
        public string At { get; set; } = "";
        public string? Until { get; set; }
        public string? Actor { get; set; }
        public string? Room { get; set; }
        public List<string> Requires { get; set; } = new List<string>();
        public List<string> BlockedBy { get; set; } = new List<string>();
        public List<string> Sets { get; set; } = new List<string>();
        public List<string> Clears { get; set; } = new List<string>();
        public string? Witness { get; set; }
        public string? Presentation { get; set; }
        public List<MoveDef> Moves { get; set; } = new List<MoveDef>();
    }

    public sealed class InterventionDef
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        /// <summary>act: done once where and when possible. engage: held while the player stays with the person.</summary>
        public string Kind { get; set; } = "act";
        public List<string> Rooms { get; set; } = new List<string>();
        public string From { get; set; } = "";
        public string To { get; set; } = "";
        public string? Person { get; set; }
        public int? MinTrust { get; set; }
        public float RangeM { get; set; } = 3f;
        public List<string> Requires { get; set; } = new List<string>();
        public List<string> BlockedBy { get; set; } = new List<string>();
        public List<string> RequiresPresent { get; set; } = new List<string>();
        public List<string> BlockedIfPresent { get; set; } = new List<string>();
        public List<string> NeedsCluesAny { get; set; } = new List<string>();
        public List<string> Sets { get; set; } = new List<string>();
        public List<string> SetsWhile { get; set; } = new List<string>();
        public string? Gives { get; set; }
        public Dictionary<string, int> SeenTrust { get; set; } = new Dictionary<string, int>();
        /// <summary>Hint for the headless bot: where to go once this is done (out of harm's way).</summary>
        public string? BotAfterRoom { get; set; }
        /// <summary>Said or heard when it happens (words only).</summary>
        public List<CallLineDef> Lines { get; set; } = new List<CallLineDef>();
        /// <summary>An engage's line when it ends before its window does (words only).</summary>
        public CallLineDef? ReleaseLine { get; set; }
    }

    public sealed class OutcomeDef
    {
        public string Id { get; set; } = "";
        public List<string> Requires { get; set; } = new List<string>();
        public List<string> BlockedBy { get; set; } = new List<string>();
        public bool Best { get; set; }
        public string Headline { get; set; } = "";
        public string Photo { get; set; } = "";
        public string Voicemail { get; set; } = "";
        public string Summary { get; set; } = "";
    }
}
