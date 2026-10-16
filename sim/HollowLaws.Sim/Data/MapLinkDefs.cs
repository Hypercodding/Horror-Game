using System.Collections.Generic;

namespace HollowLaws.Sim.Data
{
    // Map data for buildings with more than stairs (Harrow Court, data/maps/harrow_court.yaml; schemas/map_meta.schema.json).

    /// <summary>A vertical link that is not a door: a lift, a dumbwaiter, a rubbish chute, a wall cavity. Its nodes are
    /// openings on room walls; a walker may go from one to another when it is listed at both, both open and the
    /// link allows the direction (World/WorldMap.Links.cs).</summary>
    public sealed class LinkDef
    {
        public string Id { get; set; } = "";
        /// <summary>lift | dumbwaiter | chute | cavity</summary>
        public string Kind { get; set; } = "";
        public string? Name { get; set; }
        /// <summary>[x0, y0, x1, y1] of the shaft (for the scene).</summary>
        public List<float>? Shaft { get; set; }
        /// <summary>"down" or "up": the only direction it can be travelled; null both ways.</summary>
        public string? OneWay { get; set; }
        public LiftCarDef? Car { get; set; }
        public string? Note { get; set; }
        public List<LinkNodeDef> Nodes { get; set; } = new List<LinkNodeDef>();
    }

    public sealed class LinkNodeDef
    {
        public string Id { get; set; } = "";
        public string Room { get; set; } = "";
        public List<float> Pos { get; set; } = new List<float>();
        /// <summary>Who may use this opening; null or empty: everyone.</summary>
        public List<string>? Walkers { get; set; }
        /// <summary>False: painted shut, the shaft passes it by.</summary>
        public bool Openable { get; set; } = true;
        /// <summary>A lift stop's landing gate (open only while the car stands here).</summary>
        public string? Gate { get; set; }
    }

    public sealed class LiftCarDef
    {
        /// <summary>Node id of the stop the car starts at.</summary>
        public string Start { get; set; } = "";
        public float SpeedMps { get; set; } = 0.4f;
        public float GateS { get; set; } = 1.5f;
        public float DwellS { get; set; } = 5f;
    }

    /// <summary>A stair flight for the scene builder: box [x0, y0, x1, y1], climbing From..To metres above its floor.</summary>
    public sealed class FlightDef
    {
        public string Id { get; set; } = "";
        public int Floor { get; set; }
        public List<float> Box { get; set; } = new List<float>();
        public float From { get; set; }
        public float To { get; set; }
        public string Climbs { get; set; } = "north";
    }

    public sealed class LandingDef
    {
        public string Id { get; set; } = "";
        public int Floor { get; set; }
        public List<float> Box { get; set; } = new List<float>();
        public float Height { get; set; }
    }

    public sealed class ExitDef
    {
        public string Id { get; set; } = "";
        public string Room { get; set; } = "";
        public List<float> Pos { get; set; } = new List<float>();
        public float Width { get; set; } = 1f;
        public string? Note { get; set; }
    }

    /// <summary>A version of the map (Tomorrow's Files: state.today, state.tomorrow).</summary>
    public sealed class MapStateDef
    {
        public string Id { get; set; } = "";
        public string? Name { get; set; }
        /// <summary>"on": rooms use their light levels; "off": dark except DimRooms.</summary>
        public string Lights { get; set; } = "on";
        public List<string> DimRooms { get; set; } = new List<string>();
        /// <summary>Two adjacent lift stops (node ids) the car hangs between, or empty.</summary>
        public List<string> LiftStuckBetween { get; set; } = new List<string>();
        public List<string> TapedDoors { get; set; } = new List<string>();
        public List<string> LockedDoors { get; set; } = new List<string>();
    }
}
