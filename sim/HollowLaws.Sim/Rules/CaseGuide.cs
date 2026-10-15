using HollowLaws.Sim.Model;

namespace HollowLaws.Sim.Rules
{
    /// <summary>What a Warden should do next, in the order a case is played (owner 2026-10-15: "it's very hard to get
    /// what I have to do").</summary>
    public enum CaseStepKind : byte
    {
        None,
        /// <summary>Look for notes, photos and tapes: A = found, B = out there (searchable, not decoys).</summary>
        Search,
        /// <summary>Some evidence points at a Law nobody has marked: test it, then mark it. Id = the Law with the most
        /// evidence (decoys too: the guide knows only what the team found, never the answer).</summary>
        MarkOrTest,
        /// <summary>Every Law that can be named is marked; one is still hidden until its sign (~10 min).</summary>
        WaitForHiddenLaw,
        /// <summary>Find the room she sleeps in.</summary>
        FindLair,
        /// <summary>Carry the binding items to the lair: A = delivered, B = needed, Id = the next item, Who = who carries it
        /// (null: lying somewhere; the local player: you), Room = the lair.</summary>
        BringItems,
        /// <summary>Everything is ready: someone must stand in the lair to begin the binding (Room = the lair).</summary>
        StartBinding,
        /// <summary>The binding is under way: A = step, B = steps. Stay in the room.</summary>
        HoldBinding,
        /// <summary>She is bound: get out through the escape (Room).</summary>
        GetOut,
        /// <summary>You are down: wait for a teammate (or crawl nowhere).</summary>
        Downed,
        /// <summary>You got out.</summary>
        Escaped,
    }

    public struct CaseStep
    {
        public CaseStepKind Kind;
        public int A, B;
        public string? Id;
        public string? Who;
        public string? Room;

        /// <summary>A number that changes whenever what the guide would say changes (views re-word only then).</summary>
        public int Key => ((int)Kind * 7919 + A * 104729 + B * 31) ^ (Id?.GetHashCode() ?? 0) ^ ((Who?.GetHashCode() ?? 0) * 17);
    }

    /// <summary>
    /// The case's next step for one Warden, from the match state alone (online the crew's progress counts: what anyone
    /// found, marked or carried). It never reveals what the team does not know: no hidden Law, no lair before it is
    /// found, no clue placement. Pure and allocation-free; the HUD words it.
    /// </summary>
    public static class CaseGuide
    {
        public static CaseStep Next(Match m, string? playerId)
        {
            var s = new CaseStep();
            if (m.Options.ScenarioMode || m.Outcome != MatchOutcome.Running) return s;
            var me = m.PlayerById(playerId);
            if (me != null && me.Life == LifeState.Escaped) { s.Kind = CaseStepKind.Escaped; return s; }
            if (me != null && me.Life == LifeState.Downed) { s.Kind = CaseStepKind.Downed; return s; }
            if (m.Entity.Bound) { s.Kind = CaseStepKind.GetOut; s.Room = m.Map.Escape.Id; return s; }
            if (m.BindingStarted) { s.Kind = CaseStepKind.HoldBinding; s.A = m.BindStep; s.B = Match.BindSteps; s.Room = m.LairRoomId; return s; }

            int found = 0, total = 0;
            foreach (var c in m.Clues)
                if (!c.NeedsWitness && !c.Decoy && c.AvailableFromStart) { total++; if (c.Found) found++; }
            int nameable = 0, marked = 0;
            foreach (var l in m.Laws)
            {
                if (l.IsHidden && !m.HiddenLawRevealed) continue;
                nameable++;
                if (m.MarkedLaws.Contains(l.Def.Id)) marked++;
            }
            bool marksDone = marked >= m.Laws.Count;
            int delivered = 0;
            foreach (var c in m.Components) if (c.Delivered) delivered++;
            bool itemsDone = m.Components.Count > 0 && delivered == m.Components.Count;

            if (marksDone && itemsDone && m.AnchorFound) { s.Kind = CaseStepKind.StartBinding; s.Room = m.LairRoomId; return s; }

            if (!marksDone)
            {
                if (found == 0 && total > 0) { s.Kind = CaseStepKind.Search; s.A = found; s.B = total; return s; }
                string? suspect = null;
                float best = 0f;
                foreach (var kv in m.BoardConfidence)
                {
                    if (kv.Value <= best || m.MarkedLaws.Contains(kv.Key)) continue;
                    best = kv.Value;
                    suspect = kv.Key;
                }
                if (suspect != null && marked < nameable) { s.Kind = CaseStepKind.MarkOrTest; s.Id = suspect; return s; }
                if (marked < nameable && found < total) { s.Kind = CaseStepKind.Search; s.A = found; s.B = total; return s; }
                // all that can be named is named: the hidden one waits for its sign; meanwhile the lair and the items
            }
            if (!m.AnchorFound) { s.Kind = CaseStepKind.FindLair; return s; }
            if (!itemsDone)
            {
                s.Kind = CaseStepKind.BringItems;
                s.A = delivered; s.B = m.Components.Count; s.Room = m.LairRoomId;
                // the item to talk about: one you carry, else one a teammate carries, else one lying somewhere
                PlacedComponent? pick = null;
                foreach (var c in m.Components) if (!c.Delivered && c.CarriedBy != null && c.CarriedBy == playerId) { pick = c; break; }
                if (pick == null) foreach (var c in m.Components) if (!c.Delivered && c.CarriedBy != null) { pick = c; break; }
                if (pick == null) foreach (var c in m.Components) if (!c.Delivered) { pick = c; break; }
                s.Id = pick?.ItemId;
                s.Who = pick?.CarriedBy;
                return s;
            }
            if (!marksDone) { s.Kind = marked < nameable ? CaseStepKind.Search : CaseStepKind.WaitForHiddenLaw; s.A = found; s.B = total; return s; }
            s.Kind = CaseStepKind.StartBinding; s.Room = m.LairRoomId;
            return s;
        }
    }
}
