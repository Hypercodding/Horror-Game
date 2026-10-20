namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// The words of a lead's when and where, for the HUD (pure: from the window and the clock). In Today a time in the
    /// Deadline says "tonight". Open now: "before 16:55"; not yet, closing in the same stage: "16:30 to 16:55"; not yet,
    /// closing later: "from 16:35 until 23:15 tonight", "from 23:10 tonight until 23:16".
    /// </summary>
    public static class LeadText
    {
        public static string When(LeadWindow w, int tick, Stage stage, Scenario s)
        {
            bool tonight = stage == Stage.Today && s.HasJump && w.ByMinute > s.TodayTo;
            string by = StoryTime.Format(w.ByMinute);
            if (tick >= w.FromTick) return "before " + by + (tonight ? " tonight" : "");
            string from = StoryTime.Format(w.FromMinute);
            if (!tonight) return from + " to " + by;
            bool fromTonight = w.FromMinute > s.TodayTo;
            return fromTonight ? "from " + from + " tonight until " + by : "from " + from + " until " + by + " tonight";
        }

        /// <summary>"Lock the dumbwaiter hatch — 2B kitchen, before 23:20 tonight" (the owner's NEXT format).</summary>
        public static string Next(string step, LeadWindow w, int tick, Stage stage, Scenario s) =>
            step + " \u2014 " + w.Place + ", " + When(w, tick, stage, s);
    }
}
