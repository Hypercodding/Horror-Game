using System;
using System.Collections.Generic;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.State;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// Headless Wardens that play a case for tests and balancing (deterministic, no randomness).
    ///   Tomorrow: the case clues are shared round-robin; each bot walks to its clues' rooms, reads them, then goes to the
    ///     exit; when every bot is there (and no human plays) they leave the scene.
    ///   Today/Deadline: the plan (intervention ids) is shared round-robin. For each: first raise the person's trust if the
    ///     intervention needs it (talk, taking the friendliest choice, only where the person won't resent being found),
    ///     then go where it is possible and wait for it (and for anyone who must not see it to be off that floor), then do
    ///     it; an engage is held to the end of its window; afterwards go to bot_after_room if the data names one.
    /// They take what they are told: a plan that cannot work is played and fails, which is what the tests check.
    /// </summary>
    public sealed partial class StoryBots
    {
        private enum TaskKind : byte { Clue, Exit, TalkUp, Act, Engage, GoTo }

        private struct BotTask
        {
            public TaskKind Kind;
            public string Target;
            public int Arg;
        }

        private sealed class Bot
        {
            public string Id = "";
            public int Index;
            public readonly List<BotTask> Tasks = new List<BotTask>();
            public int TaskIndex;
            public int Wait;
            // Tomorrow, skill 1+: running from the Echo; skill 2: reading a Law clue in the room
            public int FleeUntil;
            public Vec2 FleeTo;
            public int LawRead;
        }

        public const float WalkSpeed = 2.5f;
        private const int ReadTicks = 20;
        /// <summary>Skilled bots (BotSkill 1+) read as long as a person does (P4 balance).</summary>
        private const int ReadTicksSkilled = 160;
        private int ReadFor => _s.Options.BotSkill >= 1 ? ReadTicksSkilled : ReadTicks;
        private readonly StoryMatch _s;
        private readonly List<Bot> _bots = new List<Bot>();

        public StoryBots(StoryMatch s)
        {
            _s = s;
            var o = s.Options;
            for (int i = o.Humans; i < o.Humans + o.Bots; i++) _bots.Add(new Bot { Id = "p" + (i + 1), Index = i });
            if (_bots.Count == 0) return;
            var def = s.Scenario.Def;
            if (s.Tomorrow != null)
            {
                for (int c = 0; c < def.Clues.Count; c++)
                    _bots[c % _bots.Count].Tasks.Add(new BotTask { Kind = TaskKind.Clue, Target = def.Clues[c].Id });
                foreach (var b in _bots) b.Tasks.Add(new BotTask { Kind = TaskKind.Exit, Target = def.Stages.Tomorrow.ExitRoom });
                return;
            }
            for (int k = 0; k < o.BotPlan.Count; k++)
            {
                var b = _bots[k % _bots.Count];
                var iv = s.Scenario.Intervention(o.BotPlan[k]);
                if (iv.Person != null && iv.MinTrust.HasValue && s.Person(iv.Person).Trust < iv.MinTrust.Value)
                    b.Tasks.Add(new BotTask { Kind = TaskKind.TalkUp, Target = iv.Person, Arg = iv.MinTrust.Value });
                b.Tasks.Add(new BotTask { Kind = iv.Kind == "engage" ? TaskKind.Engage : TaskKind.Act, Target = iv.Id });
                if (iv.BotAfterRoom != null) b.Tasks.Add(new BotTask { Kind = TaskKind.GoTo, Target = iv.BotAfterRoom });
            }
        }

        public bool IsBot(string id)
        {
            foreach (var b in _bots) if (b.Id == id) return true;
            return false;
        }

        // ---------------- Tomorrow ----------------

        public void TickTomorrow()
        {
            var m = _s.Tomorrow!;
            int atExit = 0, active = 0;
            foreach (var b in _bots)
            {
                var p = m.PlayerById(b.Id);
                if (p == null || !p.Active) continue;
                active++;
                while (b.TaskIndex < b.Tasks.Count)
                {
                    var t = b.Tasks[b.TaskIndex];
                    bool skip = t.Kind == TaskKind.Clue && (_s.Progress.Clues.Contains(t.Target) || (_s.Options.BotsLeaveWhenUnderstood && _s.Understood));
                    if (!skip) break;
                    b.TaskIndex++;
                    b.Wait = 0;
                }
                if (_s.Options.BotSkill >= 1 && Evade(m, b, p)) continue;
                if (_s.Options.BotSkill >= 2 && Learn(m, b, p)) continue;
                if (_s.Options.BotSkill >= 3) AvoidHerRoute(m, b);
                if (b.TaskIndex >= b.Tasks.Count) continue;
                var task = b.Tasks[b.TaskIndex];
                if (task.Kind == TaskKind.Clue)
                {
                    var clue = _s.Scenario.Def.Clues[_s.Scenario.ClueIndex(task.Target)];
                    var room = m.Map.Room(clue.Room);
                    if (m.RoomOf(p.Pos) == room)
                    {
                        if (_s.Options.BotSkill >= 3 && b.Wait == 0 && UseLawsBeforeReading(m, b, p, room)) continue;
                        if (++b.Wait >= ReadFor) { _s.InspectClue(b.Id, clue.Id); b.TaskIndex++; b.Wait = 0; }
                        continue;
                    }
                    MoveTomorrow(m, p, Spot(room, b.Index));
                }
                else
                {
                    var room = m.Map.Room(task.Target);
                    if (m.RoomOf(p.Pos) == room) { atExit++; continue; }
                    MoveTomorrow(m, p, Spot(room, b.Index));
                }
            }
            // the crew leaves together; with a person playing, they decide when (LeaveScene)
            if (_s.Options.Humans == 0 && active > 0 && atExit == active) _s.LeaveScene(_bots[0].Id);
        }

        private void MoveTomorrow(Match m, Player p, Vec2 goal) => MoveTomorrow(m, p, goal, WalkSpeed);

        private void MoveTomorrow(Match m, Player p, Vec2 goal, float speed)
        {
            var path = m.Map.FindPath(p.Pos, goal, m.PlayerDoorPassable);
            if (path == null) return;
            int step = 0;
            float facing = p.Facing;
            var to = StoryMatch.Advance(m.Map, p.Pos, path, ref step, speed * SimTime.Dt, ref facing);
            m.SetInput(p.Id, new PlayerInput { Pos = to, Facing = facing, Sprinting = speed > WalkSpeed });
        }

        private static Vec2 Spot(World.Room r, int i)
        {
            var c = r.Center;
            return r.Clamp(new Vec2(c.X + (i % 2 == 0 ? -0.6f : 0.6f), c.Y + (i < 2 ? -0.5f : 0.5f), r.Floor));
        }

        // ---------------- Today / Deadline ----------------

        public void TickLiving()
        {
            foreach (var b in _bots)
            {
                var p = _s.PlayerById(b.Id);
                if (p == null || b.TaskIndex >= b.Tasks.Count) continue;
                if (b.Wait > 0) b.Wait--;
                var t = b.Tasks[b.TaskIndex];
                switch (t.Kind)
                {
                    case TaskKind.TalkUp: TalkUp(b, p, t); break;
                    case TaskKind.Act: Act(b, p, t); break;
                    case TaskKind.Engage: Engage(b, p, t); break;
                    case TaskKind.GoTo:
                        var room = _s.Map.Room(t.Target);
                        if (_s.RoomOf(p.Pos) == room) Next(b);
                        else MoveLiving(p, Spot(room, b.Index), 0f);
                        break;
                }
            }
        }

        private void Next(Bot b) { b.TaskIndex++; b.Wait = 0; }

        private void GiveUp(Bot b, string what, string why)
        {
            _s.Emit("bot_gave_up", b.Id, what + " " + why);
            Next(b);
        }

        private void TalkUp(Bot b, StoryPlayer p, BotTask t)
        {
            var a = _s.Person(t.Target);
            if (a.Trust >= t.Arg) { Next(b); return; }
            // the intervention this talk prepares: give up with it when its window closes
            var iv = _s.Scenario.Intervention(b.Tasks[b.TaskIndex + 1].Target);
            if (_s.Tick >= _s.Scenario.TickAt(iv.To)) { GiveUp(b, "talk " + a.Id, "too late"); return; }
            if (a.Offsite || _s.InPrivateRoom(a)) return;                 // wait for them somewhere they won't mind you
            if (!_s.CanTalk(p, a)) { MoveLiving(p, a.Pos, 1.2f); return; }
            if (b.Wait > 0) return;
            var line = _s.CurrentLine(a);
            if (line == null) return;
            var best = line.Choices[0];
            foreach (var c in line.Choices) if (c.Trust > best.Trust) best = c;
            _s.Talk(p.Id, a.Id, best.Id);
            b.Wait = 20;
        }

        private void Act(Bot b, StoryPlayer p, BotTask t)
        {
            var iv = _s.Scenario.Intervention(t.Target);
            foreach (var d in _s.Done) if (d.Id == iv.Id) { Next(b); return; }
            if (_s.Tick >= _s.Scenario.TickAt(iv.To)) { GiveUp(b, iv.Id, "too late"); return; }
            var room = _s.Map.Room(iv.Rooms[0]);
            // anyone who must not be there: wait until they are off that floor
            foreach (var pid in iv.BlockedIfPresent)
            {
                var x = _s.Person(pid);
                if (!x.Offsite && x.Pos.Floor == room.Floor) return;
            }
            if (!iv.Rooms.Contains(_s.RoomIdOf(p.Pos))) { MoveLiving(p, Spot(room, b.Index), 0f); return; }
            if (_s.WhyNot(p.Id, iv.Id) == null) { _s.Intervene(p.Id, iv.Id); Next(b); }
        }

        private void Engage(Bot b, StoryPlayer p, BotTask t)
        {
            var iv = _s.Scenario.Intervention(t.Target);
            var a = _s.Person(iv.Person!);
            if (_s.Tick >= _s.Scenario.TickAt(iv.To))
            {
                if (a.EngagedBy == p.Id) _s.Release(p.Id, iv.Id);
                Next(b);
                return;
            }
            if (a.EngagedBy == p.Id) { MoveLiving(p, a.Pos, 1.0f); return; }
            if (a.Offsite || _s.InPrivateRoom(a)) return;
            MoveLiving(p, a.Pos, 1.0f);
            if (_s.WhyNot(p.Id, iv.Id) == null) _s.Intervene(p.Id, iv.Id);
        }

        /// <summary>Walk toward a point, stopping <paramref name="stopM"/> short of it.</summary>
        private void MoveLiving(StoryPlayer p, Vec2 goal, float stopM)
        {
            if (stopM > 0 && p.Pos.Floor == goal.Floor && Vec2.Distance(p.Pos, goal) <= stopM) return;
            var path = _s.Map.FindPath(p.Pos, goal, d => !d.Backstage);
            if (path == null) return;
            if (stopM > 0 && path.Count > 0)
            {
                // stop short of the person, on the line toward them
                var last = path[path.Count - 1];
                var prev = path.Count > 1 ? path[path.Count - 2] : p.Pos;
                if (prev.Floor == last.Floor)
                {
                    float d = Vec2.Distance(prev, last);
                    if (d > stopM) path[path.Count - 1] = prev + (last - prev).Normalized() * (d - stopM);
                    else path.RemoveAt(path.Count - 1);
                }
            }
            int step = 0;
            float facing = p.Facing;
            p.Pos = StoryMatch.Advance(_s.Map, p.Pos, path, ref step, WalkSpeed * SimTime.Dt, ref facing);
            p.Facing = facing;
        }

        // ---------------- snapshot ----------------

        internal void WriteState(StateWriter w)
        {
            w.VarU((ulong)_bots.Count);
            foreach (var b in _bots)
            {
                w.Str(b.Id); w.Int(b.TaskIndex); w.Int(b.Wait); w.Int(b.FleeUntil); w.Vec(b.FleeTo); w.Int(b.LawRead);
                w.VarU((ulong)b.Tasks.Count);
                foreach (var t in b.Tasks) { w.Byte((byte)t.Kind); w.Str(t.Target); w.Int(t.Arg); }
            }
        }

        internal void ReadState(StateReader r)
        {
            int n = r.Count(16);
            if (n != _bots.Count) throw new StateException("story bot count differs");
            foreach (var b in _bots)
            {
                if (r.StrNotNull() != b.Id) throw new StateException("story bot order differs");
                b.TaskIndex = r.Int();
                b.Wait = r.Int();
                b.FleeUntil = r.Int(); b.FleeTo = r.Vec(); b.LawRead = r.Int();
                b.Tasks.Clear();
                for (int n2 = r.Count(4096); n2 > 0; n2--) b.Tasks.Add(new BotTask { Kind = (TaskKind)r.Byte(), Target = r.StrNotNull(), Arg = r.Int() });
            }
        }
    }
}
