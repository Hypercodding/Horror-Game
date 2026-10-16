using System;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim.Laws
{
    // The Echo's Laws (Tomorrow's Files, research/31 §6). Like every Law they act whether or not anyone knows them, never
    // move the Echo themselves except where the Law is about where it goes (the victim's route: a goal room, walked at its
    // own speed, through the shafts it may use), and never tell it where anyone is. Fixtures come from the case's scene.

    /// <summary>law.cannot_cross_ticking_clock — a threshold where a clock is ticking is a wall to it (doors and hatches).</summary>
    public sealed class CannotCrossTickingClock : LawModule
    {
        private int _nextRefusalWitness;

        public override bool DoorPassable(Match m, Door door) => !m.World.ClockTickingIn(door.A) && !m.World.ClockTickingIn(door.B);
        public override bool LinkPassable(Match m, LinkEdge edge) => !m.World.ClockTickingIn(edge.From.Room) && !m.World.ClockTickingIn(edge.To.Room);
        public override bool CanEnterRoom(Match m, Room room) => !m.World.ClockTickingIn(room);

        public override void WriteState(State.StateWriter w) => w.Int(_nextRefusalWitness);
        public override void ReadState(State.StateReader r) => _nextRefusalWitness = r.Int();

        public override void Tick(Match m)
        {
            var e = m.Entity;
            if (m.World.ClocksTicking.Count == 0 || e.State == EntityState.Dormant) return;
            // the tell: it comes for someone in a room with a ticking clock and stops at the threshold ("clock_refused"),
            // or it knocks at a hatch into such a room and the knocking goes away (echo_turned_back)
            bool refusedNow = e.TurnedBackTick >= m.Tick - 1;
            var tp = m.PlayerById(e.TargetId);
            if (!refusedNow && tp != null && (e.State == EntityState.Chase || e.State == EntityState.Investigate))
            {
                var room = m.RoomOf(tp.Pos);
                if (m.World.ClockTickingIn(room) && m.RoomOf(e.Pos) != room)
                    foreach (var d in room.Doors)
                        if (d.Other(room) == m.RoomOf(e.Pos) && Vec2.Distance(e.Pos, d.PointIn(d.Other(room))) < Def.P("threshold_m", 3f))
                        { refusedNow = true; break; }
            }
            if (!refusedNow || m.Tick < _nextRefusalWitness) return;
            _nextRefusalWitness = m.Tick + SimTime.Seconds(10);
            var clockRoom = tp != null && m.World.ClockTickingIn(m.RoomOf(tp.Pos)) ? m.RoomOf(tp.Pos) : null;
            m.FireAbility("clock_refused", m.World.TickingClockIn(clockRoom ?? m.RoomOf(e.Pos))?.Id ?? "");
            if (!m.WantsWitness(this)) return;
            foreach (var p in m.Players)
            {
                if (!p.Active) continue;
                var pr = m.RoomOf(p.Pos);
                // whoever is in the clock's room heard it stop at the door (or the hatch), or saw it stop
                if ((clockRoom != null && pr == clockRoom) || m.World.ClockTickingIn(pr) || m.SeesEntity(p, 12f)) m.Witness(this, p);
            }
        }

        public override float FleeRoomBonus(Match m, Room room) => m.World.FirstIn(room, "clock") != null ? 6f : 0f;

        public override bool BotCounter(Match m, Player bot, bool beingChased)
        {
            if (!beingChased) return false;
            var room = m.RoomOf(bot.Pos);
            var clock = m.World.FirstIn(room, "clock");
            if (clock == null || m.World.ClocksTicking.Contains(clock.Id) || m.RoomOf(m.Entity.Pos) == room) return false;
            return m.UseCounter(bot.Id, "wind_clock", clock.Id);
        }
    }

    /// <summary>
    /// law.repeats_victims_route — when the victim's last movements replay (the case's echoes), it is drawn to where she
    /// was and stands there through them; while it repeats her it lets anyone further than ignore_beyond_m go.
    /// </summary>
    public sealed class RepeatsVictimsRoute : LawModule
    {
        private string? _forced;
        private int _nextWitness;

        public override void WriteState(State.StateWriter w) { w.Str(_forced); w.Int(_nextWitness); }
        public override void ReadState(State.StateReader r) { _forced = r.Str(); _nextWitness = r.Int(); }

        /// <summary>The route stop it is repeating now (its echo has played and its dwell is not over), or null.</summary>
        public Data.RouteStopDef? ActiveStop(Match m)
        {
            var route = m.Options.VictimRoute;
            if (route == null) return null;
            int dwell = SimTime.Seconds(Def.P("dwell_s", 14)), lead = SimTime.Seconds(Def.P("lead_s", 0));
            Data.RouteStopDef? active = null;
            foreach (var s in route)
                if (m.Tick >= s.AtTick - lead && m.Tick < s.AtTick + dwell) active = s;   // the latest one that is on
            return active;
        }

        public bool Compelled(Match m) => _forced != null;

        public override void Tick(Match m)
        {
            var e = m.Entity;
            var stop = e.Bound ? null : ActiveStop(m);
            if (stop == null)
            {
                if (_forced != null && e.ForcedGoalRoom == _forced) e.ForcedGoalRoom = null;
                _forced = null;
                return;
            }
            if (!m.Map.TryRoom(stop.Room, out var room)) return;
            // her echo calls it: from sleep, and from backing off (the director's retreat is a nudge; this is its nature)
            if (e.State == EntityState.Dormant || e.State == EntityState.Retreat || e.State == EntityState.Reposition)
                m.Brain.ChangeTo(EntityState.Patrol, "the victim's last movements");
            if (_forced != stop.Room)
            {
                _forced = stop.Room;
                e.ForcedGoalRoom = stop.Room;
                m.FireAbility("repeats_route", stop.Room + (stop.Cue != null ? " " + stop.Cue : ""));
            }
            // the tell: it stands where she stood, as her sounds play (seen there, during an echo)
            if (m.Tick < _nextWitness || m.RoomOf(e.Pos) != room || !m.WantsWitness(this)) return;
            foreach (var p in m.Players)
                if (m.SeesEntity(p, Def.P("witness_m", 12)))
                {
                    m.Witness(this, p);
                    _nextWitness = m.Tick + SimTime.Seconds(5);
                }
        }

        /// <summary>While it repeats her, a Warden out of arm's reach is not its business.</summary>
        public override float TargetBonus(Match m, Player p)
        {
            if (_forced == null) return 0f;
            float d = p.Pos.Floor == m.Entity.Pos.Floor ? Vec2.Distance(p.Pos, m.Entity.Pos) : 1000f;
            return d > Def.P("ignore_beyond_m", 5) ? -100f : 0f;
        }

        public override float FleeRoomBonus(Match m, Room room)
        {
            var stop = ActiveStop(m);
            return stop != null && stop.Room == room.Id ? -8f : 0f;
        }
    }

    /// <summary>law.blind_in_reflected_light — in a mirror's reflected light, or the darkroom's red safelight, its eyes miss you.</summary>
    public sealed class BlindInReflectedLight : LawModule
    {
        public override void ModifyPerception(Match m, Player p, ref float sightMult, ref float hearingMult)
        {
            if (InReflectedLight(m, p)) sightMult *= Def.P("sight_mult", 0f);
        }

        public static bool InReflectedLight(Match m, Player p)
        {
            var room = m.RoomOf(p.Pos);
            if (m.World.SafelightIn(room)) return true;
            // a mirror throws back light only when there is light to throw: a torch, or a room not in darkness
            return m.World.MirrorAt(p.Pos) != null && (p.FlashlightOn || !m.World.IsDark(room));
        }

        public override void Tick(Match m)
        {
            var e = m.Entity;
            if (e.State == EntityState.Dormant || e.State == EntityState.Retreat || e.InStructure || !m.WantsWitness(this)) return;
            var focused = e.Body.Senses.Focused;
            foreach (var p in m.Players)
            {
                if (!InReflectedLight(m, p) || !m.SeesEntity(p, focused.RangeM)) continue;
                if (Angles.Delta(Vec2.Heading(e.Pos, p.Pos), e.Facing) <= focused.HalfAngleDeg * Angles.Deg2Rad) m.Witness(this, p);
            }
        }

        public override float FleeRoomBonus(Match m, Room room) =>
            m.World.FirstIn(room, "mirror") != null || m.World.FirstIn(room, "safelight") != null ? 6f : 0f;

        public override bool BotCounter(Match m, Player bot, bool beingChased)
        {
            if (!beingChased) return false;
            var room = m.RoomOf(bot.Pos);
            var mirror = m.World.FirstIn(room, "mirror");
            if (mirror == null || Vec2.Distance(mirror.Pos, bot.Pos) > Def.P("bot_reach_m", 5)) return false;
            m.Bots.MoveToward(bot, mirror.Pos, sprint: true);
            return true;
        }
    }
}
