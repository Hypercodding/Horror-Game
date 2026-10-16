using System.Collections.Generic;

namespace HollowLaws.Sim.Data
{
    // Data for the Echo (Tomorrow's Files, research/31 §6): how a body travels inside a building's structure, the imitation
    // scare, and the world objects its Laws read (clocks, mirrors, a safelight). Mirrors schemas/body.schema.json and the
    // `fixtures` of a case's tomorrow stage (schemas/story_scenario.schema.json).

    /// <summary>A body that travels the building's shafts (body.moves = "structure"): lift shaft, dumbwaiter, chute, cavity.</summary>
    public sealed class StructureDef
    {
        /// <summary>Metres a second inside a shaft (the link's route cost is the distance travelled).</summary>
        public float ClimbMps { get; set; } = 1.2f;
        /// <summary>Seconds it knocks and rattles at a hatch before it comes out (hard rule: at least 0.6 s).</summary>
        public float EmergeWindupS { get; set; } = 0.9f;
        /// <summary>Seconds between the sounds it makes travelling (cable creak, rope, chute rattle).</summary>
        public float SoundEveryS { get; set; } = 1.5f;
        /// <summary>After this long wandering with nobody in mind it goes to rest in a lair room (the lift pit, the motor room).</summary>
        public float RestAfterS { get; set; } = 75f;
        public float RestS { get; set; } = 20f;
        /// <summary>Hearing through a shaft's walls (multiplier on loudness).</summary>
        public float HearingInShaft { get; set; } = 0.7f;
    }

    /// <summary>
    /// The imitation scare (co-op): once a session the body may "wear" a Warden and walk a stretch of the route that Warden
    /// really walked, at most the recorded pace, with their recorded radio bursts. It can only repeat what was recorded.
    /// </summary>
    public sealed class ImitationDef
    {
        public int PerSession { get; set; } = 1;
        /// <summary>Not before this many seconds into the scene.</summary>
        public float AfterS { get; set; } = 150f;
        /// <summary>How much of each Warden's movement is kept (seconds).</summary>
        public float RecordS { get; set; } = 60f;
        /// <summary>Ticks between recorded samples (20 = 1 s).</summary>
        public int SampleTicks { get; set; } = 10;
        /// <summary>The stretch it repeats was walked at least this long ago (solo: SoloMinAgeS).</summary>
        public float MinAgeS { get; set; } = 15f;
        public float SoloMinAgeS { get; set; } = 35f;
        public float MinLengthS { get; set; } = 6f;
        public float MaxLengthS { get; set; } = 14f;
        /// <summary>How close to a recorded point it must stand to start (it walks the last bit itself).</summary>
        public float StartWithinM { get; set; } = 2.0f;
        /// <summary>A Warden this close drops the mask.</summary>
        public float UnmaskM { get; set; } = 2.5f;
        /// <summary>Co-op: the Warden it wears must be at least this far from it (so the copy is out of place).</summary>
        public float WornFarM { get; set; } = 10f;
        /// <summary>The replay runs this many ticks late against the recording (the "wrong timing" tell).</summary>
        public int LagTicks { get; set; } = 6;
    }

    /// <summary>A world object an Echo Law reads: a clock (it can be wound), a mirror, a darkroom safelight.</summary>
    public sealed class FixtureDef
    {
        public string Id { get; set; } = "";
        /// <summary>clock | mirror | safelight</summary>
        public string Kind { get; set; } = "";
        public string Room { get; set; } = "";
        /// <summary>[x, y] in sim metres on the room's floor; null: the room's centre.</summary>
        public List<float>? Pos { get; set; }
        /// <summary>Mirror: how far in front of it the reflected light reaches. Safelight: unused (the whole room).</summary>
        public float RadiusM { get; set; } = 1.5f;
        /// <summary>Clock: ticking when the scene starts (most stopped at 23:20).</summary>
        public bool Ticking { get; set; }
        /// <summary>Safelight: on when the scene starts.</summary>
        public bool Lit { get; set; }
        public string? Name { get; set; }
    }

    /// <summary>One stop of the victim's last movements (Tomorrow's echoes), in scene ticks.</summary>
    public sealed class RouteStopDef
    {
        public int AtTick { get; set; }
        public string Room { get; set; } = "";
        public string? Cue { get; set; }
    }
}
