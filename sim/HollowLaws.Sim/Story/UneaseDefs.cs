using System.Collections.Generic;

namespace HollowLaws.Sim.Story
{
    // Plain data mirroring schemas/story_unease.schema.json (data/scenarios/<case>_unease.yaml): the building's scripted
    // unease in Tomorrow. Scheduled by UneaseScheduler; presentation only (the Echo never hears it).

    public sealed class UneaseDef
    {
        public string Id { get; set; } = "";
        public string Case { get; set; } = "";
        public string Stage { get; set; } = "tomorrow";
        public UneaseCurveDef Curve { get; set; } = new UneaseCurveDef();
        public UneaseHoldsDef Holds { get; set; } = new UneaseHoldsDef();
        public UneaseViewDef View { get; set; } = new UneaseViewDef();
        public List<UneaseIncidentDef> Incidents { get; set; } = new List<UneaseIncidentDef>();
    }

    /// <summary>The tension curve: a quiet start, gaps (recovery) between incidents, a shock only after a build-up.</summary>
    public sealed class UneaseCurveDef
    {
        public float QuietStartS { get; set; } = 60f;
        public List<float> GapS { get; set; } = new List<float> { 35f, 65f };
        public List<float>? AfterShockS { get; set; }
        public int BuildBeforeShock { get; set; } = 2;
        public float MinGapS { get; set; } = 20f;
        public float RetryS { get; set; } = 2f;
        public int MaxTotal { get; set; } = 64;
        public bool ShocksAfterUnderstood { get; set; }
    }

    /// <summary>When the building holds its breath (no incident).</summary>
    public sealed class UneaseHoldsDef
    {
        public float EntityNearM { get; set; } = 12f;
        public float AroundEchoS { get; set; } = 6f;
        public float AfterUnderstoodS { get; set; } = 40f;
    }

    /// <summary>Angles from where a Warden looks (their facing), in degrees.</summary>
    public sealed class UneaseViewDef
    {
        public float SeenDeg { get; set; } = 35f;
        public float UnseenDeg { get; set; } = 70f;
        public float BehindDeg { get; set; } = 110f;
    }

    public sealed class UneaseIncidentDef
    {
        public string Id { get; set; } = "";
        public string Presentation { get; set; } = "";
        /// <summary>"unease" or "shock".</summary>
        public string Intensity { get; set; } = "unease";
        public float CooldownS { get; set; }
        public UneaseRandomDef? Random { get; set; }
        public UneaseBeatDef? Beat { get; set; }
        public UneasePlaceDef Place { get; set; } = new UneasePlaceDef();
        /// <summary>Words for an accessibility option (the HUD does not show them).</summary>
        public string? Caption { get; set; }

        public bool Shock => Intensity == "shock";
    }

    public sealed class UneaseRandomDef
    {
        public List<float> WindowS { get; set; } = new List<float>();
        public float Weight { get; set; } = 1f;
    }

    /// <summary>A story beat that arms the incident: entering a room, or reading a clue.</summary>
    public sealed class UneaseBeatDef
    {
        /// <summary>"enter_room" or "read_clue".</summary>
        public string When { get; set; } = "";
        public List<string> Ids { get; set; } = new List<string>();
        public List<float> DelayS { get; set; } = new List<float>();
        public float ExpireS { get; set; } = 30f;
        /// <summary>Rooms the Warden must still be in for it to play (empty: anywhere the place rule allows).</summary>
        public List<string> Within { get; set; } = new List<string>();
    }

    public sealed class UneasePlaceDef
    {
        public string Rule { get; set; } = "";
        public string? Room { get; set; }
        public List<string> Kinds { get; set; } = new List<string>();
        public float MinM { get; set; }
        public float MaxM { get; set; } = 12f;
        /// <summary>"any", "seen", "unseen" or "behind".</summary>
        public string View { get; set; } = "any";
        public float ClearM { get; set; }
        public string? ClockStopped { get; set; }
    }
}
