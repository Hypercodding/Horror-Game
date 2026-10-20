using System;
using System.Collections.Generic;
using HollowLaws.Sim.Data;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// Turns a case from data/scenarios/ (already deserialised by ContentLoader into <see cref="Content.Scenarios"/>)
    /// into a runnable <see cref="Scenario"/>, after checking it against the content and the map it will run on.
    /// tools/validate checks the same things with file:line messages; this is the sim's own guard.
    /// </summary>
    public static class ScenarioLoader
    {
        /// <summary>Load and check a case. <paramref name="mapId"/> overrides the case's map (tests use a fixture).</summary>
        public static Scenario Load(Content content, string scenarioId, string? mapId = null)
        {
            if (!content.Scenarios.TryGetValue(scenarioId, out var def))
                throw new KeyNotFoundException("scenario " + scenarioId + " (data/scenarios/)");
            var errors = Check(content, def, mapId ?? def.Map);
            content.Leads.TryGetValue(scenarioId, out var leads);
            if (leads != null && content.Maps.TryGetValue(mapId ?? def.Map, out var map)) errors.AddRange(LeadBook.Check(def, leads, map));
            if (errors.Count > 0) throw new InvalidOperationException($"{scenarioId}: " + string.Join("; ", errors));
            var s = new Scenario(def);
            if (leads != null) s.Leads = new LeadBook(leads, s);
            return s;
        }

        /// <summary>Every problem with a case, as text (empty when it is good).</summary>
        public static List<string> Check(Content content, CaseDef s, string mapId)
        {
            var err = new List<string>();
            if (!content.Maps.TryGetValue(mapId, out var map)) { err.Add("unknown map " + mapId); return err; }
            var rooms = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in map.Rooms) rooms.Add(r.Id);
            var people = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in s.People) if (!people.Add(p.Id)) err.Add("duplicate person " + p.Id);
            var clues = new HashSet<string>(StringComparer.Ordinal);
            foreach (var c in s.Clues) if (!clues.Add(c.Id)) err.Add("duplicate clue " + c.Id);
            var truths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var t in s.Truths) truths.Add(t.Id);

            void Room(string? id, string where)
            {
                if (id != null && id != "offsite" && !rooms.Contains(id)) err.Add($"{where}: room {id} not in {mapId}");
            }
            void Person(string? id, string where)
            {
                if (id != null && !people.Contains(id)) err.Add($"{where}: unknown person {id}");
            }
            int Time(string? t, string where)
            {
                if (t == null) return -1;
                try { return StoryTime.Parse(t); }
                catch (FormatException e) { err.Add($"{where}: {e.Message}"); return -1; }
            }

            var tom = s.Stages.Tomorrow;
            if (!content.Bodies.ContainsKey(tom.Body)) err.Add("tomorrow: unknown body " + tom.Body);
            if (tom.Laws != null) foreach (var l in tom.Laws) if (!content.Laws.ContainsKey(l)) err.Add("tomorrow: unknown law " + l);
            Room(tom.ExitRoom, "tomorrow.exit_room");
            foreach (var e in tom.Echoes) Room(e.Room, "tomorrow.echoes");
            var fixtureIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var f in tom.Fixtures)
            {
                Room(f.Room, "tomorrow.fixtures " + f.Id);
                if (!fixtureIds.Add(f.Id)) err.Add("tomorrow.fixtures: duplicate id " + f.Id);
                if (f.Kind != "clock" && f.Kind != "mirror" && f.Kind != "safelight") err.Add($"tomorrow.fixtures {f.Id}: unknown kind {f.Kind}");
            }
            foreach (var u in tom.UnderstoodSounds) Room(u.Room, "tomorrow.understood_sounds " + u.Cue);
            foreach (var r in tom.LawClueRooms) Room(r, "tomorrow.law_clue_rooms");
            if (tom.Laws != null)
                foreach (var l in tom.Laws)
                {
                    if (!content.Laws.TryGetValue(l, out var law)) continue;
                    foreach (var kv in law.FixturesRequire)
                    {
                        int have = 0;
                        foreach (var f in tom.Fixtures) if (f.Kind == kv.Key) have++;
                        if (have < kv.Value) err.Add($"tomorrow: {l} needs {kv.Value} {kv.Key} fixture(s), the case places {have}");
                    }
                    if (law.Module == "repeats_victims_route" && tom.Echoes.Count == 0) err.Add($"tomorrow: {l} needs the victim's echoes");
                }
            Person(s.Victim, "victim");

            int t0 = Time(s.Stages.Today.From, "today.from"), t1 = Time(s.Stages.Today.To, "today.to");
            int d0 = Time(s.Stages.Deadline.From, "deadline.from"), d1 = Time(s.Stages.Deadline.To, "deadline.to");
            if (!(t0 < t1 && t1 <= d0 && d0 < d1)) err.Add("stages: today.from < today.to <= deadline.from < deadline.to must hold");
            if (s.Stages.Today.TicksPerMinute <= 0 || s.Stages.Deadline.TicksPerMinute <= 0) err.Add("stages: ticks_per_minute must be positive");
            void Light(string? l, string where)
            {
                if (l != null && Array.IndexOf(StoryLight.All, l) < 0) err.Add($"{where}: unknown light {l} ({string.Join(", ", StoryLight.All)})");
            }
            Light(s.Stages.Today.Light, "today.light");
            Light(s.Stages.Deadline.Light, "deadline.light");
            Light(s.Stages.Tomorrow.Light, "tomorrow.light");
            // The jump between Today and the Deadline (today.to < deadline.from) is not played: a window wholly inside it
            // (an event, an intervention, a line) could never open. Schedules may sit there (the night's off-stage truth).
            void Window(string? a, string? b, string where)
            {
                if (t1 >= d0 || a == null) return;
                int x = Time(a, where), y = b != null ? Time(b, where) : x + 1;
                if (x >= t1 && y <= d0) err.Add($"{where}: {a}..{b ?? a} lies inside the time jump {s.Stages.Today.To}..{s.Stages.Deadline.From} and can never happen");
            }

            foreach (var c in s.Clues)
            {
                Room(c.Room, c.Id);
                foreach (var t in c.Reveals) if (!truths.Contains(t)) err.Add($"{c.Id}: unknown truth {t}");
            }
            foreach (var p in s.People)
            {
                Room(p.Home, p.Id + ".home");
                Room(p.StartRoom, p.Id + ".start_room");
                Room(p.Awareness.Peephole, p.Id + ".peephole");
                int prev = -1;
                foreach (var e in p.Schedule)
                {
                    int a = Time(e.From, p.Id + ".schedule"), b = Time(e.To, p.Id + ".schedule");
                    if (a >= b || a < prev) err.Add($"{p.Id}: schedule {e.From}..{e.To} is empty, out of order or overlapping");
                    prev = b;
                    Room(e.Room, p.Id + ".schedule");
                    if (e.Route != null) foreach (var r in e.Route) Room(r, p.Id + ".route");
                    if ((e.Room == null) == (e.Route == null)) err.Add($"{p.Id}: a schedule entry needs a room or a route");
                }
                if (p.Hunt != null) foreach (var r in p.Hunt.Route) Room(r, p.Id + ".hunt");
                foreach (var n in p.OnNotice) foreach (var r in n.Rooms) Room(r, p.Id + ".on_notice");
                if (p.Trust < PersonAgent.MinTrust || p.Trust > PersonAgent.MaxTrust) err.Add($"{p.Id}: trust {p.Trust} out of range");
                foreach (var d in p.Dialogue)
                {
                    Time(d.From, d.Id); Time(d.To, d.Id);
                    if (d.From != null && d.To != null) Window(d.From, d.To, d.Id);
                    if (d.Choices.Count < 2 || d.Choices.Count > 3) err.Add($"{d.Id}: 2 or 3 choices");
                }
            }
            foreach (var e in s.Events)
            {
                int a = Time(e.At, e.Id), b = Time(e.Until, e.Id);
                if (b >= 0 && b <= a) err.Add($"{e.Id}: until {e.Until} is not after at {e.At}");
                Window(e.At, e.Until, e.Id);
                Person(e.Actor, e.Id); Person(e.Witness, e.Id); Room(e.Room, e.Id);
                if (e.Room != null && e.Actor == null) err.Add($"{e.Id}: room needs an actor");
                foreach (var m in e.Moves) { Person(m.Person, e.Id); Room(m.From, e.Id); Room(m.To, e.Id); }
            }
            foreach (var i in s.Interventions)
            {
                int a = Time(i.From, i.Id), b = Time(i.To, i.Id);
                if (b <= a) err.Add($"{i.Id}: window {i.From}..{i.To} is empty");
                Window(i.From, i.To, i.Id);
                if (i.Kind != "act" && i.Kind != "engage") err.Add($"{i.Id}: kind {i.Kind}");
                if (i.Kind == "act" && i.Rooms.Count == 0) err.Add($"{i.Id}: an act needs rooms");
                if (i.Kind == "engage" && (i.Person == null || i.SetsWhile.Count == 0)) err.Add($"{i.Id}: an engage needs a person and sets_while");
                foreach (var r in i.Rooms) Room(r, i.Id);
                Room(i.BotAfterRoom, i.Id);
                Person(i.Person, i.Id);
                foreach (var p in i.RequiresPresent) Person(p, i.Id);
                foreach (var p in i.BlockedIfPresent) Person(p, i.Id);
                foreach (var p in i.SeenTrust.Keys) Person(p, i.Id);
                foreach (var c in i.NeedsCluesAny) if (!clues.Contains(c)) err.Add($"{i.Id}: unknown clue {c}");
            }
            if (s.Outcomes.Count == 0) err.Add("no outcomes");
            else
            {
                var last = s.Outcomes[s.Outcomes.Count - 1];
                if (last.Requires.Count > 0 || last.BlockedBy.Count > 0) err.Add("the last outcome must be the unconditional fallback");
            }
            return err;
        }
    }
}
