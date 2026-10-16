using System;
using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim.AI
{
    /// <summary>
    /// Headless Warden bots for balance testing and AI companions.
    /// Left 4 Dead split: a "Main" layer picks the goal, a "Legs" layer moves.
    /// Bots collect evidence and mark Laws only from evidence they found (no cheating).
    /// </summary>
    public sealed partial class Bots
    {
        private readonly Match _m;
        private readonly Dictionary<string, string> _roomOf = new Dictionary<string, string>();
        private readonly Dictionary<string, int> _enteredRoomTick = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _lureUntil = new Dictionary<string, int>();
        private readonly Dictionary<string, Vec2> _lureGoal = new Dictionary<string, Vec2>();
        private readonly Dictionary<string, int> _hideUntil = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _nextTalkTick = new Dictionary<string, int>();
        private bool _nameSaidByAccident;

        /// <summary>Chance per marking attempt that a bot misreads the board (human error model).</summary>
        public float MisreadChance = 0.08f;

        public Bots(Match m) { _m = m; }

        /// <summary>Whole ticks the player has spent in their current room (0 if they just arrived).</summary>
        public int TicksInRoom(Player p)
        {
            var room = _m.RoomOf(p.Pos).Id;
            if (!_roomOf.TryGetValue(p.Id, out var r) || r != room) return 0;
            return _m.Tick - (_enteredRoomTick.TryGetValue(p.Id, out var t) ? t : _m.Tick);
        }

        public float TimeInRoom(Player p)
        {
            var room = _m.RoomOf(p.Pos).Id;
            if (!_roomOf.TryGetValue(p.Id, out var r) || r != room) return 0f;
            return (_m.Tick - _enteredRoomTick[p.Id]) * SimTime.Dt;
        }

        /// <summary>Some evidence for this Law, not yet marked and not ruled out.</summary>
        private bool Suspects(string lawId) =>
            _m.BoardConfidence.TryGetValue(lawId, out var c) && c > 0f && !_m.MarkedLaws.Contains(lawId);

        private bool Knows(string module) =>
            _m.Laws.Any(l => l.Def.Module == module && _m.MarkedLaws.Contains(l.Def.Id));

        public void Tick()
        {
            // a Law becomes "markable" once the team has enough evidence for it
            TryMark();

            foreach (var p in _m.Players)
            {
                var room = _m.RoomOf(p.Pos).Id;
                if (!_roomOf.TryGetValue(p.Id, out var prev) || prev != room) { _roomOf[p.Id] = room; _enteredRoomTick[p.Id] = _m.Tick; }
                if (!p.Active) { p.VoiceLevel = 0; continue; }
                if (!p.IsBot) continue;            // people are driven by Match.SetInput, and never by an AI (owner 2026-10-15)
                Talk(p);
                Decide(p);
            }
        }

        private void Talk(Player p)
        {
            // Bots chat now and then, unless the team knows talking is dangerous.
            bool quiet = Knows("drawn_to_loudest") || Knows("mimics_last_voice");
            if (!_nextTalkTick.TryGetValue(p.Id, out var next)) next = _nextTalkTick[p.Id] = SimTime.Seconds(5 + 7 * p.Index);
            if (_m.Tick >= next)
            {
                p.VoiceLevel = quiet ? 0.15f : 0.45f;
                _nextTalkTick[p.Id] = _m.Tick + SimTime.Seconds(_m.RngBots.Range(12, 30));
                // the name: said once by accident if someone found it and the team does not yet know the Law
                bool nameKnown = _m.Clues.Any(c => c.Found && c.Clue.Id == "clue.patient_record_name");
                if (nameKnown && !_nameSaidByAccident && !Knows("hunts_last_speaker_of_name") && _m.RngBots.NextFloat() < 0.35f)
                {
                    _nameSaidByAccident = true;
                    p.SaidNameTick = _m.Tick;
                    _m.Emit("said_name", p.Id, "by accident");
                }
            }
            else if (_m.Tick > next - SimTime.Seconds(10) && p.VoiceLevel > 0 && (_m.Tick % SimTime.Seconds(2) == 0)) p.VoiceLevel = 0;
        }

        private void TryMark()
        {
            if (_m.Tick % SimTime.Seconds(2) != 0) return;
            if (_m.HasHuman) return;          // the board is the players' job; teammates never mark for them
            var marker = _m.Players.FirstOrDefault(p => p.Active);
            if (marker == null) return;
            foreach (var kv in _m.BoardConfidence.Where(kv => kv.Value >= 0.9f && !_m.MarkedLaws.Contains(kv.Key)).ToList())
            {
                string lawId = kv.Key;
                if (_m.RngBots.NextFloat() < MisreadChance)
                {
                    // misread: mark a decoy/rumoured Law instead
                    var wrong = _m.Body.LawPool.Where(id => _m.BoardConfidence.TryGetValue(id, out var c) && c > 0 && c < 0.9f).FirstOrDefault();
                    if (wrong != null) { _m.MarkLaw(wrong, marker.Id); continue; }
                }
                _m.MarkLaw(lawId, marker.Id);
            }
        }

        // ---------------- decisions ----------------

        private void Decide(Player p)
        {
            var e = _m.Entity;
            bool threatened = e.TargetId == p.Id && (e.State == EntityState.Chase || e.State == EntityState.Attack)
                              && Vec2.Distance(p.Pos, e.Pos) < 18f && !e.Disguised;
            bool entityVisible = !e.Disguised && Vec2.Distance(p.Pos, e.Pos) < 14f && _m.Map.LineOfSight(p.Pos, e.Pos, _m.World.DoorOpenForPlayers);

            // hiding: stay put until the timer runs out
            if (p.HiddenIn != null)
            {
                if (_m.Tick < (_hideUntil.TryGetValue(p.Id, out var hu) ? hu : 0)) return;
                p.HiddenIn = null;
                if (e.TargetId == null && e.LastChasedId == p.Id) _m.HideEscapes++;
            }

            // known or suspected Laws: apply their counters (each module decides). Players test hunches,
            // which is how behaviour clues get witnessed ("ring the bell and see what it does").
            foreach (var law in _m.Laws)
                if ((_m.MarkedLaws.Contains(law.Def.Id) || Suspects(law.Def.Id)) && law.BotCounter(_m, p, threatened)) return;

            if (threatened || (entityVisible && e.State == EntityState.Chase))
            {
                Flee(p);
                return;
            }
            p.Sprinting = false;

            // lured by a fake voice?
            if (_lureUntil.TryGetValue(p.Id, out var lu) && _m.Tick < lu) { MoveToward(p, _lureGoal[p.Id], false); return; }

            // revive a downed teammate
            // the nearest warden runs to them from anywhere in the building (owner 2026-10-14: nobody came when the
            // fallen one was far away); the others keep working
            var downed = _m.Players.Where(o => o.Life == LifeState.Downed && o.WakeAtTick < 0).OrderBy(o => Vec2.Distance(o.Pos, p.Pos)).FirstOrDefault();
            bool nearestToThem = downed != null && !_m.Players.Any(o => o != p && o.IsBot && o.Active && o.HiddenIn == null
                                                                       && Vec2.Distance(o.Pos, downed.Pos) < Vec2.Distance(p.Pos, downed.Pos));
            if (downed != null && nearestToThem && Vec2.Distance(e.Pos, downed.Pos) > 6f)
            {
                MoveToward(p, downed.Pos, true);
                return;
            }

            // after binding: escape
            if (e.Bound) { MoveToward(p, _m.Map.Escape.Center, true); return; }

            // the buddy (owner 2026-10-14: "they ignore me"): one teammate stays with the player and searches the room
            // they are in; the others spread out through the building
            if (_m.HasHuman && IsBuddy(p))
            {
                var human = _m.Players.FirstOrDefault(o => !o.IsBot && !o.Away && o.Active);
                if (human != null && human.HiddenIn == null)
                {
                    float range = _m.Controller.Teammates.BuddyRangeM;
                    float d = Vec2.Distance(p.Pos, human.Pos);
                    if (d > range)
                    {
                        // catch up: walk briskly, run if far behind
                        var behind = new Vec2(human.Pos.X - (float)Math.Cos(human.Facing) * 2f, human.Pos.Y - (float)Math.Sin(human.Facing) * 2f, human.Pos.Floor);
                        if (_m.Map.Blocked(behind) || _m.RoomOf(behind) != _m.RoomOf(human.Pos)) behind = human.Pos;
                        MoveToward(p, behind, d > range * 2.5f, d > range * 1.5f ? (float?)null : Pace);
                        return;
                    }
                    MoveToward(p, SearchPoint(p, _m.RoomOf(human.Pos)), false, Pace);
                    return;
                }
            }

            // carrying a component: take it to the anchor (if known)
            // Only enter the lair to bind once the team holds every component and has marked the
            // visible Laws; until then the lair is the most dangerous room in the building.
            bool teamHasAll = _m.Components.All(c => c.Delivered || (c.CarriedBy != null && _m.PlayerById(c.CarriedBy)!.Active));
            bool marksDone = _m.Laws.All(l => _m.MarkedLaws.Contains(l.Def.Id));
            if (teamHasAll && marksDone && _m.AnchorFound)
            {
                var anchor = _m.Map.Room(_m.LairRoomId);
                MoveToward(p, Jitter(anchor.Center, p.Index), false, Pace);
                return;
            }

            // fetch a needed component
            var want = _m.Components
                .Where(c => c.CarriedBy == null && !c.Delivered && WantsComponent(p, c))
                .OrderBy(c => Vec2.Distance(p.Pos, _m.Map.Room(c.RoomId).Center)).FirstOrDefault();
            if (want != null && _m.Components.Count(c => c.CarriedBy == null && !c.Delivered && WantsComponent(p, c)) > 0
                && (p.Index % 2 == 0 || _m.MarkedLaws.Count >= 1))
            {
                MoveToward(p, _m.Map.Room(want.RoomId).Center, false, Pace);
                return;
            }

            // explore: split up, each bot heads to a different unvisited room
            var target = PickExploreRoom(p);
            if (target != null) { MoveToward(p, target == _m.RoomOf(p.Pos) ? SearchPoint(p, target) : Jitter(target.Center, p.Index), false, Pace); return; }

            // nothing to do: find the anchor or wait in the hub
            if (!_m.AnchorFound)
            {
                var lairs = _m.Map.Rooms.Where(r => r.Def.LairCandidate).ToList();
                var lair = lairs[(p.Index + _m.Tick / SimTime.Seconds(30)) % lairs.Count];
                MoveToward(p, lair.Center, false, Pace);
                return;
            }
            // Laws still unsolved: keep sweeping the building (each bot on its own round, 20 s per room)
            if (!marksDone)
            {
                var rooms = _m.Map.Rooms;
                var sweep = rooms[(p.Index * 3 + _m.Tick / SimTime.Seconds(20)) % rooms.Count];
                MoveToward(p, sweep == _m.RoomOf(p.Pos) ? SearchPoint(p, sweep) : sweep.Center, false, Pace);
                return;
            }
            MoveToward(p, Jitter(_m.Map.Hub.Center, p.Index), false, Pace);
        }

        public bool WantsComponent(Player p, PlacedComponent c)
        {
            // Like real players, bots carry anything that might be a binding component once they
            // understand what binding needs (at least one Law marked). Decoy items do not exist.
            return _m.MarkedLaws.Count > 0 || _m.HiddenLawRevealed;
        }

        private Room? PickExploreRoom(Player p)
        {
            var visitedByTeam = new HashSet<string>(_m.Players.SelectMany(x => x.VisitedRooms));
            var unfound = new HashSet<string>(_m.Clues.Where(c => !c.Found && !c.NeedsWitness && c.AvailableFromStart).Select(c => c.RoomId));
            var candidates = _m.Map.Rooms.Where(r => (!visitedByTeam.Contains(r.Id) || unfound.Contains(r.Id)) && (r.Def.ClueSockets > 0 || r.Def.LairCandidate)).ToList();
            if (candidates.Count == 0) return null;
            // split: each bot prefers rooms whose index matches its own modulo team size
            int team = Math.Max(1, _m.Players.Count(x => x.IsBot));
            var mine = candidates.Where(r => r.Index % team == p.Index % team).ToList();
            var pool = mine.Count > 0 ? mine : candidates;
            // stay in the current room long enough to pick up clues
            var here = _m.RoomOf(p.Pos);
            // keep searching here while it still holds an unfound clue (searching takes 6-12 s)
            if (unfound.Contains(here.Id) && TicksInRoom(p) < SimTime.Seconds(14)) return here;
            if (pool.Contains(here) && TicksInRoom(p) < SimTime.Seconds(4)) return here;
            return pool.OrderBy(r => _m.Map.PathLength(p.Pos, r.Center, _m.PlayerDoorPassable, out _)).First();
        }

        private void Flee(Player p)
        {
            var e = _m.Entity;
            var room = _m.RoomOf(p.Pos);
            // hide if a hide spot is right here and it cannot see us
            var hide = room.Def.Hides.FirstOrDefault();
            bool unseen = !e.MemoryOf(p.Id).SeenNow;
            if (hide != null && unseen && _m.RngBots.NextFloat() < 0.5f)
            {
                p.Pos = new Vec2(hide.Pos[0], hide.Pos[1], room.Floor);
                p.HiddenIn = hide.Id;
                _hideUntil[p.Id] = _m.Tick + SimTime.Seconds(10);
                _m.Emit("hid", p.Id, hide.Id);
                return;
            }
            // run to the reachable room that is farthest from the entity, preferring routes it cannot follow
            Room best = room;
            float bestScore = float.MinValue;
            foreach (var door in room.Doors)
            {
                if (!_m.PlayerDoorPassable(door)) continue;
                var next = door.Other(room);
                float score = Vec2.Distance(next.Center, e.Pos) - Vec2.Distance(room.Center, e.Pos);
                if (!_m.EntityDoorPassable(door, false)) score += 15f; // a Law blocks it for the entity
                foreach (var law in _m.Laws)
                    if (_m.MarkedLaws.Contains(law.Def.Id) || Suspects(law.Def.Id)) score += law.FleeRoomBonus(_m, next);
                if (score > bestScore) { bestScore = score; best = next; }
            }
            p.Sprinting = true;
            MoveToward(p, best == room ? room.Clamp(p.Pos + (p.Pos - e.Pos).Normalized() * 4f) : best.Center, true);
        }

        public void OnLure(Room from)
        {
            // the nearest bot that does not know the mimic Law walks toward the "teammate" voice
            if (Knows("mimics_last_voice")) return;
            var bot = _m.Players.Where(p => p.IsBot && p.Active).OrderBy(p => Vec2.Distance(p.Pos, from.Center)).FirstOrDefault();
            if (bot == null) return;
            _lureUntil[bot.Id] = _m.Tick + SimTime.Seconds(8);
            _lureGoal[bot.Id] = from.Center;
            _m.Emit("lured", bot.Id, from.Id);
        }

        // ---------------- legs ----------------

        public void MoveToward(Player p, Vec2 goal, bool sprint) => MoveToward(p, goal, sprint, null);

        /// <summary>A searching walk when a person plays (their teammates do not jog everywhere); bot-only matches keep the walk.</summary>
        private float? Pace => _m.HasHuman ? _m.Controller.Teammates.SearchSpeed : (float?)null;

        /// <summary>The first active teammate (lowest index) is the player's buddy.</summary>
        public bool IsBuddy(Player p) => p == _m.Players.FirstOrDefault(o => o.IsBot && o.Active);

        /// <summary>Walk (at <paramref name="pace"/> m/s, else the controller's walk) or run toward a goal.</summary>
        public void MoveToward(Player p, Vec2 goal, bool sprint, float? pace)
        {
            sprint = Rules.Stamina.Step(ref p.Stamina, ref p.Exhausted, sprint, SimTime.Dt, _m.Controller.Stamina);
            p.Sprinting = sprint;
            var path = _m.Map.FindPath(p.Pos, goal, _m.PlayerDoorPassable);
            if (path == null || path.Count == 0) return;
            float step = (sprint ? _m.Controller.Speeds.Sprint : pace ?? _m.Controller.Speeds.Walk) * SimTime.Dt;
            var pos = p.Pos;
            int i = 0;
            while (step > 0 && i < path.Count)
            {
                var w = path[i];
                if (w.Floor != pos.Floor) { pos = w; i++; continue; }
                var aim = _m.Map.Steer(pos, w);                       // around the beds and tubs, not through them
                if (aim.X != w.X || aim.Y != w.Y)
                {
                    float da = Vec2.Distance(pos, aim);
                    var dirA = (aim - pos).Normalized();
                    float stepA = Math.Min(step, da);
                    pos = new Vec2(pos.X + dirA.X * stepA, pos.Y + dirA.Y * stepA, pos.Floor);
                    p.Facing = (float)Math.Atan2(dirA.Y, dirA.X);
                    step -= stepA;
                    if (stepA < 1e-4f) break;
                    continue;
                }
                float d = Vec2.Distance(pos, w);
                if (d <= step) { pos = w; step -= d; i++; continue; }
                var dir = (w - pos).Normalized();
                pos = new Vec2(pos.X + dir.X * step, pos.Y + dir.Y * step, pos.Floor);
                p.Facing = (float)Math.Atan2(dir.Y, dir.X);
                step = 0;
            }
            p.Pos = Separate(p, pos);
        }

        /// <summary>
        /// Wardens keep apart (owner 2026-10-14: teammates walked through each other and through the player): a walker
        /// inside another's personal space is eased out of it, never into furniture. Deterministic: fixed player order.
        /// </summary>
        private Vec2 Separate(Player p, Vec2 pos)
        {
            if (!_m.HasHuman) return pos;
            float sep = _m.Controller.Teammates.SeparationM;
            foreach (var o in _m.Players)
            {
                if (o == p || !o.Active || o.HiddenIn != null || o.Pos.Floor != pos.Floor) continue;
                float d = Vec2.Distance(o.Pos, pos);
                if (d >= sep) continue;
                var away = d > 1e-3f ? (pos - o.Pos).Normalized() : new Vec2((float)Math.Cos(p.Index * 2.1), (float)Math.Sin(p.Index * 2.1), pos.Floor);
                var pushed = new Vec2(pos.X + away.X * (sep - d) * 0.5f, pos.Y + away.Y * (sep - d) * 0.5f, pos.Floor);
                if (!_m.Map.Blocked(pushed) && _m.RoomOf(pushed) == _m.RoomOf(pos)) pos = pushed;
            }
            return pos;
        }

        /// <summary>
        /// Searching a room is walking it (owner 2026-10-14: a teammate stood at a door for twelve seconds): round the
        /// room's corners, 1.2 m in from the walls, a new corner every 4 s, each warden starting at a different one.
        /// </summary>
        private Vec2 SearchPoint(Player p, Room r)
        {
            int k = (_m.Tick / SimTime.Seconds(4) + p.Index * 2) % 5;
            float inX = Math.Min(1.2f, r.W * 0.3f), inY = Math.Min(1.2f, r.D * 0.3f);
            float x0 = r.X + inX, x1 = r.X + r.W - inX, y0 = r.Y + inY, y1 = r.Y + r.D - inY;
            // (a corner can fall on furniture or a stair hole: the nearest spot that can be stood on)
            return _m.Map.Unblock(k switch
            {
                0 => new Vec2(x0, y0, r.Floor),
                1 => new Vec2(x1, y0, r.Floor),
                2 => new Vec2(x1, y1, r.Floor),
                3 => new Vec2(x0, y1, r.Floor),
                _ => r.Center,
            });
        }

        private static Vec2 Jitter(Vec2 c, int i) => new Vec2(c.X + (i % 2 == 0 ? -1.2f : 1.2f), c.Y + (i < 2 ? -1f : 1f), c.Floor);
    }
}
