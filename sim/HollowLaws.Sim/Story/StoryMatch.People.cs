using System;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// The people of Today (research/31 §7): where they go (schedule, routes, timeline moves, a hunt), and what they
    /// notice. Awareness is honest and local: a person notices a Warden they can see (same floor, in range, a clear line
    /// through open doorways; crouching shortens it), hear (running or talking loudly, in range), or watch through a
    /// peephole from home. Noticing is edge-triggered: once when they start to perceive someone.
    /// </summary>
    public sealed partial class StoryMatch
    {
        /// <summary>People see through openings and open archways, not through shut flat doors.</summary>
        private static bool SightThrough(Door d) => d.Def.Kind != "door";
        private static bool Walkable(Door d) => !d.Backstage;

        private void TickPeople()
        {
            foreach (var a in People)
            {
                if (a.Offsite) { a.Perceiving = 0; continue; }
                var hunt = a.Def.Hunt;
                if (hunt != null && Flags.Contains(hunt.While))
                {
                    Walk(a, HuntGoal(a, hunt), hunt.Speed);
                    continue;
                }
                a.HuntTarget = null;
                if (a.EngagedBy != null)
                {
                    var p = PlayerById(a.EngagedBy);
                    if (p != null) a.Facing = Vec2.Heading(a.Pos, p.Pos);
                    continue;
                }
                var goal = a.OverrideRoom != null ? Spot(a, a.OverrideRoom) : ScheduleGoal(a);
                if (goal.HasValue) Walk(a, goal.Value, a.Def.Speed);
            }
            foreach (var a in People) if (!a.Offsite) Perceive(a);
            foreach (var a in People) if (!a.Offsite && a.HuntTarget != null) TryCatch(a);
        }

        /// <summary>The schedule entry for now: a room to be in, or the next room of a route. Null: stay put.</summary>
        private Vec2? ScheduleGoal(PersonAgent a)
        {
            var sched = a.Def.Schedule;
            for (int i = 0; i < sched.Count; i++)
            {
                var e = sched[i];
                if (Tick < Scenario.TickAt(e.From) || Tick >= Scenario.TickAt(e.To)) continue;
                if (e.Room != null)
                {
                    if (e.Room == "offsite")
                    {
                        a.Offsite = true;
                        Emit("left_building", a.Id);
                        return null;
                    }
                    return Spot(a, e.Room);
                }
                if (a.RouteEntry != i) { a.RouteEntry = i; a.RouteStep = 0; }
                var route = e.Route!;
                var at = Spot(a, route[a.RouteStep]);
                if (Arrived(a.Pos, at) && a.RouteStep < route.Count - 1) at = Spot(a, route[++a.RouteStep]);
                return at;
            }
            return null;
        }

        /// <summary>
        /// The time jump between Today and the Deadline (today.to before deadline.from): the evening passes off stage.
        /// Conversations end; each person is put where their schedule has them at deadline.from (a room, or the room of a
        /// route they are part-way round, by the minutes gone), or where a timeline move sent them. A person who is
        /// hunting keeps hunting from where they are. The Wardens stay where they stood. Flags carry over unchanged, so
        /// whatever was done in Today still holds at night. Nothing here is random.
        /// </summary>
        private void JumpToDeadline()
        {
            for (int i = Engagements.Count - 1; i >= 0; i--) EndEngagement(i, "time_jump");
            int at = Scenario.DeadlineFrom;
            foreach (var a in People)
            {
                var hunt = a.Def.Hunt;
                if (hunt != null && Flags.Contains(hunt.While)) continue;
                if (a.OverrideRoom != null) { if (!a.Offsite) Place(a, a.OverrideRoom); continue; }
                var sched = a.Def.Schedule;
                for (int i = 0; i < sched.Count; i++)
                {
                    var e = sched[i];
                    int from = StoryTime.Parse(e.From), to = StoryTime.Parse(e.To);
                    if (at < from || at >= to) continue;
                    if (e.Room == "offsite") { a.Offsite = true; break; }
                    if (e.Room != null) { a.Offsite = false; Place(a, e.Room); break; }
                    var route = e.Route!;
                    int step = Math.Min(route.Count - 1, (at - from) * route.Count / (to - from));
                    a.Offsite = false;
                    Place(a, route[step]);
                    a.RouteEntry = i;
                    a.RouteStep = step;
                    break;
                }
            }
            Emit("time_jump", "story", Scenario.Def.Stages.Today.To + " " + Scenario.Def.Stages.Deadline.From);
        }

        private void Place(PersonAgent a, string room)
        {
            a.Pos = Spot(a, room);
            a.HasPath = false;
            a.Path.Clear();
            a.PathStep = 0;
            a.RouteEntry = -1;
        }

        private static bool Arrived(Vec2 p, Vec2 goal) => p.Floor == goal.Floor && Vec2.Distance(p, goal) < 0.35f;

        private Vec2 HuntGoal(PersonAgent a, HuntDef h)
        {
            foreach (var p in Players)
            {
                if (!a.Perceives(p.Index) || (h.SeekItem != null && !p.Carries(h.SeekItem))) continue;
                if (a.HuntTarget != p.Id) Emit("hunting", a.Id, p.Id);
                a.HuntTarget = p.Id;
                return p.Pos;
            }
            a.HuntTarget = null;
            var at = Spot(a, h.Route[a.HuntStep % h.Route.Count]);
            if (Arrived(a.Pos, at)) { a.HuntStep = (a.HuntStep + 1) % h.Route.Count; at = Spot(a, h.Route[a.HuntStep]); }
            return at;
        }

        private void TryCatch(PersonAgent a)
        {
            var h = a.Def.Hunt!;
            var p = PlayerById(a.HuntTarget);
            if (p == null || p.Pos.Floor != a.Pos.Floor || Vec2.Distance(p.Pos, a.Pos) > h.CatchM) return;
            if (h.SeekItem != null) p.Carrying.Remove(h.SeekItem);
            foreach (var f in h.OnCatchSets) Flags.Add(f);
            foreach (var f in h.OnCatchClears) Flags.Remove(f);
            a.HuntTarget = null;
            Emit("caught", a.Id, p.Id);
        }

        /// <summary>Walk toward a goal along a cached route (re-planned when the goal moves, at most every half second).</summary>
        private void Walk(PersonAgent a, Vec2 goal, float speed)
        {
            bool moved = !a.HasPath || a.PathGoal.Floor != goal.Floor || Vec2.Distance(a.PathGoal, goal) > 0.75f;
            bool spent = a.HasPath && a.PathStep >= a.Path.Count && !Arrived(a.Pos, goal);
            if ((moved && Tick >= a.RepathTick) || spent || !a.HasPath)
            {
                var path = Map.FindPath(a.Pos, goal, Walkable);
                a.Path.Clear();
                if (path != null) a.Path.AddRange(path);
                a.PathStep = 0;
                a.PathGoal = goal;
                a.HasPath = true;
                a.RepathTick = Tick + SimTime.Seconds(0.5f);
            }
            if (a.PathStep >= a.Path.Count) return;
            a.Pos = Advance(Map, a.Pos, a.Path, ref a.PathStep, speed * SimTime.Dt, ref a.Facing);
        }

        private void Perceive(PersonAgent a)
        {
            int now = 0;
            foreach (var p in Players) if (CanPerceive(a, p)) now |= 1 << p.Index;
            int started = now & ~a.Perceiving;
            a.Perceiving = now;
            if (started == 0) return;
            foreach (var p in Players) if ((started & (1 << p.Index)) != 0) Notice(a, p);
        }

        public bool CanPerceive(PersonAgent a, StoryPlayer p)
        {
            if (a.Offsite) return false;
            var aw = a.Def.Awareness;
            if (a.Pos.Floor == p.Pos.Floor)
            {
                float d = Vec2.Distance(a.Pos, p.Pos);
                float sight = aw.SightM * (p.Crouching ? 0.6f : 1f);
                if (d <= sight && Map.LineOfSight(a.Pos, p.Pos, SightThrough)) return true;
                if ((p.Sprinting || p.VoiceLevel > 0.3f) && d <= aw.HearM) return true;
            }
            return aw.Peephole != null && RoomIdOf(a.Pos) == a.Def.Home && RoomIdOf(p.Pos) == aw.Peephole;
        }

        private void Notice(PersonAgent a, StoryPlayer p)
        {
            var room = RoomIdOf(p.Pos);
            Emit("noticed", a.Id, p.Id + " " + room);
            var rules = a.Def.OnNotice;
            for (int i = 0; i < rules.Count; i++)
            {
                var r = rules[i];
                if (!r.Rooms.Contains(room)) continue;
                if (r.Once && (a.NoticeFired & (1 << i)) != 0) continue;
                if (r.UnlessTrustAtLeast.HasValue && a.Trust >= r.UnlessTrustAtLeast.Value) continue;
                if (r.Once) a.NoticeFired |= 1 << i;
                ChangeTrust(a, r.Trust, "saw " + p.Id + " in " + room);
                foreach (var f in r.Sets) Flags.Add(f);
            }
        }

        public void ChangeTrust(PersonAgent a, int delta, string reason)
        {
            if (delta == 0) return;
            int old = a.Trust;
            a.Trust = Math.Max(PersonAgent.MinTrust, Math.Min(PersonAgent.MaxTrust, a.Trust + delta));
            if (a.Trust != old) Emit("trust", a.Id, old.ToString(System.Globalization.CultureInfo.InvariantCulture) + " -> "
                                   + a.Trust.ToString(System.Globalization.CultureInfo.InvariantCulture) + ": " + reason);
        }

        /// <summary>True when this person is somewhere a Warden would be noticed and resented (a negative-trust notice
        /// rule for the room they are in, not waived by trust). Bots wait for people to come out of such rooms.</summary>
        public bool InPrivateRoom(PersonAgent a)
        {
            if (a.Offsite) return true;
            var room = RoomIdOf(a.Pos);
            foreach (var r in a.Def.OnNotice)
                if (r.Trust < 0 && r.Rooms.Contains(room) && !(r.UnlessTrustAtLeast.HasValue && a.Trust >= r.UnlessTrustAtLeast.Value))
                    return true;
            return false;
        }
    }
}
