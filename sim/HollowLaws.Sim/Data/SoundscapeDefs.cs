using System.Collections.Generic;

namespace HollowLaws.Sim.Data
{
    // A map's sound (data/audio/*.yaml, schemas/soundscape.schema.json): beds per floor and building state, room zones,
    // positional loops, footsteps per surface, the case's sound cues, stage stingers, the office phone. Presentation data
    // only: the sim never reads it for a rule (CLAUDE.md rule 2), and nothing in it places the monster. It lives here so
    // the phone build parses it with the same loader (and IL2CPP keeps it, link.xml) and .NET tests check it.

    public sealed class SoundscapeDef
    {
        public string Id { get; set; } = "";
        public string Map { get; set; } = "";
        /// <summary>The Resources folder the clip names live in ("Echo/x" names a clip in another folder).</summary>
        public string Clips { get; set; } = "";
        public List<AudioBudgetDef> Budgets { get; set; } = new List<AudioBudgetDef>();
        public DuckDef? DuckNearEntity { get; set; }
        public float CrossfadeS { get; set; } = 2f;
        public List<BedDef> Beds { get; set; } = new List<BedDef>();
        public List<ZoneDef> Zones { get; set; } = new List<ZoneDef>();
        public List<EmitterDef> Emitters { get; set; } = new List<EmitterDef>();
        public SurfacesDef Surfaces { get; set; } = new SurfacesDef();
        public List<SoundCueDef> Cues { get; set; } = new List<SoundCueDef>();
        public List<StingerDef> Stingers { get; set; } = new List<StingerDef>();
        public PhoneSoundDef? Phone { get; set; }
    }

    /// <summary>Voices per quality tier: bed layers, positional loops, random one-shots playing at once.</summary>
    public sealed class AudioBudgetDef
    {
        public int Tier { get; set; }
        public int Beds { get; set; } = 2;
        public int Emitters { get; set; } = 2;
        public int Oneshots { get; set; } = 2;
    }

    /// <summary>Life goes quiet when the entity is near (a level, never a position).</summary>
    public sealed class DuckDef
    {
        public float RadiusM { get; set; } = 9f;
        public float To { get; set; } = 0.25f;
        public float FadeS { get; set; } = 2.5f;
    }

    public sealed class LayerDef
    {
        public string Clip { get; set; } = "";
        public float Volume { get; set; } = 1f;
        /// <summary>People's life (Today only): ducks when the entity is near.</summary>
        public bool Life { get; set; }
        /// <summary>Falls quiet when the entity is near (the building holds its breath).</summary>
        public bool Ducks { get; set; }
    }

    public sealed class OneShotDef
    {
        public List<string> Clips { get; set; } = new List<string>();
        /// <summary>[min, max] seconds between two.</summary>
        public List<float> EveryS { get; set; } = new List<float>();
        /// <summary>around | above | below | outside.</summary>
        public string Place { get; set; } = "around";
        public List<float> DistanceM { get; set; } = new List<float>();
        public float Volume { get; set; } = 1f;
        public bool Life { get; set; }
        public bool Ducks { get; set; }
    }

    public sealed class BedDef
    {
        public string Id { get; set; } = "";
        public List<int> Floors { get; set; } = new List<int>();
        public List<string> States { get; set; } = new List<string>();
        /// <summary>Narrows a state to stages (tomorrow, today, deadline); empty: every stage of the state.</summary>
        public List<string> Stages { get; set; } = new List<string>();
        public List<LayerDef> Layers { get; set; } = new List<LayerDef>();
        public List<OneShotDef> Oneshots { get; set; } = new List<OneShotDef>();
    }

    public sealed class ZoneDef
    {
        public string Id { get; set; } = "";
        public List<string> Rooms { get; set; } = new List<string>();
        public List<string> States { get; set; } = new List<string>();
        public List<LayerDef> Layers { get; set; } = new List<LayerDef>();
        public List<OneShotDef> Oneshots { get; set; } = new List<OneShotDef>();
    }

    public sealed class EmitterDef
    {
        public string Id { get; set; } = "";
        public string Clip { get; set; } = "";
        public string Room { get; set; } = "";
        /// <summary>Sim x, y on the room's floor; the room's centre when absent.</summary>
        public List<float> Pos { get; set; } = new List<float>();
        public float HeightM { get; set; } = 1f;
        public float RadiusM { get; set; } = 8f;
        public float Volume { get; set; } = 1f;
        public List<string> States { get; set; } = new List<string>();
        /// <summary>Narrows the states to stages (tomorrow, today, deadline); empty: every stage of them.</summary>
        public List<string> Stages { get; set; } = new List<string>();
    }

    public sealed class SurfacesDef
    {
        public string Default { get; set; } = "lino";
        public List<SurfaceRuleDef> Rules { get; set; } = new List<SurfaceRuleDef>();
        /// <summary>Surface name to its footstep clips.</summary>
        public Dictionary<string, List<string>> Steps { get; set; } = new Dictionary<string, List<string>>();
    }

    public sealed class SurfaceRuleDef
    {
        public string Surface { get; set; } = "";
        public List<int> Floors { get; set; } = new List<int>();
        /// <summary>Room ids, or patterns with one * ("room.*_stair").</summary>
        public List<string> Rooms { get; set; } = new List<string>();
    }

    public sealed class SoundCueDef
    {
        public string Key { get; set; } = "";
        public string Clip { get; set; } = "";
        public string? Room { get; set; }
        public float RadiusM { get; set; } = 20f;
        public float Volume { get; set; } = 1f;
    }

    public sealed class StingerDef
    {
        public string Stage { get; set; } = "";
        public string Clip { get; set; } = "";
        public float Volume { get; set; } = 1f;
    }

    public sealed class PhoneSoundDef
    {
        public string Ring { get; set; } = "";
        public string? CallBed { get; set; }
        public string? VoicemailBed { get; set; }
        public List<PhoneVoiceDef> Voices { get; set; } = new List<PhoneVoiceDef>();
        public List<PhoneCueDef> Cues { get; set; } = new List<PhoneCueDef>();
    }

    public sealed class PhoneVoiceDef
    {
        public string Who { get; set; } = "";
        public List<string> Clips { get; set; } = new List<string>();
    }

    public sealed class PhoneCueDef
    {
        public string Key { get; set; } = "";
        public string Clip { get; set; } = "";
    }
}
