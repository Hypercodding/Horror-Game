using System.Collections.Generic;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;

namespace HollowLaws.Sim.Model
{
    /// <summary>Left: the person left the match for good and nobody took their Warden over (friends only, no AI fill):
    /// the Warden is gone from the world. Appended last so the byte values of the others never change.</summary>
    public enum LifeState { Healthy, Injured, Downed, Echo, Escaped, Left }

    public enum EntityState
    {
        Dormant, Idle, Patrol, Investigate, Sense, Stalk, Ambush, Chase,
        Attack, Search, LoseTarget, Reposition, Retreat, Recover,
        /// <summary>The Echo wears a Warden: it walks a stretch of route that Warden really walked (appended: byte values kept).</summary>
        Imitate
    }

    /// <summary>One tick of a human player's input. Voice is a level 0..1 or a keyword flag only (CLAUDE.md rule 5).</summary>
    public struct PlayerInput
    {
        public Vec2 Pos;
        public float Facing;
        public bool Sprinting;
        public bool Crouching;
        public float VoiceLevel;
        public bool SaidName;
        /// <summary>
        /// Ticks since this player's previous input reached the sim (online: packets bunch and gap). The speed clamp
        /// allows that many ticks of travel, so a late packet does not leave the player behind. 0 or 1: one tick.
        /// </summary>
        public int Ticks;
    }

    public sealed class Player
    {
        public string Id { get; }
        public int Index { get; }
        public Vec2 Pos;
        public Vec2 PrevPos;
        /// <summary>View direction in radians. Sent as input in multiplayer (observation Laws use it).</summary>
        public float Facing;
        public bool FlashlightOn = true;
        public string? Holding;
        /// <summary>0..1 loudness of the player's voice this tick (never audio).</summary>
        public float VoiceLevel;
        public int SaidNameTick = -1;
        public LifeState Life = LifeState.Healthy;
        public bool Invulnerable;
        public string? HiddenIn;
        public bool IsBot;
        /// <summary>
        /// A human whose app went to the background (or lost its connection): the Warden is out of play (nobody drives
        /// it, she ignores it) and the seat is held until <see cref="AwayUntilTick"/>. Inputs are ignored while away.
        /// </summary>
        public bool Away;
        public int AwayUntilTick = -1;
        public bool Sprinting;
        public bool Crouching;
        /// <summary>Seconds of sprint left (players cannot outrun the entity forever).</summary>
        public float Stamina = MaxStamina;
        /// <summary>Ran out of stamina and has not yet recovered enough to sprint (Rules.Stamina).</summary>
        public bool Exhausted;
        public const float MaxStamina = 6f;
        public List<string> Inventory { get; } = new List<string>();
        /// <summary>Salt lines left in the pouch taken from a salt bin (Match.UseCounter).</summary>
        public int SaltLeft;
        public int BleedOutTicks;
        public int Downs;
        public int ProtectedUntilTick;
        public int ReviveProgressTicks;
        /// <summary>A survivable hit staggered them: no movement until this tick.</summary>
        public int StunnedUntilTick;
        /// <summary>Alone and taken: they wake at the entry at this tick (-1: not waking).</summary>
        public int WakeAtTick = -1;
        public int WakeUpsLeft;
        public HashSet<string> VisitedRooms { get; } = new HashSet<string>();

        public Player(string id, int index) { Id = id; Index = index; }

        /// <summary>In play and on their feet. A Warden that is away (disconnected) is out of play.</summary>
        public bool Active => !Away && (Life == LifeState.Healthy || Life == LifeState.Injured);
        /// <summary>In the building as far as she is concerned (away, escaped, echoes and the departed are not).</summary>
        public bool Present => !Away && Life != LifeState.Escaped && Life != LifeState.Echo && Life != LifeState.Left;
        public bool Moved => Vec2.Distance(Pos, PrevPos) > 0.01f;
    }

    /// <summary>What the entity believes about one player. Beliefs can be wrong.</summary>
    public sealed class Memory
    {
        public Vec2 LastSeenPos;
        public int LastSeenTick = -100000;
        public Vec2 LastHeardPos;
        public int LastHeardTick = -100000;
        public float LastHeardLoudness;
        public bool SeenNow;
    }

    public sealed class Entity
    {
        public BodyDef Body { get; }
        public Vec2 Pos;
        public Vec2 StartPos;
        public float Facing;
        public EntityState State = EntityState.Idle;
        public int StateEnteredTick;
        public string? TargetId;
        public int TargetSinceTick;
        public Dictionary<string, Memory> Memory { get; } = new Dictionary<string, Memory>();
        public Dictionary<string, float> Suspicion { get; } = new Dictionary<string, float>();
        public HashSet<string> EverSpotted { get; } = new HashSet<string>();
        public List<Vec2>? Path;
        public Vec2? Goal;
        public string? ForcedGoalRoom;
        public bool HoldPosition;
        public float ChaseSpeedBonus;
        public AttackDef? CurrentAttack;
        public int AttackResolveTick;
        public int StateUntilTick;
        public Dictionary<string, int> CooldownUntil { get; } = new Dictionary<string, int>();
        public bool Disguised;
        public int IdleSinceTick;
        public Vec2 SearchCenter;
        public float SearchRadius = 8f;
        public string? LastChasedId;
        public int LastChaseEndTick = -100000;
        public int LastWindupTick = -100000;
        public bool Bound;
        public HashSet<string> Unlocked { get; } = new HashSet<string>();
        /// <summary>Hiding places she saw someone go into: she will come and open them.</summary>
        public HashSet<string> SawHide { get; } = new HashSet<string>();

        // ---- the Echo inside the building's structure (EntityBrain.Structure.cs)
        /// <summary>Per waypoint of <see cref="Path"/>: the index (WorldMap.AllLinkEdges) of the shaft it enters there, or -1.</summary>
        public List<int> PathEdges { get; } = new List<int>();
        /// <summary>The shaft it is travelling (WorldMap.AllLinkEdges index), or -1: out in the rooms.</summary>
        public int ShaftEdge = -1;
        public int ShaftTick;
        public int ShaftTicks;
        /// <summary>Knocking at the hatch it will come out of: it comes out at this tick (-1: still travelling).</summary>
        public int EmergeAtTick = -1;
        public int NextShaftSoundTick;
        /// <summary>The last tick it was refused a way out of a shaft (a Law shut the room): echo_turned_back.</summary>
        public int TurnedBackTick = -100000;
        public bool InStructure => ShaftEdge >= 0;

        // ---- the imitation (EntityBrain.Imitation.cs)
        /// <summary>The Warden it wears, or null.</summary>
        public string? ImitatingId;
        /// <summary>The recorded window it repeats (match ticks of the recording) and where the replay is.</summary>
        public int ImitFromTick, ImitToTick, ImitClock;
        public int ImitationsDone;
        /// <summary>Recorded voice bursts already replayed (count), and whether the first one was said twice (the tell).</summary>
        public int ImitBursts;

        public Entity(BodyDef body) { Body = body; }

        public Memory MemoryOf(string playerId)
        {
            if (!Memory.TryGetValue(playerId, out var m)) Memory[playerId] = m = new Memory();
            return m;
        }

        public bool Ready(string key, int tick) => !CooldownUntil.TryGetValue(key, out var t) || tick >= t;
    }

    public sealed class Noise
    {
        public Vec2 Pos;
        public float Loudness;
        public string Category = "";
        public string? SourcePlayer;
        public int Tick;
    }

    public sealed class SimEvent
    {
        public int Tick;
        public string Kind = "";
        public string? Actor;
        public string? Detail;
        public override string ToString() => $"{Tick,5} {Kind,-18} {Actor,-10} {Detail}";
    }
}
