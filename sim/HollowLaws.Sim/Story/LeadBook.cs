using System;
using System.Collections.Generic;
using HollowLaws.Sim.Data;

namespace HollowLaws.Sim.Story
{
    /// <summary>A lead step's window with its story times turned into living-session ticks (once, at load).</summary>
    public struct LeadWindow
    {
        public int FromMinute, ByMinute;
        public int FromTick, ByTick;
        public string Room;
        public string Place;
    }

    /// <summary>A lead step, compiled.</summary>
    public sealed class LeadStep
    {
        public LeadStepDef Def = null!;
        public int Lead;
        public int Index;
        /// <summary>Flat index over every step of every lead (the session's state arrays use it).</summary>
        public int Flat;
        public LeadWindow[] Windows = Array.Empty<LeadWindow>();
    }

    /// <summary>
    /// A case's leads (data/scenarios/&lt;case&gt;_leads.yaml), checked against the case and compiled to ticks. A case with no
    /// leads file has an empty book (no notebook, no nudges). <see cref="Check"/> is the sim's own guard; tools/validate
    /// says the same with file:line (tools/hl/leads_check.py).
    /// </summary>
    public sealed class LeadBook
    {
        public static readonly LeadBook Empty = new LeadBook(null, null);

        public LeadsDef? Def { get; }
        public IReadOnlyList<LeadDef> Leads => _leads;
        /// <summary>Every step of every lead, lead by lead in data order.</summary>
        public IReadOnlyList<LeadStep> Steps => _steps;
        /// <summary>Steps of lead i: <c>Steps[First[i] .. First[i] + Leads[i].Steps.Count)</c>.</summary>
        public int[] First { get; }
        public int StuckPerson { get; } = -1;
        public int DeskRoom { get; } = -1;

        private readonly List<LeadDef> _leads = new List<LeadDef>();
        private readonly List<LeadStep> _steps = new List<LeadStep>();

        public LeadBook(LeadsDef? def, Scenario? s)
        {
            Def = def;
            if (def == null || s == null) { First = Array.Empty<int>(); return; }
            _leads.AddRange(def.Leads);
            First = new int[_leads.Count];
            for (int li = 0; li < _leads.Count; li++)
            {
                First[li] = _steps.Count;
                var lead = _leads[li];
                for (int si = 0; si < lead.Steps.Count; si++)
                {
                    var st = lead.Steps[si];
                    var w = new LeadWindow[st.Windows.Count];
                    for (int k = 0; k < w.Length; k++)
                    {
                        var wd = st.Windows[k];
                        int from = wd.From != null ? StoryTime.Parse(wd.From) : s.TodayFrom, by = StoryTime.Parse(wd.By);
                        w[k] = new LeadWindow
                        {
                            FromMinute = from, ByMinute = by, FromTick = s.TickAt(from), ByTick = s.TickAt(by),
                            Room = wd.Room ?? st.Room, Place = wd.Place ?? st.Place,
                        };
                    }
                    _steps.Add(new LeadStep { Def = st, Lead = li, Index = si, Flat = _steps.Count, Windows = w });
                }
            }
            if (def.Stuck.Person.Length > 0 && s.HasPerson(def.Stuck.Person)) StuckPerson = s.PersonIndex(def.Stuck.Person);
        }

        public int LeadIndex(string id)
        {
            for (int i = 0; i < _leads.Count; i++) if (_leads[i].Id == id) return i;
            return -1;
        }

        /// <summary>The hint line for a lead, source and level, or null.</summary>
        public HintLineDef? Hint(int lead, string source, int level)
        {
            if (lead < 0 || lead >= _leads.Count) return null;
            foreach (var h in _leads[lead].Hints) if (h.Source == source && h.Level == level) return h;
            return null;
        }

        /// <summary>Mixed into the case hash: what changes the session's lead state (ids, steps, windows).</summary>
        internal void Mix(Action<string?> mix)
        {
            foreach (var l in _leads)
            {
                mix(l.Id);
                foreach (var st in l.Steps) foreach (var w in st.Windows) { mix(w.From); mix(w.By); }
            }
        }

        public static readonly string[] Sources = { "near", "phone" };

        /// <summary>Every problem with a case's leads, as text (empty when good).</summary>
        public static List<string> Check(CaseDef s, LeadsDef d, MapDef map)
        {
            var err = new List<string>();
            var rooms = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in map.Rooms) rooms.Add(r.Id);
            var clues = new HashSet<string>(StringComparer.Ordinal);
            foreach (var c in s.Clues) clues.Add(c.Id);
            var people = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in s.People) people.Add(p.Id);
            var ivs = new Dictionary<string, InterventionDef>(StringComparer.Ordinal);
            foreach (var i in s.Interventions) ivs[i.Id] = i;
            int t0 = StoryTime.Parse(s.Stages.Today.From), end = StoryTime.Parse(s.Stages.Deadline.To);
            if (d.Case != s.Id) err.Add($"{d.Id}: case {d.Case} is not {s.Id}");
            if (d.Stuck.Person.Length > 0 && !people.Contains(d.Stuck.Person)) err.Add($"{d.Id}: stuck.person {d.Stuck.Person} is not in the case");
            if (d.Stuck.DeskRoom.Length > 0 && !rooms.Contains(d.Stuck.DeskRoom)) err.Add($"{d.Id}: stuck.desk_room {d.Stuck.DeskRoom} is not in {map.Id}");
            if (d.Stuck.AfterS <= 0 || d.Stuck.AgainS <= 0) err.Add($"{d.Id}: stuck times must be positive");
            var covered = new HashSet<string>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var l in d.Leads)
            {
                if (!ids.Add(l.Id)) err.Add("duplicate lead " + l.Id);
                if (l.Clues.Count == 0) err.Add(l.Id + ": no clues");
                foreach (var c in l.Clues)
                {
                    if (!clues.Contains(c)) err.Add($"{l.Id}: unknown clue {c}");
                    covered.Add(c);
                    bool noted = false;
                    foreach (var n in l.Notes) if (n.Clue == c) noted = true;
                    if (!noted) err.Add($"{l.Id}: no note says what {c} means");
                }
                foreach (var n in l.Notes) if (!l.Clues.Contains(n.Clue)) err.Add($"{l.Id}: a note for {n.Clue}, which is not one of its clues");
                foreach (var p in l.People)
                {
                    if (!people.Contains(p.Person)) err.Add($"{l.Id}: unknown person {p.Person}");
                    if (p.Role != "help" && p.Role != "obstruct") err.Add($"{l.Id}: {p.Person} role {p.Role} (help or obstruct)");
                    foreach (var c in p.IfClueAny) if (!l.Clues.Contains(c)) err.Add($"{l.Id}: {p.Person} if_clue_any {c} is not one of its clues");
                }
                if (l.Steps.Count == 0) err.Add(l.Id + ": no steps");
                foreach (var st in l.Steps)
                {
                    string where = l.Id + " step '" + st.Text + "'";
                    if (!rooms.Contains(st.Room)) err.Add($"{where}: room {st.Room} not in {map.Id}");
                    if (st.Windows.Count == 0) err.Add(where + ": no window");
                    InterventionDef? iv = null;
                    if (st.Intervention != null && !ivs.TryGetValue(st.Intervention, out iv)) err.Add($"{where}: unknown intervention {st.Intervention}");
                    if (st.Done.Intervention != null && !ivs.ContainsKey(st.Done.Intervention)) err.Add($"{where}: done.intervention {st.Done.Intervention} unknown");
                    foreach (var p in st.Done.TrustAtLeast.Keys) if (!people.Contains(p)) err.Add($"{where}: done.trust_at_least: unknown person {p}");
                    if (st.Done.Flags.Count == 0 && st.Done.TrustAtLeast.Count == 0 && st.Done.Intervention == null) err.Add(where + ": nothing says when it is done");
                    int prev = -1;
                    foreach (var w in st.Windows)
                    {
                        int a, b;
                        try { a = w.From != null ? StoryTime.Parse(w.From) : t0; b = StoryTime.Parse(w.By); }
                        catch (FormatException e) { err.Add($"{where}: {e.Message}"); continue; }
                        if (b <= a) err.Add($"{where}: window {w.From}..{w.By} is empty");
                        if (a < prev) err.Add($"{where}: windows out of order");
                        prev = b;
                        if (a < t0 || b > end) err.Add($"{where}: window {w.From}..{w.By} is outside the living session");
                        if (w.Room != null && !rooms.Contains(w.Room)) err.Add($"{where}: window room {w.Room} not in {map.Id}");
                        // never promise a later time (or an earlier one) than the sim allows the action
                        if (iv != null && (b > StoryTime.Parse(iv.To) || a < StoryTime.Parse(iv.From)))
                            err.Add($"{where}: window {w.From ?? s.Stages.Today.From}..{w.By} is outside {iv.Id}'s {iv.From}..{iv.To}");
                    }
                }
                if (l.Hints.Count > 0)
                    foreach (var src in Sources)
                        for (int lv = 1; lv <= 2; lv++)
                        {
                            int n = 0;
                            foreach (var h in l.Hints) if (h.Source == src && h.Level == lv) n++;
                            if (n != 1) err.Add($"{l.Id}: needs exactly one {src} hint at level {lv} (has {n})");
                        }
                foreach (var h in l.Hints) if (Array.IndexOf(Sources, h.Source) < 0 || h.Level < 1 || h.Level > 2) err.Add($"{l.Id}: hint {h.Id}: source near|phone, level 1|2");
            }
            foreach (var c in s.Clues) if (!covered.Contains(c.Id)) err.Add($"{d.Id}: clue {c.Id} is in no lead (every clue must become a lead)");
            return err;
        }
    }
}
