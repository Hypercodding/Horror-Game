using System;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim.Laws
{
    // One small class per Law. Tuning comes from the Law's YAML params via Def.P(...).

    /// <summary>law.unobserved_motion — cannot move while any Warden watches it.</summary>
    public sealed class UnobservedMotion : LawModule
    {
        public override bool AllowMove(Match m) =>
            !m.AnyoneWatching(Def.P("observer_max_dist_m", 30), Def.P("observer_max_angle_deg", 35));

        public override float MenaceGainMult(Match m) => Def.P("menace_gain_mult", 0.85f);

        public override bool BotCounter(Match m, Player bot, bool beingChased)
        {
            if (!beingChased) return false;
            if (!m.Map.LineOfSight(bot.Pos, m.Entity.Pos, m.World.DoorOpenForPlayers)) return false;
            bot.Facing = Vec2.Heading(bot.Pos, m.Entity.Pos); // stand and stare
            return true;
        }
    }

    /// <summary>law.cannot_cross_running_water — doorways with running water are walls.</summary>
    public sealed class CannotCrossRunningWater : LawModule
    {
        public override bool DoorPassable(Match m, Door door) => !m.World.RunningWater(door);

        public override bool BotCounter(Match m, Player bot, bool beingChased)
        {
            var room = m.RoomOf(bot.Pos);
            foreach (var v in m.Map.Def.Valves)
                if (v.Room == room.Id && m.World.ValvesOn.Add(v.Id))
                    m.Emit("valve_opened", bot.Id, v.Id);
            return false;
        }
    }

    /// <summary>law.hunts_last_speaker_of_name — whoever last said its name is the preferred target.</summary>
    public sealed class HuntsLastSpeakerOfName : LawModule
    {
        public override float TargetBonus(Match m, Player p)
        {
            int memory = SimTime.Seconds(Def.P("memory_s", 60));
            var last = m.Players.Where(x => x.SaidNameTick >= 0 && m.Tick - x.SaidNameTick <= memory)
                                .OrderByDescending(x => x.SaidNameTick).FirstOrDefault();
            return last == p ? Def.P("name_bonus", 3f) : 0f;
        }
    }

    /// <summary>law.blind_to_candlelight — invisible to its eyes inside a lit candle's glow.</summary>
    public sealed class BlindToCandlelight : LawModule
    {
        public override void ModifyPerception(Match m, Player p, ref float sightMult, ref float hearingMult)
        {
            if (InCandleGlow(m, p)) sightMult *= Def.P("sight_mult_in_candle", 0f);
        }

        private bool InCandleGlow(Match m, Player p)
        {
            if (p.Holding == "item.candle_stub") return true;
            var room = m.RoomOf(p.Pos);
            return m.World.CandlesLit.Contains(room.Id) && Vec2.Distance(p.Pos, room.Center) <= Def.P("candle_radius_m", 4);
        }

        public override bool BotCounter(Match m, Player bot, bool beingChased)
        {
            if (!beingChased) return false;
            var room = m.RoomOf(bot.Pos);
            if (room.Feature("candle_sconce") == 0) return false;
            if (m.World.CandlesLit.Add(room.Id)) m.Emit("candle_lit", bot.Id, room.Id);
            m.Bots.MoveToward(bot, room.Center, sprint: true);
            return true;
        }
    }

    /// <summary>law.drawn_to_loudest — sharper hearing; noise beats sight.</summary>
    public sealed class DrawnToLoudest : LawModule
    {
        public override void ModifyPerception(Match m, Player p, ref float sightMult, ref float hearingMult) =>
            hearingMult *= Def.P("hearing_mult", 1.5f);

        public override float TargetBonus(Match m, Player p)
        {
            var mem = m.Entity.MemoryOf(p.Id);
            if (m.Tick - mem.LastHeardTick > SimTime.Seconds(3)) return 0f;
            return Def.P("loud_bonus", 2.5f) * Math.Min(1f, mem.LastHeardLoudness * 2f);
        }
    }

    /// <summary>law.cannot_cross_salt — an unbroken salt line seals a doorway.</summary>
    public sealed class CannotCrossSalt : LawModule
    {
        private int _linesLeft;
        public override void Init(Match m) => _linesLeft = (int)Def.P("lines_per_pouch", 3);
        public override bool DoorPassable(Match m, Door door) => !m.World.Salted(door);

        public override bool BotCounter(Match m, Player bot, bool beingChased)
        {
            if (!beingChased || _linesLeft <= 0) return false;
            var room = m.RoomOf(bot.Pos);
            var entityRoom = m.RoomOf(m.Entity.Pos);
            var door = room.Doors.FirstOrDefault(d => d.Def.SaltSocket && d.Other(room) == entityRoom && !m.World.Salted(d));
            if (door == null) return false;
            m.World.SaltLines.Add(door.Id);
            _linesLeft--;
            m.Emit("salt_line", bot.Id, door.Id);
            return false;
        }
    }

    /// <summary>law.rearranges_unobserved_beds — unwatched wards change shape.</summary>
    public sealed class RearrangesUnobservedBeds : LawModule
    {
        public override void Init(Match m) => m.Entity.CooldownUntil["ability.beds"] = SimTime.Seconds(10);

        public override void Tick(Match m)
        {
            var e = m.Entity;
            if (!e.Ready("ability.beds", m.Tick)) return;
            var room = m.RoomOf(e.Pos);
            if (room.Feature("bed") < Def.P("min_beds", 3) || m.RoomObserved(room)) return;
            m.World.BedLayoutVersion[room.Id] = (m.World.BedLayoutVersion.TryGetValue(room.Id, out var v) ? v : 0) + 1;
            // beds now block one of the ward's doorways for players for a while
            var doors = room.Doors.Where(d => !d.Backstage).ToList();
            if (doors.Count > 1)
            {
                var blocked = doors[m.RngEntity.Next(doors.Count)];
                m.World.BlockForPlayers(blocked.Id, SimTime.Seconds(20));
            }
            m.FireAbility("rearrange_beds", room.Id);
            e.CooldownUntil["ability.beds"] = m.Tick + SimTime.Seconds(Def.P("cooldown_s", 45));
        }
    }

    /// <summary>law.bolder_in_darkness — darkness sharpens it and raises menace.</summary>
    public sealed class BolderInDarkness : LawModule
    {
        public override float MenaceGainMult(Match m) =>
            m.World.IsDark(m.RoomOf(m.Entity.Pos)) ? Def.P("menace_gain_mult_dark", 1.3f) : 1f;

        public override void ModifyPerception(Match m, Player p, ref float sightMult, ref float hearingMult)
        {
            if (m.World.IsDark(m.RoomOf(p.Pos))) sightMult *= Def.P("sight_rate_mult_dark", 1.25f);
        }

        public override bool BotCounter(Match m, Player bot, bool beingChased)
        {
            var room = m.RoomOf(bot.Pos);
            if (!beingChased && m.World.LightsOff.Remove(room.Id)) m.Emit("lights_restored", bot.Id, room.Id);
            return false;
        }
    }

    /// <summary>law.flees_bell — the bell drives it away for a few seconds.</summary>
    public sealed class FleesBell : LawModule
    {
        public override void Tick(Match m)
        {
            var e = m.Entity;
            if (!m.World.BellRinging || e.State == EntityState.Retreat || !e.Ready("ability.flee_bell", m.Tick)) return;
            m.FireAbility("flee_bell");
            m.Brain.OrderRetreat(Def.P("flee_s", 8), "the bell rang");
            e.CooldownUntil["ability.flee_bell"] = m.Tick + SimTime.Seconds(Def.P("cooldown_s", 25));
        }

        public override bool BotCounter(Match m, Player bot, bool beingChased)
        {
            if (!beingChased || m.World.BellRinging) return false;
            var room = m.RoomOf(bot.Pos);
            if (room.Feature("bell") == 0 && !bot.Inventory.Contains("item.bell_clapper")) return false;
            m.World.RingBell(SimTime.Seconds(2));
            m.MakeNoise(bot.Pos, 0.9f, "bell", bot.Id);
            m.Emit("bell_rung", bot.Id, room.Id);
            return false;
        }
    }

    /// <summary>
    /// law.mimics_last_voice — plays a synthetic, teammate-like line to lure Wardens.
    /// It only needs to have heard someone talk; player audio is never captured or replayed.
    /// </summary>
    public sealed class MimicsLastVoice : LawModule
    {
        public override void Init(Match m) => m.Entity.CooldownUntil["ability.mimic"] = SimTime.Seconds(10);

        public override void Tick(Match m)
        {
            var e = m.Entity;
            if (!e.Ready("ability.mimic", m.Tick)) return;
            int window = SimTime.Seconds(Def.P("heard_within_s", 20));
            float minLevel = Def.P("min_voice_level", 0.3f);
            var heard = m.Players.FirstOrDefault(p => p.VoiceLevel >= minLevel && m.Tick - e.MemoryOf(p.Id).LastHeardTick <= window);
            if (heard == null) return;
            m.FireAbility("mimic_voice", "synthetic line set " + (Def.Params.TryGetValue("line_set", out var ls) ? ls : "default"));
            m.Bots.OnLure(m.RoomOf(e.Pos));
            e.CooldownUntil["ability.mimic"] = m.Tick + SimTime.Seconds(Def.P("cooldown_s", 30));
        }
    }

    /// <summary>law.hides_among_ordinary — when alone and idle it stands still and passes for furniture.</summary>
    public sealed class HidesAmongOrdinary : LawModule
    {
        private int _disguisedAt;

        public override bool AllowMove(Match m) => !m.Entity.Disguised;

        public override void Tick(Match m)
        {
            var e = m.Entity;
            if (e.Disguised)
            {
                bool someoneClose = m.Players.Any(p => p.Active && Vec2.Distance(p.Pos, e.Pos) < 3.5f);
                if (someoneClose || e.TargetId != null || m.Tick - _disguisedAt > SimTime.Seconds(25))
                {
                    e.Disguised = false;
                    m.Emit("disguise_dropped", "entity", someoneClose ? "someone came close" : "timed out");
                }
                return;
            }
            bool calm = e.TargetId == null && (e.State == EntityState.Idle || e.State == EntityState.Patrol);
            if (calm && m.Tick - e.IdleSinceTick >= SimTime.Seconds(Def.P("idle_before_disguise_s", 6)))
            {
                e.Disguised = true;
                _disguisedAt = m.Tick;
                m.FireAbility("disguise", m.RoomOf(e.Pos).Id);
            }
        }
    }

    /// <summary>law.counts_before_striking — every attack gets a spoken count (longer windup).</summary>
    public sealed class CountsBeforeStriking : LawModule
    {
        public override float ExtraWindupS(Match m) => Def.P("extra_windup_s", 1.5f);

        public override void Tick(Match m)
        {
            var e = m.Entity;
            if (e.State == EntityState.Attack && e.StateEnteredTick == m.Tick - 1)
                m.FireAbility("count_aloud", e.TargetId);
        }
    }
}
