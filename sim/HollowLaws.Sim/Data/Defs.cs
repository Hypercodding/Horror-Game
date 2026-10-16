using System.Collections.Generic;

namespace HollowLaws.Sim.Data
{
    // Plain data classes mirroring schemas/*.schema.json. Loaded by ContentLoader.
    // Property names map from snake_case YAML keys.

    public sealed class TellsDef
    {
        public string? Audio { get; set; }
        public string? Visual { get; set; }
        public string? Haptic { get; set; }
    }

    public sealed class CounterplayDef
    {
        public string Channel { get; set; } = "";
        public string Text { get; set; } = "";
    }

    public sealed class ClueDef
    {
        public string Id { get; set; } = "";
        public string Type { get; set; } = "";
        public string? Instrument { get; set; }
        public float Strength { get; set; }
        public bool LoneOnly { get; set; }
        public string Text { get; set; } = "";
    }

    public sealed class ConflictDef
    {
        public string Law { get; set; } = "";
        public string Reason { get; set; } = "";
    }

    public sealed class LawDef
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Summary { get; set; }
        /// <summary>How a Warden tests a hunch about this Law (shown on its clues).</summary>
        public string? TestHint { get; set; }
        public string Module { get; set; } = "";
        public string Visibility { get; set; } = "either";
        public List<string> Tags { get; set; } = new List<string>();
        public List<string> Hooks { get; set; } = new List<string>();
        public Dictionary<string, object> Params { get; set; } = new Dictionary<string, object>();
        public TellsDef Tells { get; set; } = new TellsDef();
        public List<string> SuppressesTells { get; set; } = new List<string>();
        public string? SilencesSense { get; set; }
        public string Cost { get; set; } = "";
        public List<CounterplayDef> Counterplay { get; set; } = new List<CounterplayDef>();
        public List<string> CancelsChannels { get; set; } = new List<string>();
        public List<ClueDef> Clues { get; set; } = new List<ClueDef>();
        public List<string> BindingComponents { get; set; } = new List<string>();
        public Dictionary<string, int> MapRequires { get; set; } = new Dictionary<string, int>();
        /// <summary>Fixtures a Tomorrow's Files case must place for this Law (clock, mirror, safelight: count).</summary>
        public Dictionary<string, int> FixturesRequire { get; set; } = new Dictionary<string, int>();
        public List<ConflictDef> Conflicts { get; set; } = new List<ConflictDef>();
        public string? LateTell { get; set; }
        public List<ScenarioDef> Tests { get; set; } = new List<ScenarioDef>();
        public string? Notes { get; set; }

        public bool CanBeHidden => Visibility == "hidden_late" || Visibility == "either";
        public bool CanBeVisible => Visibility == "discoverable" || Visibility == "either";

        public float P(string key, float fallback)
        {
            if (Params != null && Params.TryGetValue(key, out var v) && v != null &&
                float.TryParse(v.ToString(), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var f))
                return f;
            return fallback;
        }
    }

    public sealed class ConeDef
    {
        public float HalfAngleDeg { get; set; }
        public float RangeM { get; set; }
        public float Rate { get; set; }
    }

    public sealed class SensesDef
    {
        public float CloseRadiusM { get; set; } = 2f;
        public ConeDef Focused { get; set; } = new ConeDef();
        public ConeDef Peripheral { get; set; } = new ConeDef();
        public float HearingRangeM { get; set; } = 25f;
        public float DoorOcclusionDb { get; set; } = 6f;
        public float MemoryS { get; set; } = 20f;
        public float StalkFromM { get; set; } = 9f;
        public float StalkMaxS { get; set; } = 5f;
        public float SearchS { get; set; } = 8f;
    }

    public sealed class SpeedsDef
    {
        public float Patrol { get; set; }
        public float Investigate { get; set; }
        public float Chase { get; set; }
        public float ChaseRampPerS { get; set; }
        public float ChaseMax { get; set; }
    }

    public sealed class AttackDef
    {
        public string Id { get; set; } = "";
        public float WindupS { get; set; }
        public float RangeM { get; set; }
        public string Effect { get; set; } = "down";
        public float CooldownS { get; set; }
        public float StunS { get; set; }
    }

    public sealed class BodyTellsDef
    {
        public string FarAudio { get; set; } = "";
        public string NearAudio { get; set; } = "";
        public string ChaseAudio { get; set; } = "";
        public string ChaseVisual { get; set; } = "";
        public string? ApproachVisual { get; set; }
    }

    public sealed class BodyDef
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public SpeedsDef Speeds { get; set; } = new SpeedsDef();
        public SensesDef Senses { get; set; } = new SensesDef();
        public List<AttackDef> Attacks { get; set; } = new List<AttackDef>();
        public float RecoverS { get; set; } = 3f;
        public bool CanUseBackstage { get; set; }
        public BodyTellsDef Tells { get; set; } = new BodyTellsDef();
        public List<string> LawPool { get; set; } = new List<string>();
        public List<string> Animations { get; set; } = new List<string>();
        /// <summary>"walk" (doors and stairs, like the Matron) or "structure": shafts between floors, never stairs (the Echo).</summary>
        public string Moves { get; set; } = "walk";
        public StructureDef? Structure { get; set; }
        public ImitationDef? Imitation { get; set; }
    }

    public sealed class ItemDef
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Kind { get; set; } = "component";
        public string? Description { get; set; }
        public int Uses { get; set; } = 1;
        public float NoiseOnUse { get; set; }
        public float LightRadiusM { get; set; }
        public string Spawn { get; set; } = "socket";
    }

    public sealed class HideDef
    {
        public string Id { get; set; } = "";
        public string Type { get; set; } = "";
        public List<float> Pos { get; set; } = new List<float>();
    }

    public sealed class RoomDef
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public int Floor { get; set; }
        public List<float> Rect { get; set; } = new List<float>();
        public string Kind { get; set; } = "room";
        public string? Wing { get; set; }
        public string Light { get; set; } = "dim";
        public bool LairCandidate { get; set; }
        public Dictionary<string, int> Features { get; set; } = new Dictionary<string, int>();
        public List<HideDef> Hides { get; set; } = new List<HideDef>();
        public int ClueSockets { get; set; }
        public int ComponentSockets { get; set; }
        /// <summary>Open air (a roof): no walls between outdoor rooms, no ceiling.</summary>
        public bool Outdoor { get; set; }
    }

    public sealed class DoorDef
    {
        public string Id { get; set; } = "";
        public string A { get; set; } = "";
        public string B { get; set; } = "";
        public List<float> Pos { get; set; } = new List<float>();
        public string Kind { get; set; } = "door";
        public bool StartsLocked { get; set; }
        public bool SaltSocket { get; set; }
        public string? WaterChannel { get; set; }
        /// <summary>The door's point on room B's side when it differs from Pos (a dog-leg stair: the lower flight's top and
        /// the upper flight's start, across the half landing). Null: Pos on both sides.</summary>
        public List<float>? PosB { get; set; }
        /// <summary>Who may pass ("player", "person", "echo"); null or empty: everyone.</summary>
        public List<string>? Walkers { get; set; }
        /// <summary>Metres walked between Pos and PosB that neither floor shows (a dog-leg's slopes and half landing);
        /// null: 4 m for stairs, 0 for doors (the old flat price).</summary>
        public float? TravelM { get; set; }
    }

    public sealed class ValveDef
    {
        public string Id { get; set; } = "";
        public string Room { get; set; } = "";
        public bool DefaultOn { get; set; }
    }

    /// <summary>
    /// What stands on a map's floors (beds, tubs, desks, shelves...), as footprints [floor, x0, y0, x1, y1] in sim metres.
    /// Generated by the scene builder from the dressed scene (data/obstacles/); walkers steer around them.
    /// </summary>
    public sealed class ObstacleSetDef
    {
        public string Id { get; set; } = "";
        public string Map { get; set; } = "";
        public List<List<float>> Boxes { get; set; } = new List<List<float>>();
    }

    public sealed class MapDef
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public string EntryRoom { get; set; } = "";
        public string HubRoom { get; set; } = "";
        public string EscapeRoom { get; set; } = "";
        public List<RoomDef> Rooms { get; set; } = new List<RoomDef>();
        public List<DoorDef> Doors { get; set; } = new List<DoorDef>();
        public List<ValveDef> Valves { get; set; } = new List<ValveDef>();
        /// <summary>Built structure the room rectangles cannot show (stair rails, a stair hole in a floor): nobody walks
        /// through it or stands in it. Unlike data/obstacles (furniture, generated from the scene) these are authored with
        /// the map, and the scene builds them from the same numbers.</summary>
        public List<SolidDef> Solids { get; set; } = new List<SolidDef>();
        public Dictionary<string, object>? VoiceOcclusion { get; set; }
        /// <summary>Floor-to-floor height in metres for the scene (Unity puts floor f at y = f * storey). The sim's own
        /// Vec2.FloorHeight only weighs distances and stays 4 m.</summary>
        public float StoreyHeightM { get; set; } = 4f;
        /// <summary>Vertical links that are not doors (MapLinkDefs.cs): lift, dumbwaiter, chute, wall cavity.</summary>
        public List<LinkDef> Links { get; set; } = new List<LinkDef>();
        public List<FlightDef> Flights { get; set; } = new List<FlightDef>();
        public List<LandingDef> Landings { get; set; } = new List<LandingDef>();
        public List<ExitDef> Exits { get; set; } = new List<ExitDef>();
        public List<MapStateDef> States { get; set; } = new List<MapStateDef>();
    }

    public sealed class SolidDef
    {
        public string Id { get; set; } = "";
        public int Floor { get; set; }
        /// <summary>[x0, y0, x1, y1] in sim metres.</summary>
        public List<float> Box { get; set; } = new List<float>();
        public string? Note { get; set; }
    }

    public sealed class PacingDef
    {
        public float PeakThreshold { get; set; } = 0.7f;
        public List<float> SustainPeakS { get; set; } = new List<float> { 3, 5 };
        public float RelaxMinS { get; set; } = 30;
        public float RelaxMaxS { get; set; } = 45;
        public float IntensityDecayPerS { get; set; } = 0.04f;
    }

    public sealed class MenaceDef
    {
        public float Cap { get; set; } = 10;
        public float GainNearPerS { get; set; } = 0.6f;
        public float GainLosPerS { get; set; } = 0.9f;
        public float DecayPerS { get; set; } = 0.25f;
        public float NearDistanceM { get; set; } = 12;
    }

    public sealed class UnlockDef
    {
        public string Behaviour { get; set; } = "";
        public string After { get; set; } = "";
    }

    public sealed class TimelineDef
    {
        public float SafeUntilS { get; set; } = 45;
        public float HiddenLawRevealS { get; set; } = 600;
        public float FinaleFromS { get; set; } = 660;
        public float OvertimeFromS { get; set; } = 900;
    }

    public sealed class DirectorDef
    {
        public string Id { get; set; } = "";
        public float MatchLengthS { get; set; } = 900;
        public PacingDef Pacing { get; set; } = new PacingDef();
        public MenaceDef Menace { get; set; } = new MenaceDef();
        public List<string> EventDeck { get; set; } = new List<string>();
        public IncidentRulesDef Incidents { get; set; } = new IncidentRulesDef();
        public List<UnlockDef> Unlocks { get; set; } = new List<UnlockDef>();
        public TimelineDef Timeline { get; set; } = new TimelineDef();
        public int SoloWakeUps { get; set; }
    }

    /// <summary>Sudden incidents (research/29): rare, never repeated, always with a consequence.</summary>
    public sealed class IncidentRulesDef
    {
        public int MaxPerMatch { get; set; }
        public float FirstAfterS { get; set; } = 120;
        public float MinGapS { get; set; } = 75;
        public float QuietAfterWindupS { get; set; } = 8;
        public List<IncidentDef> Deck { get; set; } = new List<IncidentDef>();
    }

    public sealed class IncidentDef
    {
        public string Id { get; set; } = "";
        /// <summary>draws_her (a real sound she may hear), light_off (the room goes dark), radio_burst (a Warden's own radio betrays them).</summary>
        public string Consequence { get; set; } = "";
        public float Loudness { get; set; } = 0.8f;
        /// <summary>Map feature the room must have (e.g. pa_speaker), or null for any room.</summary>
        public string? NeedsFeature { get; set; }
        /// <summary>Key the Unity presentation layer plays (sound, animation, VFX). The sim never interprets it.</summary>
        public string Presentation { get; set; } = "";
    }

    /// <summary>How Wardens move (data/controller). Noise, visibility and stamina are rules; speeds drive the Unity controller.</summary>
    public sealed class ControllerDef
    {
        public string Id { get; set; } = "controller.default";
        public GaitValues Speeds { get; set; } = new GaitValues { Crouch = 1.5f, Walk = 3f, Sprint = 4f };
        public GaitValues Noise { get; set; } = new GaitValues { Crouch = 0.05f, Walk = 0.15f, Sprint = 0.45f };
        public GaitValues Visibility { get; set; } = new GaitValues { Crouch = 0.6f, Walk = 1f, Sprint = 1f };
        public StaminaDef Stamina { get; set; } = new StaminaDef();
        public TeammateDef Teammates { get; set; } = new TeammateDef();
    }

    /// <summary>How AI teammates move when a person plays with them.</summary>
    public sealed class TeammateDef
    {
        public float SearchSpeed { get; set; } = 1.4f;
        public float SeparationM { get; set; } = 0.8f;
        public float BuddyRangeM { get; set; } = 10f;
    }

    public sealed class GaitValues
    {
        public float Crouch { get; set; }
        public float Walk { get; set; }
        public float Sprint { get; set; }

        public float For(bool crouching, bool sprinting) => sprinting ? Sprint : crouching ? Crouch : Walk;
    }

    public sealed class StaminaDef
    {
        public float MaxS { get; set; } = 6f;
        public float DrainPerS { get; set; } = 1f;
        public float RegenPerS { get; set; } = 0.5f;
        /// <summary>After running out, sprinting is locked until stamina is back to this many seconds.</summary>
        public float RecoverAtS { get; set; } = 1.5f;
    }

    public sealed class PuzzleDef
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public int Players { get; set; } = 1;
        public Dictionary<string, int> Requires { get; set; } = new Dictionary<string, int>();
        public float DurationS { get; set; }
        public float Noise { get; set; }
        public List<string> Steps { get; set; } = new List<string>();
        public string? Reward { get; set; }
    }

    // ---- Law test scenarios ----

    public sealed class ScenarioEntityDef
    {
        public string Room { get; set; } = "";
        public string? State { get; set; }
        public string? Target { get; set; }
        public string? GoalRoom { get; set; }
    }

    public sealed class ScenarioPlayerDef
    {
        public string Id { get; set; } = "";
        public string Room { get; set; } = "";
        public bool WatchingEntity { get; set; }
        public bool Flashlight { get; set; }
        public string? Holding { get; set; }
        public float VoiceLevel { get; set; }
        public bool SaidName { get; set; }
        public bool Downed { get; set; }
    }

    public sealed class ScenarioFeaturesDef
    {
        public List<string> WaterOn { get; set; } = new List<string>();
        public List<string> SaltLines { get; set; } = new List<string>();
        public List<string> CandlesLit { get; set; } = new List<string>();
        public List<string> LightsOff { get; set; } = new List<string>();
        public bool BellRinging { get; set; }
        /// <summary>Rooms with a ticking clock at the centre (the Echo's Laws).</summary>
        public List<string> ClocksTicking { get; set; } = new List<string>();
        /// <summary>Rooms with a mirror at the centre (reflected light 3 m round it).</summary>
        public List<string> Mirrors { get; set; } = new List<string>();
        /// <summary>The victim's route: one echo per room, a few seconds apart, from the first tick.</summary>
        public List<string> VictimRoute { get; set; } = new List<string>();
    }

    public sealed class ScenarioSetupDef
    {
        public ScenarioEntityDef Entity { get; set; } = new ScenarioEntityDef();
        public List<ScenarioPlayerDef> Players { get; set; } = new List<ScenarioPlayerDef>();
        public ScenarioFeaturesDef Features { get; set; } = new ScenarioFeaturesDef();
    }

    public sealed class ScenarioExpectDef
    {
        public bool? EntityMoved { get; set; }
        public string? EntityInRoom { get; set; }
        public string? EntityNotInRoom { get; set; }
        public string? EntityState { get; set; }
        public string? EntityStateNot { get; set; }
        public string? Target { get; set; }
        public bool TargetSpecified { get; set; }
        public string? AbilityFired { get; set; }
        public string? AbilityNotFired { get; set; }
        public string? Spotted { get; set; }
        public string? NotSpotted { get; set; }
        public float? MenaceMultAtLeast { get; set; }
        public string? Hit { get; set; }
    }

    public sealed class ScenarioDef
    {
        public string Name { get; set; } = "";
        public string Map { get; set; } = "map.test_grid";
        public ScenarioSetupDef Setup { get; set; } = new ScenarioSetupDef();
        public int Ticks { get; set; }
        public ScenarioExpectDef Expect { get; set; } = new ScenarioExpectDef();
    }
}
