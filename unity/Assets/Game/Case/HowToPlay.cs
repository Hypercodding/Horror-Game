namespace HollowLaws.Game.Case
{
    /// <summary>How a case works, in three cards of two steps (the case briefing offline, the lobby online).</summary>
    public static class HowToPlay
    {
        public static readonly string[] Titles = { "FIND OUT HER LAWS", "TEST AND MARK THEM", "BIND HER, THEN GET OUT" };

        public static readonly string[] Steps =
        {
            "FIND what she left behind. Notes, photographs, tapes. Tap READ.",
            "WORK OUT her Laws: the rules she cannot break. Each clue points at one. Some lie.",
            "TEST a hunch with what the building holds: salt from the linen store, candles, the call bell, the valves in the baths.",
            "MARK a Law on the case board when you are sure. A wrong mark makes her angrier.",
            "BRING what binds her to her lair, then hold the room while the binding takes.",
            "GET OUT through the ambulance bay. If she sees you, run, or hide: under a bed, in a wardrobe.",
        };

        /// <summary>PlayerPrefs: the first case (or lobby) has shown how a case works.</summary>
        public const string SeenKey = "hl.howto.seen.v1";
    }
}
