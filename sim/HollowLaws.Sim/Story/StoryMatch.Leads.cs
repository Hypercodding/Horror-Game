using System.Collections.Generic;

namespace HollowLaws.Sim.Story
{
    /// <summary>Where a lead (or one of its steps) stands. Unknown: no clue of it was read in Tomorrow.</summary>
    public enum LeadStatus : byte { Unknown = 0, Waiting = 1, Open = 2, Between = 3, Done = 4, Failed = 5 }

    /// <summary>
    /// Today's notebook (data/scenarios/&lt;case&gt;_leads.yaml, <see cref="LeadBook"/>): every clue read in Tomorrow is a lead,
    /// and the sim resolves each lead's steps as the session runs. A step is done when its condition holds (flags set, a
    /// person's trust reached, an intervention made) and stays done; it fails when its last window has passed undone, or
    /// a fail flag is set, and stays failed. Otherwise it is waiting (before its first window), open (in a window) or
    /// between (two windows: Harker's two trips). Whole ticks only, nothing random, no wall clock.
    ///
    /// Events (actor: the lead id; detail "open|done|failed &lt;step&gt;"), only for leads the Wardens know, at the tick it
    /// happens: "lead". At construction and restore the state is taken silently.
    ///
    /// The ranking (<see cref="RankLeads"/>, the HUD's NEXT line and the stuck nudge): a step open now that closes in this
    /// stage, then one opening within <see cref="SoonMinutes"/> that closes in this stage (by its opening), then those
    /// that close in a later stage (Today: "tonight") in data order, then the rest in data order.
    /// </summary>
    public sealed partial class StoryMatch
    {
        public const int SoonMinutes = 20;

        /// <summary>Per flat step (<see cref="LeadBook.Steps"/>): its status (Done and Failed are latched).</summary>
        private LeadStatus[] _steps = System.Array.Empty<LeadStatus>();

        public LeadBook Leads => Scenario.Leads;

        private void InitLeads()
        {
            _steps = new LeadStatus[Leads.Steps.Count];
            if (Living) UpdateLeads(emit: false);
        }

        /// <summary>True when the Wardens read one of the lead's clues in Tomorrow.</summary>
        public bool LeadKnown(int lead)
        {
            foreach (var c in Leads.Leads[lead].Clues) if (Progress.Clues.Contains(c)) return true;
            return false;
        }

        public LeadStatus StepStatus(int flatStep) => _steps[flatStep];

        /// <summary>The lead's first step not done (a flat index), or -1 when every step is done.</summary>
        public int CurrentStep(int lead)
        {
            int first = Leads.First[lead], n = Leads.Leads[lead].Steps.Count;
            for (int i = 0; i < n; i++) if (_steps[first + i] != LeadStatus.Done) return first + i;
            return -1;
        }

        /// <summary>The lead's status: Unknown, Done (every step), Failed (a step), else its current step's.</summary>
        public LeadStatus LeadState(int lead)
        {
            if (!LeadKnown(lead)) return LeadStatus.Unknown;
            int first = Leads.First[lead], n = Leads.Leads[lead].Steps.Count;
            for (int i = 0; i < n; i++) if (_steps[first + i] == LeadStatus.Failed) return LeadStatus.Failed;
            int cur = CurrentStep(lead);
            return cur < 0 ? LeadStatus.Done : _steps[cur];
        }

        /// <summary>The window of a step that is open now, else the next one to open, else -1 (all passed).</summary>
        public int StepWindow(int flatStep)
        {
            var w = Leads.Steps[flatStep].Windows;
            for (int i = 0; i < w.Length; i++) if (Tick < w[i].ByTick) return i;
            return -1;
        }

        private bool StepDoneNow(LeadStep st)
        {
            var d = st.Def.Done;
            foreach (var f in d.Flags) if (!Flags.Contains(f)) return false;
            foreach (var kv in d.TrustAtLeast) if (Person(kv.Key).Trust < kv.Value) return false;
            if (d.Intervention != null)
            {
                bool made = false;
                foreach (var r in Done) if (r.Id == d.Intervention) { made = true; break; }
                if (!made) return false;
            }
            return true;
        }

        private LeadStatus StepNow(LeadStep st)
        {
            if (StepDoneNow(st)) return LeadStatus.Done;
            foreach (var f in st.Def.FailFlags) if (Flags.Contains(f)) return LeadStatus.Failed;
            var w = st.Windows;
            if (w.Length == 0 || Tick >= w[w.Length - 1].ByTick) return LeadStatus.Failed;
            if (Tick < w[0].FromTick) return LeadStatus.Waiting;
            for (int i = 0; i < w.Length; i++) if (Tick >= w[i].FromTick && Tick < w[i].ByTick) return LeadStatus.Open;
            return LeadStatus.Between;
        }

        /// <summary>Each living tick (after the timeline and the people): resolve every step; say what changed.</summary>
        private void UpdateLeads(bool emit)
        {
            var steps = Leads.Steps;
            for (int i = 0; i < steps.Count; i++)
            {
                var was = _steps[i];
                if (was == LeadStatus.Done || was == LeadStatus.Failed) continue;
                var now = StepNow(steps[i]);
                if (now == was) continue;
                _steps[i] = now;
                if (!emit || !LeadKnown(steps[i].Lead)) continue;
                var st = steps[i];
                string id = Leads.Leads[st.Lead].Id;
                if (now == LeadStatus.Done) Emit("lead", id, "done " + Num(st.Index));
                else if (now == LeadStatus.Failed) Emit("lead", id, "failed " + Num(st.Index));
                else if (now == LeadStatus.Open && was != LeadStatus.Unknown && CurrentStep(st.Lead) == i) Emit("lead", id, "open " + Num(st.Index));
            }
        }

        private static string Num(int i) => i.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>The leads still to do (known, not done, not failed), most urgent first, into <paramref name="into"/>
        /// (cleared first; no allocation once it has grown).</summary>
        public void RankLeads(List<int> into)
        {
            into.Clear();
            for (int li = 0; li < Leads.Leads.Count; li++)
            {
                var s = LeadState(li);
                if (s == LeadStatus.Unknown || s == LeadStatus.Done || s == LeadStatus.Failed) continue;
                into.Add(li);
            }
            // insertion sort: a handful of leads, and List.Sort with a lambda would allocate
            for (int i = 1; i < into.Count; i++)
            {
                int x = into[i], j = i - 1;
                long kx = RankKey(x);
                while (j >= 0 && RankKey(into[j]) > kx) { into[j + 1] = into[j]; j--; }
                into[j + 1] = x;
            }
        }

        /// <summary>The most urgent lead still to do, or -1. With <paramref name="hinted"/>, only leads with nudges.</summary>
        public int MostUrgentLead(bool hinted = false)
        {
            int best = -1;
            long bestKey = long.MaxValue;
            for (int li = 0; li < Leads.Leads.Count; li++)
            {
                var s = LeadState(li);
                if (s == LeadStatus.Unknown || s == LeadStatus.Done || s == LeadStatus.Failed) continue;
                if (hinted && Leads.Leads[li].Hints.Count == 0) continue;
                long k = RankKey(li);
                if (k < bestKey) { bestKey = k; best = li; }
            }
            return best;
        }

        /// <summary>group * 2^40 + key * 2^8 + lead (see the class summary).</summary>
        private long RankKey(int lead)
        {
            int cur = CurrentStep(lead);
            if (cur < 0) return long.MaxValue;
            int wi = StepWindow(cur);
            if (wi < 0) return long.MaxValue;
            var w = Leads.Steps[cur].Windows[wi];
            int stageEnd = Stage == Stage.Today ? Scenario.TodayTicks : Scenario.LivingTicks;
            bool open = Tick >= w.FromTick, thisStage = w.ByTick <= stageEnd;
            long group, key;
            if (open && thisStage) { group = 0; key = w.ByTick; }
            else if (!open && thisStage && w.FromMinute - Minute <= SoonMinutes) { group = 1; key = w.FromTick; }
            else if (open) { group = 2; key = 0; }
            else { group = 3; key = 0; }
            return (group << 40) + (key << 8) + lead;
        }

        /// <summary>The NEXT line's words for a lead now ("Lock the dumbwaiter hatch — 2B kitchen, before 23:20 tonight"),
        /// or null. A test and HUD helper; the HUD calls it only when the story's state changed.</summary>
        public string? LeadNextLine(int lead)
        {
            if (lead < 0) return null;
            int cur = CurrentStep(lead);
            if (cur < 0) return null;
            int wi = StepWindow(cur);
            if (wi < 0) return null;
            var st = Leads.Steps[cur];
            return LeadText.Next(st.Def.Text, st.Windows[wi], Tick, Stage, Scenario);
        }
    }
}
