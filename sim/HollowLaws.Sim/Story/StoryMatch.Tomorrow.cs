using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// Tomorrow (research/31 §4.1, §6): the scene. The inner match runs the Echo exactly as Hollow Laws runs the Matron;
    /// this file only adds what the story needs, and never touches the Echo's position, path or target (CLAUDE.md rule 4):
    ///   the case clues (read with <see cref="StoryCommandKind.InspectClue"/>, saved into the case progress),
    ///   the victim's echoes (timed presentation events),
    ///   "understood too much": after N key clues the street door buzzes and the Echo wakes (Match.WakeEntity: a cue, not
    ///   a position), and the end of the scene (the crew leaves by the exit, time runs out, or nobody is left standing).
    /// </summary>
    public sealed partial class StoryMatch
    {
        public int KeyCluesFound
        {
            get
            {
                int n = 0;
                foreach (var c in Scenario.Def.Clues) if (c.Key && Progress.Clues.Contains(c.Id)) n++;
                return n;
            }
        }

        private void StepTomorrow()
        {
            var m = Tomorrow!;
            Bots.TickTomorrow();
            m.Step();
            var echoes = Scenario.Def.Stages.Tomorrow.Echoes;
            while (_echoNext < echoes.Count && Tick >= SimTime.Seconds(echoes[_echoNext].AtS))
            {
                var e = echoes[_echoNext++];
                Emit("echo", e.Room, e.Presentation);
            }
            Tick++;
            if (Tick >= Scenario.TomorrowTicks) { EndTomorrow("time"); return; }
            bool anyone = false;
            foreach (var p in m.Players) if (p.Active || p.WakeAtTick >= 0 || p.Away) { anyone = true; break; }
            if (!anyone || m.Outcome != MatchOutcome.Running) EndTomorrow("taken");
        }

        private void EndTomorrow(string reason)
        {
            Finished = true;
            if (Progress.Stage < CaseStage.TomorrowDone) Progress.Stage = CaseStage.TomorrowDone;
            Emit("stage_end", "tomorrow", reason);
        }

        /// <summary>Read a case clue in the scene: in its room, or within a metre of it; once per case.</summary>
        public bool InspectClue(string playerId, string? clueId)
        {
            if (Tomorrow == null || Finished || clueId == null) return false;
            var p = Tomorrow.PlayerById(playerId);
            int ci = Scenario.ClueIndex(clueId);
            if (p == null || !p.Active || ci < 0 || Progress.Clues.Contains(clueId)) return false;
            var clue = Scenario.Def.Clues[ci];
            if (!Map.TryRoom(clue.Room, out var room)) return false;
            bool near = p.Pos.Floor == room.Floor && p.Pos.X > room.X - 1f && p.Pos.X < room.X + room.W + 1f
                        && p.Pos.Y > room.Y - 1f && p.Pos.Y < room.Y + room.D + 1f;
            if (!near) return false;
            Progress.Clues.Add(clueId);
            Emit("story_clue", playerId, clueId);
            if (!Understood && KeyCluesFound >= Scenario.Def.Stages.Tomorrow.UnderstoodAfterKeyClues)
            {
                Understood = true;
                Emit("understood_too_much", "director", "the street door buzzes; someone climbs the stairs");
                Tomorrow.WakeEntity("understood_too_much");
            }
            return true;
        }

        /// <summary>The crew leaves the scene: every Warden still standing must be in the exit room.</summary>
        public bool LeaveScene(string playerId)
        {
            if (Tomorrow == null || Finished || Tomorrow.PlayerById(playerId) == null) return false;
            var exit = Scenario.Def.Stages.Tomorrow.ExitRoom;
            foreach (var p in Tomorrow.Players)
                if (p.Active && Tomorrow.RoomOf(p.Pos).Id != exit) return false;
            EndTomorrow("left");
            return true;
        }
    }
}
