using System;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Laws;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// Tomorrow bots that survive the Echo (StoryOptions.BotSkill), for tests and the balance sweep. Deterministic.
    ///   1: they run when it comes for them, is close, or knocks at a hatch near them: by the stairs (it never takes the
    ///      stairs) or along the corridor, whichever way does not lead past it.
    ///   2: they also learn its Laws, as a person would: from what they see it do (Match.Witness credits its behaviour
    ///      clues) and the Law clues in the rooms they work in (reading takes as long as a case clue); a Law counts as
    ///      known from 0.5 of confidence. They do not act on it (the control for 3: the same time spent learning).
    ///   3: they also use what they learnt: wind a room's clock before working in it, keep out of the room her echoes are
    ///      playing in, step into a mirror's light (or switch on the safelight) when it comes.
    /// </summary>
    public sealed partial class StoryBots
    {
        public const float KnowFrom = 0.5f;
        private const float FleeSpeed = 3.8f;

        /// <summary>The crew knows this Law (learnt by skill 2+ bots, or by anyone's witnessing).</summary>
        public bool Knows(string lawId)
        {
            var m = _s.Tomorrow;
            return m != null && m.BoardConfidence.TryGetValue(lawId, out var v) && v >= KnowFrom;
        }

        /// <summary>Knows it and acts on it (skill 3).</summary>
        private bool KnowsModule(Match m, string module)
        {
            if (_s.Options.BotSkill < 3) return false;
            foreach (var l in m.Laws) if (l.Def.Module == module) return Knows(l.Def.Id);
            return false;
        }

        /// <summary>It is after this bot, or close and out in the open: get away (or use a Law). True: this tick is spent.</summary>
        private bool Evade(Match m, Bot b, Player p)
        {
            var e = m.Entity;
            bool awake = e.State != EntityState.Dormant && e.State != EntityState.Retreat && !e.InStructure;
            bool hunted = e.TargetId == p.Id && (e.State == EntityState.Chase || e.State == EntityState.Attack);
            bool close = awake && e.Pos.Floor == p.Pos.Floor && Vec2.Distance(e.Pos, p.Pos) < 7f;
            // the hatch knocking in this room: it is about to come out (a person hears the windup and goes)
            bool knocking = e.InStructure && e.EmergeAtTick >= 0 && e.Pos.Floor == p.Pos.Floor && Vec2.Distance(e.Pos, p.Pos) < 8f;
            if (knocking && !hunted && !close && _s.Tick >= b.FleeUntil)
            {
                b.FleeTo = FleeSpot(m, p);
                b.FleeUntil = _s.Tick + SimTime.Seconds(8);
            }
            if (!hunted && !close)
            {
                if (_s.Tick >= b.FleeUntil) return false;
                MoveTomorrow(m, p, b.FleeTo, FleeSpeed);                     // keep going until well away
                return true;
            }
            var room = m.RoomOf(p.Pos);
            if (_s.Options.BotSkill >= 3)
            {
                // a ticking threshold: wind this room's clock if it is outside, and stay
                var clock = m.World.FirstIn(room, "clock");
                if (clock != null && KnowsModule(m, "cannot_cross_ticking_clock") && m.RoomOf(e.Pos) != room)
                {
                    bool wound = !m.World.ClocksTicking.Contains(clock.Id) && m.UseCounter(p.Id, "wind_clock", clock.Id);
                    if (wound) _s.Emit("bot_counter", p.Id, "clock " + clock.Id);
                    if (m.World.ClocksTicking.Contains(clock.Id)) { HoldStill(m, p); return true; }
                }
                // reflected light: the safelight, or a mirror's light within reach, torch on
                if (KnowsModule(m, "blind_in_reflected_light"))
                {
                    var safe = m.World.FirstIn(room, "safelight");
                    if (safe != null)
                    {
                        if (!m.World.SafelightsOn.Contains(safe.Id) && m.UseCounter(p.Id, "safelight", safe.Id)) _s.Emit("bot_counter", p.Id, "safelight " + safe.Id);
                        if (m.World.SafelightsOn.Contains(safe.Id)) { HoldStill(m, p); return true; }
                    }
                    var mirror = m.World.FirstIn(room, "mirror");
                    if (mirror != null && Vec2.Distance(mirror.Pos, p.Pos) < 5f)
                    {
                        p.FlashlightOn = true;
                        var spot = Toward(mirror.Pos, p.Pos, Math.Min(0.6f, mirror.Def.RadiusM * 0.5f));
                        if (Vec2.Distance(spot, p.Pos) > 0.2f)
                        {
                            if (Vec2.Distance(mirror.Pos, p.Pos) > mirror.Def.RadiusM) _s.Emit("bot_counter", p.Id, "mirror " + mirror.Id);
                            MoveTomorrow(m, p, spot, FleeSpeed);
                        }
                        else HoldStill(m, p);
                        return true;
                    }
                }
            }
            if (_s.Tick >= b.FleeUntil || Vec2.Distance(b.FleeTo, p.Pos) < 1f) b.FleeTo = FleeSpot(m, p);
            b.FleeUntil = _s.Tick + SimTime.Seconds(8);
            MoveTomorrow(m, p, b.FleeTo, FleeSpeed);
            return true;
        }

        /// <summary>
        /// Where to run: a stair head one floor away (it cannot follow by the stairs) or the far end of this floor's
        /// corridor, whichever way does not lead past it (the first step of the way points away from it).
        /// </summary>
        private static Vec2 FleeSpot(Match m, Player p)
        {
            var e = m.Entity.Pos;
            Vec2 best = m.Map.Entry.Center;
            float bestScore = float.MinValue;
            foreach (var r in m.Map.Rooms)
            {
                bool stairs = r.Def.Kind == "stairs" && Math.Abs(r.Floor - p.Pos.Floor) == 1;
                bool corridor = r.Def.Kind == "corridor" && r.Floor == p.Pos.Floor;
                if (!stairs && !corridor) continue;
                var c = r.Center;
                var spots = stairs
                    ? new[] { m.Map.Unblock(r.Clamp(new Vec2(c.X - 0.6f, c.Y - 2.2f, r.Floor))) }
                    : new[] { r.Clamp(new Vec2(r.X + 1f, c.Y, r.Floor)), r.Clamp(new Vec2(r.X + r.W - 1f, c.Y, r.Floor)) };
                foreach (var spot in spots)
                {
                    var path = m.Map.FindPath(p.Pos, spot, m.PlayerDoorPassable);
                    if (path == null || path.Count == 0) continue;
                    var first = path[0];
                    float away = 0f;
                    if (e.Floor == p.Pos.Floor && Vec2.Distance(first, p.Pos) > 0.05f && Vec2.Distance(e, p.Pos) > 0.05f)
                    {
                        var a = (first - p.Pos).Normalized();
                        var b = (e - p.Pos).Normalized();
                        away = -(a.X * b.X + a.Y * b.Y);                 // 1: straight away from it, -1: straight at it
                    }
                    float score = away * 2f + (stairs ? 1f : 0f) + (stairs && r.Floor > p.Pos.Floor ? 0.2f : 0f)
                                  + Math.Min(1f, Vec2.Distance(spot, e) / 20f);
                    if (score > bestScore) { bestScore = score; best = spot; }
                }
            }
            return best;
        }

        private static Vec2 Toward(Vec2 target, Vec2 from, float stopShort)
        {
            float d = Vec2.Distance(target, from);
            if (d <= stopShort) return from;
            var dir = (target - from).Normalized();
            return new Vec2(target.X - dir.X * stopShort, target.Y - dir.Y * stopShort, target.Floor);
        }

        private static void HoldStill(Match m, Player p) => m.SetInput(p.Id, new PlayerInput { Pos = p.Pos, Facing = p.Facing });

        /// <summary>Read the Law clue lying in this room, if any (skill 2): it takes as long as a case clue. True: reading.</summary>
        private bool Learn(Match m, Bot b, Player p)
        {
            var room = m.RoomOf(p.Pos);
            for (int i = 0; i < m.Clues.Count; i++)
            {
                var c = m.Clues[i];
                if (c.Found || c.NeedsWitness || !c.AvailableFromStart || c.RoomId != room.Id) continue;
                if (++b.LawRead < ReadFor) { HoldStill(m, p); return true; }
                b.LawRead = 0;
                m.Inspect(p.Id, i);
                return true;
            }
            b.LawRead = 0;
            return false;
        }

        /// <summary>Knowing she is repeated (skill 2): do another clue first while her echoes play in this one's room.</summary>
        private void AvoidHerRoute(Match m, Bot b)
        {
            if (b.TaskIndex >= b.Tasks.Count || b.Tasks[b.TaskIndex].Kind != TaskKind.Clue || !KnowsModule(m, "repeats_victims_route")) return;
            var law = (RepeatsVictimsRoute?)m.Law("repeats_victims_route");
            var stop = law?.ActiveStop(m);
            if (stop == null) return;
            string RoomOfTask(BotTask t) => _s.Scenario.Def.Clues[_s.Scenario.ClueIndex(t.Target)].Room;
            if (RoomOfTask(b.Tasks[b.TaskIndex]) != stop.Room) return;
            for (int k = b.TaskIndex + 1; k < b.Tasks.Count; k++)
            {
                if (b.Tasks[k].Kind != TaskKind.Clue || _s.Progress.Clues.Contains(b.Tasks[k].Target) || RoomOfTask(b.Tasks[k]) == stop.Room) continue;
                (b.Tasks[b.TaskIndex], b.Tasks[k]) = (b.Tasks[k], b.Tasks[b.TaskIndex]);
                b.Wait = 0;
                _s.Emit("bot_counter", b.Id, "route " + stop.Room);
                return;
            }
        }

        /// <summary>Knowing the clocks (skill 2): wind the room's stopped clock before reading here. True: did it now.</summary>
        private bool UseLawsBeforeReading(Match m, Bot b, Player p, Room room)
        {
            if (!KnowsModule(m, "cannot_cross_ticking_clock")) return false;
            var clock = m.World.FirstIn(room, "clock");
            if (clock == null || m.World.ClocksTicking.Contains(clock.Id) || m.RoomOf(m.Entity.Pos) == room) return false;
            if (!m.UseCounter(p.Id, "wind_clock", clock.Id)) return false;
            _s.Emit("bot_counter", p.Id, "clock " + clock.Id);
            return true;
        }
    }
}
