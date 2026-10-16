using System;
using System.Collections.Generic;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim.Laws
{
    /// <summary>
    /// A Law's behaviour. One small module per Law, configured by the Law's YAML params.
    /// The six hook points match research/11_MONSTER_SYSTEM.md section 5.
    /// A Law's rules apply whether or not players have discovered it ("Laws never lie").
    /// </summary>
    public abstract class LawModule
    {
        public LawDef Def { get; private set; } = null!;
        /// <summary>True for the match's hidden third Law.</summary>
        public bool IsHidden { get; internal set; }

        internal void Bind(LawDef def) => Def = def;

        public virtual void Init(Match m) { }

        /// <summary>perception hook: scale how well the entity sees/hears this player.</summary>
        public virtual void ModifyPerception(Match m, Player p, ref float sightMult, ref float hearingMult) { }

        /// <summary>movement_gate hook: return false to forbid any movement this tick.</summary>
        public virtual bool AllowMove(Match m) => true;

        /// <summary>nav_filter hook: return false if the entity may not pass this door now.</summary>
        public virtual bool DoorPassable(Match m, Door door) => true;

        /// <summary>nav_filter hook for a building's shafts (Tomorrow's Files): false if the entity may not use this link edge now.</summary>
        public virtual bool LinkPassable(Match m, LinkEdge edge) => true;

        /// <summary>nav_filter hook: false if the entity may not come into this room now (out of a shaft's opening).</summary>
        public virtual bool CanEnterRoom(Match m, Room room) => true;

        /// <summary>targeting hook: extra score for choosing this player as the target.</summary>
        public virtual float TargetBonus(Match m, Player p) => 0f;

        /// <summary>ability and other per-tick behaviour.</summary>
        public virtual void Tick(Match m) { }

        /// <summary>director hook: multiplier on menace gain.</summary>
        public virtual float MenaceGainMult(Match m) => 1f;

        /// <summary>Extra attack windup in seconds (ability hook).</summary>
        public virtual float ExtraWindupS(Match m) => 0f;

        /// <summary>Bots that know this Law may apply its counter. Return true if the bot acted.</summary>
        public virtual bool BotCounter(Match m, Player bot, bool beingChased) => false;

        /// <summary>Bots fleeing from a known or suspected Law prefer rooms where its counter works.</summary>
        public virtual float FleeRoomBonus(Match m, Room room) => 0f;

        /// <summary>A module with its own memory writes it into snapshots (most Laws keep none).</summary>
        public virtual void WriteState(State.StateWriter w) { }

        /// <summary>Restore what <see cref="WriteState"/> wrote.</summary>
        public virtual void ReadState(State.StateReader r) { }
    }

    public static class LawRegistry
    {
        private static readonly Dictionary<string, Func<LawModule>> Factories = new Dictionary<string, Func<LawModule>>
        {
            ["unobserved_motion"] = () => new UnobservedMotion(),
            ["cannot_cross_running_water"] = () => new CannotCrossRunningWater(),
            ["hunts_last_speaker_of_name"] = () => new HuntsLastSpeakerOfName(),
            ["blind_to_candlelight"] = () => new BlindToCandlelight(),
            ["drawn_to_loudest"] = () => new DrawnToLoudest(),
            ["cannot_cross_salt"] = () => new CannotCrossSalt(),
            ["rearranges_unobserved_beds"] = () => new RearrangesUnobservedBeds(),
            ["bolder_in_darkness"] = () => new BolderInDarkness(),
            ["flees_bell"] = () => new FleesBell(),
            ["mimics_last_voice"] = () => new MimicsLastVoice(),
            ["hides_among_ordinary"] = () => new HidesAmongOrdinary(),
            ["counts_before_striking"] = () => new CountsBeforeStriking(),
            // the Echo's (Tomorrow's Files, research/31 §6): Laws/EchoLaws.cs
            ["cannot_cross_ticking_clock"] = () => new CannotCrossTickingClock(),
            ["repeats_victims_route"] = () => new RepeatsVictimsRoute(),
            ["blind_in_reflected_light"] = () => new BlindInReflectedLight(),
        };

        public static IEnumerable<string> Modules => Factories.Keys;

        public static LawModule Create(LawDef def)
        {
            if (!Factories.TryGetValue(def.Module, out var make))
                throw new InvalidOperationException($"No C# module '{def.Module}' for {def.Id}");
            var mod = make();
            mod.Bind(def);
            return mod;
        }
    }
}
