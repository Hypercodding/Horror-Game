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
        // Nobody can stare forever: after max_stare_s of unbroken watching a Warden blinks for blink_s,
        // and in that moment she may move (unless someone else is watching). Teams must take turns.
        private readonly System.Collections.Generic.Dictionary<string, int> _watchTicks = new System.Collections.Generic.Dictionary<string, int>();

        public override bool AllowMove(Match m)
        {
            float dist = Def.P("observer_max_dist_m", 30), angle = Def.P("observer_max_angle_deg", 35);
            foreach (var p in m.Players)
                if (m.IsWatching(p, dist, angle) && !Blinking(p)) return false;
            return true;
        }

        private bool Blinking(Player p)
        {
            int stare = SimTime.Seconds(Def.P("max_stare_s", 5)), blink = SimTime.Seconds(Def.P("blink_s", 1));
            return _watchTicks.TryGetValue(p.Id, out var t) && t % (stare + blink) >= stare;
        }

        public override float MenaceGainMult(Match m) => Def.P("menace_gain_mult", 0.85f);

        public override void WriteState(State.StateWriter w) => w.SortedMap(_watchTicks);
        public override void ReadState(State.StateReader r) => AI.Bots.ReadMap(r, _watchTicks);

        public override void Tick(Match m)
        {
            float d0 = Def.P("observer_max_dist_m", 30), a0 = Def.P("observer_max_angle_deg", 35);
            foreach (var p in m.Players)
                _watchTicks[p.Id] = m.IsWatching(p, d0, a0) ? (_watchTicks.TryGetValue(p.Id, out var t) ? t + 1 : 1) : 0;

            var s = m.Entity.State;
            if (s == EntityState.Dormant || s == EntityState.Idle || !m.WantsWitness(this)) return;
            float dist = Def.P("observer_max_dist_m", 30), angle = Def.P("observer_max_angle_deg", 35);
            foreach (var p in m.Players)
                if (m.IsWatching(p, dist, angle)) m.Witness(this, p);
        }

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
            // one channel at a time: run the one whose door is nearest her, to cut her off
            var room = m.RoomOf(bot.Pos);
            var pick = m.Map.Doors.Where(d => d.Def.WaterChannel != null && m.Map.Def.Valves.Any(v => v.Id == d.Def.WaterChannel && v.Room == room.Id))
                .OrderBy(d => Vec2.Distance(new Vec2(d.Def.Pos[0], d.Def.Pos[1], m.RoomOf(m.Entity.Pos).Floor), m.Entity.Pos))
                .Select(d => d.Def.WaterChannel!).FirstOrDefault();
            if (pick != null && m.World.OpenValve(pick, SimTime.Seconds(Def.P("channel_duration_s", 60))))
                m.Emit("valve_opened", bot.Id, pick);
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

        public override void Tick(Match m)
        {
            var e = m.Entity;
            if (e.State == EntityState.Dormant || e.State == EntityState.Retreat || !m.WantsWitness(this)) return;
            var focused = e.Body.Senses.Focused;
            foreach (var p in m.Players)
            {
                if (!InCandleGlow(m, p) || !m.SeesEntity(p, focused.RangeM)) continue;
                if (Angles.Delta(Vec2.Heading(e.Pos, p.Pos), e.Facing) <= focused.HalfAngleDeg * Angles.Deg2Rad) m.Witness(this, p);
            }
        }

        public override float FleeRoomBonus(Match m, Room room) => room.Feature("candle_sconce") > 0 ? 8f : 0f;

        private bool InCandleGlow(Match m, Player p)
        {
            // held only while still carried (dropped when downed, left behind when delivered)
            if (p.Holding == "item.candle_stub" && (m.Options.ScenarioMode || m.IsCarrying(p, "item.candle_stub"))) return true;
            var room = m.RoomOf(p.Pos);
            return m.World.CandlesLit.Contains(room.Id) && Vec2.Distance(p.Pos, room.Center) <= Def.P("candle_radius_m", 4);
        }

        public override bool BotCounter(Match m, Player bot, bool beingChased)
        {
            if (!beingChased) return false;
            // a carried stub is lit and held up; the bot keeps running
            if (bot.Holding == null && m.IsCarrying(bot, "item.candle_stub"))
            {
                bot.Holding = "item.candle_stub";
                m.Emit("candle_held", bot.Id);
                return false;
            }
            var room = m.RoomOf(bot.Pos);
            if (room.Feature("candle_sconce") == 0) return false;
            if (m.World.LightCandles(room.Id, SimTime.Seconds(Def.P("candle_burn_s", 60)))) m.Emit("candle_lit", bot.Id, room.Id);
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

        public override void Tick(Match m)
        {
            var e = m.Entity;
            if ((e.State != EntityState.Chase && e.State != EntityState.Investigate) || e.TargetId == null || !m.WantsWitness(this)) return;
            if (m.Tick - e.MemoryOf(e.TargetId).LastHeardTick > SimTime.Seconds(2)) return;
            foreach (var p in m.Players)
                if (p.Id != e.TargetId && m.SeesEntity(p, 10f)) m.Witness(this, p);
        }
    }

    /// <summary>law.cannot_cross_salt — an unbroken salt line seals a doorway.</summary>
    public sealed class CannotCrossSalt : LawModule
    {
        private int _linesLeft;
        public override void Init(Match m) => _linesLeft = (int)Def.P("lines_per_pouch", 3);
        public override void WriteState(State.StateWriter w) => w.Int(_linesLeft);
        public override void ReadState(State.StateReader r) => _linesLeft = r.Int();
        public override bool DoorPassable(Match m, Door door) => !m.World.Salted(door);

        public override bool BotCounter(Match m, Player bot, bool beingChased)
        {
            if (!beingChased || _linesLeft <= 0) return false;
            var room = m.RoomOf(bot.Pos);
            var entityRoom = m.RoomOf(m.Entity.Pos);
            var door = room.Doors.FirstOrDefault(d => d.Def.SaltSocket && d.Other(room) == entityRoom && !m.World.Salted(d));
            if (door == null) return false;
            m.World.LaySalt(door.Id, SimTime.Seconds(Def.P("line_duration_s", 90)));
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
            // beds now block one of the ward's doorways for players for a while, but never one that would shut anyone in
            // (owner 2026-10-15: "unable to get out of room"): every room a Warden could walk to stays reachable, and a
            // doorway someone is standing in is never filled
            var doors = room.Doors.Where(d => !d.Backstage).ToList();
            if (doors.Count > 1)
            {
                int first = m.RngEntity.Next(doors.Count);
                for (int k = 0; k < doors.Count; k++)
                {
                    var blocked = doors[(first + k) % doors.Count];
                    if (!m.CanBlockForPlayers(blocked)) continue;
                    m.World.BlockForPlayers(blocked.Id, SimTime.Seconds(20));
                    break;
                }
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
        public override float FleeRoomBonus(Match m, Room room) => room.Feature("bell") > 0 ? 8f : 0f;

        public override void Tick(Match m)
        {
            var e = m.Entity;
            if (!m.World.BellRinging || e.State == EntityState.Retreat || !e.Ready("ability.flee_bell", m.Tick)) return;
            m.FireAbility("flee_bell");
            m.Brain.OrderRetreat(Def.P("flee_s", 8), "the bell rang");
            foreach (var p in m.Players)
                if (m.SeesEntity(p, 20f)) m.Witness(this, p);
            e.CooldownUntil["ability.flee_bell"] = m.Tick + SimTime.Seconds(Def.P("cooldown_s", 25));
        }

        public override bool BotCounter(Match m, Player bot, bool beingChased)
        {
            if (!beingChased || m.World.BellRinging) return false;
            var room = m.RoomOf(bot.Pos);
            if (room.Feature("bell") == 0 && !m.IsCarrying(bot, "item.bell_clapper")) return false;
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
        public override void WriteState(State.StateWriter w) => w.Int(_disguisedAt);
        public override void ReadState(State.StateReader r) => _disguisedAt = r.Int();

        public override bool AllowMove(Match m) => !m.Entity.Disguised;

        public override void Tick(Match m)
        {
            var e = m.Entity;
            if (e.Disguised)
            {
                bool someoneClose = m.Players.Any(p => p.Active && Vec2.Distance(p.Pos, e.Pos) < 3.5f);
                // the tell: slow breathing from the 'furniture', heard by someone alone in the same room
                if (m.WantsWitness(this))
                {
                    var room = m.RoomOf(e.Pos);
                    foreach (var p in m.Players)
                        if (p.Active && m.RoomOf(p.Pos) == room && Vec2.Distance(p.Pos, e.Pos) <= Def.P("breath_audible_m", 6)) m.Witness(this, p);
                }
                if (someoneClose || e.TargetId != null || m.Tick - _disguisedAt > SimTime.Seconds(Def.P("max_disguise_s", 25)))
                {
                    e.Disguised = false;
                    // it has to move on before it can hide again (otherwise it stands in one room all match)
                    e.IdleSinceTick = m.Tick;
                    e.CooldownUntil["ability.disguise"] = m.Tick + SimTime.Seconds(Def.P("cooldown_s", 30));
                    m.Emit("disguise_dropped", "entity", someoneClose ? "someone came close" : "timed out");
                    if (someoneClose)
                        foreach (var p in m.Players)
                            if (p.Active && Vec2.Distance(p.Pos, e.Pos) < 3.5f) m.Witness(this, p);
                }
                return;
            }
            bool calm = e.TargetId == null && (e.State == EntityState.Idle || e.State == EntityState.Patrol);
            if (calm && e.Ready("ability.disguise", m.Tick) && m.Tick - e.IdleSinceTick >= SimTime.Seconds(Def.P("idle_before_disguise_s", 6)))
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
