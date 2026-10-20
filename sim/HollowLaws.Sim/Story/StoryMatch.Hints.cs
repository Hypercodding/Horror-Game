using HollowLaws.Sim.Core;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// The stuck nudge (data: the leads file's <c>stuck</c>). Each human Warden in play has a stuck spell: it starts at the
    /// last progress they saw, which is their own talk, intervention, conversation or pick-up, a lead step the team
    /// has done, a wait, the time jump, or coming back from away. After <c>after_s</c> seconds of play
    /// (ticks, never the wall clock) with none, the porter nudges them toward the most urgent lead that has nudges: a
    /// gentle line first, then direct ones every <c>again_s</c>, at most <c>max_per_spell</c>.
    ///
    /// How it reaches them is diegetic and decided here, deterministically: if the porter is on their floor within
    /// <c>hear_m</c> he says it himself ("near"); otherwise, while he is at his desk (<c>desk_room</c>), the phone there rings
    /// and he calls a message up the stairwell ("phone"); if neither (he is on his rounds), it waits until one holds.
    /// Never in Tomorrow, never during a wait, never while the Warden holds someone in conversation or a hunt is on, and
    /// only to the stuck Warden (online every phone sees the event; only that Warden's HUD shows it, and never over a card).
    /// Event: "hint" (actor: the Warden, detail "&lt;lead id&gt; &lt;level&gt; &lt;near|phone&gt;").
    /// </summary>
    public sealed partial class StoryMatch
    {
        /// <summary>Events already looked at for progress.</summary>
        private int _hintCursor;

        private void UpdateHints()
        {
            var book = Leads;
            if (book.Def == null || book.StuckPerson < 0 || !Living || Finished) { _hintCursor = Events.Count; return; }
            ScanProgress();
            if (WaitTargetTick >= 0) return;                                  // a wait is running: everyone's spell restarts after it
            foreach (var a in People) if (a.Def.Hunt != null && Flags.Contains(a.Def.Hunt.While)) return;
            var stuck = book.Def.Stuck;
            int after = SimTime.Seconds(stuck.AfterS), again = SimTime.Seconds(stuck.AgainS);
            foreach (var p in Players)
            {
                if (p.IsBot || !p.Active || Holds(p)) { MadeProgress(p); continue; }
                if (p.HintDueTick < 0) p.HintDueTick = Tick + after;           // a new session: the first spell starts now
                if (p.HintsGiven >= stuck.MaxPerSpell || Tick < p.HintDueTick) continue;
                int lead = MostUrgentLead(hinted: true);
                if (lead < 0) continue;
                string? source = HintSource(p);
                if (source == null) continue;                                 // the porter is on his rounds: wait for him
                int level = p.HintsGiven == 0 ? 1 : 2;
                p.HintsGiven++;
                p.HintDueTick = Tick + again;
                Emit("hint", p.Id, book.Leads[lead].Id + " " + Num(level) + " " + source);
            }
        }

        private bool Holds(StoryPlayer p)
        {
            foreach (var e in Engagements) if (e.PlayerId == p.Id) return true;
            return false;
        }

        /// <summary>"near" when the porter can be heard from here, "phone" when he is at his desk, else null.</summary>
        private string? HintSource(StoryPlayer p)
        {
            var stuck = Leads.Def!.Stuck;
            var a = People[Leads.StuckPerson];
            if (a.Offsite) return null;
            if (a.Pos.Floor == p.Pos.Floor && Vec2.Distance(a.Pos, p.Pos) <= stuck.HearM) return "near";
            if (stuck.DeskRoom.Length > 0 && RoomIdOf(a.Pos) == stuck.DeskRoom) return "phone";
            return null;
        }

        /// <summary>Progress since the last look: restart the spell of whoever it belongs to (everyone, for the team's).</summary>
        private void ScanProgress()
        {
            for (; _hintCursor < Events.Count; _hintCursor++)
            {
                var e = Events[_hintCursor];
                switch (e.Kind)
                {
                    case "intervention":
                    case "engage":
                    case "picked_up":
                    case "returned":
                        MadeProgress(PlayerById(e.Actor));
                        break;
                    case "dialogue":
                        // detail "dlg.x.y:choice p1": the Warden is the last word
                        var d = e.Detail ?? "";
                        int sp = d.LastIndexOf(' ');
                        if (sp >= 0) foreach (var p in Players) if (EndsWithId(d, sp + 1, p.Id)) MadeProgress(p);
                        break;
                    case "lead":
                        // a step done is the team's progress; a window opening or passing is the clock's, not theirs
                        if (e.Detail != null && e.Detail.StartsWith("done", System.StringComparison.Ordinal)) foreach (var p in Players) MadeProgress(p);
                        break;
                    case "wait_start":
                    case "wait_end":
                    case "time_jump":
                        foreach (var p in Players) MadeProgress(p);
                        break;
                }
            }
        }

        private static bool EndsWithId(string s, int at, string id) =>
            s.Length - at == id.Length && string.CompareOrdinal(s, at, id, 0, id.Length) == 0;

        private void MadeProgress(StoryPlayer? p)
        {
            if (p == null) return;
            p.HintDueTick = Tick + SimTime.Seconds(Leads.Def!.Stuck.AfterS);
            p.HintsGiven = 0;
        }
    }
}
