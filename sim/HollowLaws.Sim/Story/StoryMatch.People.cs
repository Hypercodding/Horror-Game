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
                if (a.Offsite) Arrive(a);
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
            if (Dropped.Count > 0) foreach (var a in People) if (!a.Offsite) TryRecover(a);
        }

        /// <summary>The schedule entry in force at <see cref="Tick"/>, or -1.</summary>
        private int ScheduleEntryNow(PersonAgent a)
        {
            var sched = a.Def.Schedule;
            for (int i = 0; i < sched.Count; i++)
                if (Tick >= Scenario.TickAt(sched[i].From) && Tick < Scenario.TickAt(sched[i].To)) return i;
            return -1;
        }

        /// <summary>Someone out of the building whose schedule now has them in it (Irene in from school) comes in by the
        /// street door (the map's entry) and walks on from there. Timeline moves bring people in their own way.</summary>
        private void Arrive(PersonAgent a)
        {
            if (a.OverrideRoom != null) return;
            int i = ScheduleEntryNow(a);
            if (i < 0 || a.Def.Schedule[i].Room == "offsite") return;
            a.Offsite = false;
            a.Pos = Spot(a, Map.Entry.Id);
            a.HasPath = false;
            a.Path.Clear();
            a.PathStep = 0;
            a.RouteEntry = -1;
            Emit("arrived", a.Id, Map.Entry.Id);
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
        /// Conversations end, and any ask to wait. Each person is put where their schedule has them at deadline.from (a
        /// room, or the room of a route they are part-way round, by the minutes gone), or where a timeline move sent them.
        /// A chase ends ("hunt_end"): the hunter is put where his schedule says and loses whoever he was after; if he is
        /// still searching (the flag holds) he starts his search again from there. Every Warden is put on the stair landing
        /// of the floor they stood on ("placed": the phone must follow), and nobody reacts to anyone at the jump: what each
        /// person perceives is taken afresh without a notice, so Irene does not find you in her kitchen after five hours.
        /// Flags carry over unchanged, so whatever was done in Today still holds at night. Nothing here is random.
        /// </summary>
        private void JumpToDeadline()
        {
            for (int i = Engagements.Count - 1; i >= 0; i--) EndEngagement(i, "time_jump");
            CancelWait("time_jump");
            int at = Scenario.DeadlineFrom;
            foreach (var a in People)
            {
                var hunt = a.Def.Hunt;
                if (hunt != null && Flags.Contains(hunt.While))
                {
                    a.HuntTarget = null;
                    a.HuntStep = 0;
                    Emit("hunt_end", a.Id, "time_jump");
                }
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
            foreach (var p in Players)
            {
                if (p.Left) continue;
                p.Pos = p.PrevPos = LandingSpot(p.Pos.Floor, p.Index);
                p.Sprinting = p.Crouching = false;
                p.HoldInputUntilTick = Tick + JumpInputHoldTicks;
                Emit("placed", p.Id, RoomIdOf(p.Pos));
            }
            foreach (var a in People)
            {
                int now = 0;
                if (!a.Offsite) foreach (var p in Players) if (CanPerceive(a, p)) now |= 1 << p.Index;
                a.Perceiving = now;                       // taken afresh, silently: no "noticed" for being where the jump put you
            }
            Emit("time_jump", "story", Scenario.Def.Stages.Today.To + " " + Scenario.Def.Stages.Deadline.From);
        }

        /// <summary>After the jump a Warden's inputs are ignored this long (1 s), so a phone still sending where its
        /// Warden stood before the jump cannot walk it back; the phone teleports it on "placed".</summary>
        public const int JumpInputHoldTicks = 20;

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
                if (!p.Active || !a.Perceives(p.Index) || (h.SeekItem != null && !p.Carries(h.SeekItem))) continue;
                if (a.HuntTarget != p.Id) Emit("hunting", a.Id, p.Id);
                a.HuntTarget = p.Id;
                return p.Pos;
            }
            a.HuntTarget = null;
            // what he is looking for, lying on the floor where he can see it (an away Warden dropped it): he goes to it
            int d = SeenDropped(a, h);
            if (d >= 0) return Dropped[d].Pos;
            var at = Spot(a, h.Route[a.HuntStep % h.Route.Count]);
            if (Arrived(a.Pos, at)) { a.HuntStep = (a.HuntStep + 1) % h.Route.Count; at = Spot(a, h.Route[a.HuntStep]); }
            return at;
        }

        /// <summary>The dropped item this hunter seeks that he can see from where he stands (same floor, in sight, a clear
        /// line through openings), or -1.</summary>
        private int SeenDropped(PersonAgent a, HuntDef h)
        {
            if (h.SeekItem == null) return -1;
            for (int i = 0; i < Dropped.Count; i++)
            {
                var d = Dropped[i];
                if (d.Item != h.SeekItem || d.Pos.Floor != a.Pos.Floor) continue;
                if (Vec2.Distance(a.Pos, d.Pos) <= a.Def.Awareness.SightM && Map.LineOfSight(a.Pos, d.Pos, SightThrough)) return i;
            }
            return -1;
        }

        /// <summary>A hunter standing on the item he seeks picks it up.</summary>
        private void TryRecover(PersonAgent a)
        {
            var h = a.Def.Hunt;
            if (h == null || h.SeekItem == null || !Flags.Contains(h.While)) return;
            for (int i = 0; i < Dropped.Count; i++)
            {
                var d = Dropped[i];
                if (d.Item == h.SeekItem && d.Pos.Floor == a.Pos.Floor && Vec2.Distance(d.Pos, a.Pos) <= h.CatchM) { Recover(a, i, "floor"); return; }
            }
        }

        private void TryCatch(PersonAgent a)
        {
            var h = a.Def.Hunt!;
            var p = PlayerById(a.HuntTarget);
            if (p == null || !p.Active || p.Pos.Floor != a.Pos.Floor || Vec2.Distance(p.Pos, a.Pos) > h.CatchM) return;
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
            if (a.Offsite || !p.Active || Tick < p.UnseenUntilTick) return false;      // D-21: nobody sees an away Warden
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
