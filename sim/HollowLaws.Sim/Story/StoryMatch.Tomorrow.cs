using System.Collections.Generic;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// Tomorrow (research/31 §4.1, §6): the scene. The inner match runs the Echo exactly as Hollow Laws runs the Matron;
    /// this file only adds what the story needs, and never touches the Echo's position, path or target (CLAUDE.md rule 4):
    ///   the case clues (read with <see cref="StoryCommandKind.InspectClue"/>, saved into the case progress),
    ///   the victim's echoes (timed presentation events; the Echo's Law may follow them: Match.Options.VictimRoute),
    ///   the Echo's own sounds and moments, passed on as story events for the presentation (online too),
    ///   "understood too much": after N key clues the street door buzzes and someone climbs the stairs (timed sound
    ///   events in rooms), and the Echo wakes and stops keeping its distance (Match.WakeEntity / Rouse: cues, never a
    ///   position), and the end of the scene: the crew leaves by the exit (everything read is kept), or time runs out or
    ///   nobody is left standing ("taken"): then what was read after "understood too much" is lost (it never left the
    ///   building). Leaving with what you have, or staying for the rest, is a real choice.
    /// </summary>
    public sealed partial class StoryMatch
    {
        /// <summary>Inner match events the presentation needs (the Echo's travel, its windups, the imitation, the Wardens'
        /// hands on clocks and the safelight), re-emitted as story events in the same tick (online they reach every phone).</summary>
        public static readonly HashSet<string> ForwardedKinds = new HashSet<string>
        {
            "echo_enter", "echo_travel", "echo_windup", "echo_emerge", "echo_turned_back", "lift_rattle",
            "imitation_start", "imitation_line", "imitation_end",
            "clock_wound", "clock_stopped", "safelight_on", "safelight_off",
            "attack_windup", "attack_hit", "attack_miss", "downed", "woken", "spotted", "ability",
            "away", "returned", "left",          // D-21 seats in Tomorrow: the HUD names who stepped away or came back
        };

        private int _innerCursor;
        private int _understoodTick = -1;
        private int _soundNext;
        /// <summary>Clues read after "understood too much": kept only if the crew leaves by the exit.</summary>
        private readonly List<string> _unsecured = new List<string>();
        public IReadOnlyList<string> UnsecuredClues => _unsecured;
        public int UnderstoodTick => _understoodTick;

        public int KeyCluesFound
        {
            get
            {
                int n = 0;
                foreach (var c in Scenario.Def.Clues) if (c.Key && Progress.Clues.Contains(c.Id)) n++;
                return n;
            }
        }

        /// <summary>The case's echoes as the Echo's route (law.repeats_victims_route reads it): room and tick of each.</summary>
        private static List<RouteStopDef>? VictimRoute(TomorrowStageDef t)
        {
            if (t.Echoes.Count == 0) return null;
            var route = new List<RouteStopDef>();
            foreach (var e in t.Echoes) route.Add(new RouteStopDef { AtTick = SimTime.Seconds(e.AtS), Room = e.Room, Cue = e.Presentation });
            return route;
        }

        /// <summary>The scene's Law-clue rooms that this map has (a fixture map may lack some).</summary>
        private static List<string>? ClueRoomsOn(MapDef map, List<string> rooms)
        {
            var list = new List<string>();
            foreach (var r in rooms) if (map.Rooms.Exists(x => x.Id == r && x.ClueSockets > 0)) list.Add(r);
            return list.Count > 0 ? list : null;
        }

        private void StepTomorrow()
        {
            var m = Tomorrow!;
            Bots.TickTomorrow();
            m.Step();
            ForwardInnerEvents(m);
            var echoes = Scenario.Def.Stages.Tomorrow.Echoes;
            while (_echoNext < echoes.Count && Tick >= SimTime.Seconds(echoes[_echoNext].AtS))
            {
                var e = echoes[_echoNext++];
                Emit("echo", e.Room, e.Presentation);
            }
            PlayUnderstood();
            StepUnease();
            Tick++;
            if (Tick >= Scenario.TomorrowTicks) { EndTomorrow("time"); return; }
            bool anyone = false;
            foreach (var p in m.Players) if (p.Active || p.WakeAtTick >= 0 || p.Away) { anyone = true; break; }
            if (!anyone || m.Outcome != MatchOutcome.Running) EndTomorrow("taken");
        }

        private void ForwardInnerEvents(Match m)
        {
            if (_innerCursor > m.Events.Count) _innerCursor = 0;
            for (; _innerCursor < m.Events.Count; _innerCursor++)
            {
                var e = m.Events[_innerCursor];
                if (ForwardedKinds.Contains(e.Kind)) Events.Add(new SimEvent { Tick = Tick, Kind = e.Kind, Actor = e.Actor, Detail = e.Detail });
            }
        }

        /// <summary>The "understood too much" sounds, each at its time after the moment, in its room ("understood_cue").</summary>
        private void PlayUnderstood()
        {
            if (_understoodTick < 0) return;
            var sounds = Scenario.Def.Stages.Tomorrow.UnderstoodSounds;
            while (_soundNext < sounds.Count && Tick >= _understoodTick + SimTime.Seconds(sounds[_soundNext].AtS))
            {
                var u = sounds[_soundNext++];
                Emit("understood_cue", u.Room, u.Cue);
            }
        }

        private void EndTomorrow(string reason)
        {
            Finished = true;
            if (reason != "left" && _unsecured.Count > 0)
            {
                // it never left the building: what was learnt after it noticed you is gone
                foreach (var c in _unsecured) Progress.Clues.Remove(c);
                Emit("clues_lost", "story", _unsecured.Count + " " + string.Join(",", _unsecured));
                _unsecured.Clear();
            }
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
            if (Understood) _unsecured.Add(clueId);
            Emit("story_clue", playerId, clueId);
            UneaseClue(playerId, clueId);
            if (!Understood && KeyCluesFound >= Scenario.Def.Stages.Tomorrow.UnderstoodAfterKeyClues)
            {
                Understood = true;
                _understoodTick = Tick;
                _soundNext = 0;
                Emit("understood_too_much", "director", "the street door buzzes; someone climbs the stairs");
                Tomorrow.WakeEntity("understood_too_much");
                Tomorrow.Brain.Roused = true;                   // it stops keeping its distance (a budget, never a position)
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

        private void WriteTomorrowState(State.StateWriter w)
        {
            w.Int(_understoodTick);
            w.Int(_soundNext);
            w.VarU((ulong)_unsecured.Count);
            foreach (var c in _unsecured) w.Str(c);
            WriteUneaseState(w);
        }

        private void ReadTomorrowState(State.StateReader r)
        {
            _understoodTick = r.Int();
            _soundNext = r.Int();
            _unsecured.Clear();
            for (int n = r.Count(256); n > 0; n--) _unsecured.Add(r.StrNotNull());
            ReadUneaseState(r);
            _innerCursor = 0;                                     // the restored match's event log starts empty
        }
    }
}
