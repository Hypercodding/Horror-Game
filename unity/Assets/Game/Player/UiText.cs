namespace HollowLaws.Game.Player
{
    /// <summary>
    /// The shell's player-facing words in one place (the office front, the drawer, the phone, the paper, the lobby notes
    /// and the leave-the-case card), so localisation later is one file. Text that belongs to a case (calls, papers,
    /// clues) stays in data/scenarios; this is only the frame around it. Formats use string.Format placeholders.
    /// </summary>
    public static class UiText
    {
        // ------------------------------------------------------------ the office front: one switch, two games
        public const string ModeHollowLaws = "HOLLOW LAWS";
        public const string ModeTomorrow = "TOMORROW'S FILES";

        public const string TitleHollowLaws = "HOLLOW LAWS";
        public const string SubHollowLaws = "THE WARDEN'S OFFICE  ·  NIGHT SHIFT";
        public const string TitleTomorrow = "TOMORROW'S FILES";
        public const string SubTomorrow = "THE BOTTOM DRAWER  ·  EVERY FOLDER IS DATED TOMORROW";

        public const string Play = "PLAY";
        public const string WardenRoom = "WARDEN ROOM";
        public const string CaseFiles = "CASE FILES";
        public const string Settings = "SETTINGS";
        public const string ThePhone = "THE PHONE";
        public const string ThePhoneRinging = "THE PHONE  ·  RINGING";
        public const string WithFriends = "WITH FRIENDS";

        public const string HintHollowLaws = "Headphones recommended.   Tap the board, the cabinet, the phone or the lamp.";
        public const string HintTomorrow = "Headphones recommended.   Tap the cabinet, the phone or the paper on the desk.";

        /// <summary>The chip under your name: Hollow Laws shows your Warden, Tomorrow's Files where the case stands.</summary>
        public const string ChipOnShift = "ON SHIFT  ·  {0}";
        public const string ChipCase = "CASE {0:00}  ·  {1}";

        public const string DevHarrow = "DEV  ·  HARROW {0}";

        // ------------------------------------------------------------ the drawer
        public const string PhotoNotDeveloped = "NOT YET DEVELOPED";

        // ------------------------------------------------------------ the phone
        public const string MachineCount = "THE MACHINE  ·  {0} MESSAGE{1}";
        public const string MachineScroll = "   ·   SCROLL FOR {0} MORE";
        public const string TapForMore = "tap for more";
        public const string TapToHangUp = "tap to hang up";

        // ------------------------------------------------------------ the paper
        /// <summary>The paper's name (data/scenarios/case1_kitchen_2b_text.yaml names it "The Harbour Evening Post";
        /// the text schema has no masthead field yet, so the name lives here until it does).</summary>
        public const string PaperMasthead = "THE HARBOUR EVENING POST";

        // ------------------------------------------------------------ the lobby (FriendsPanel)
        public const string LobbyAiFill = "{0} AI Warden{1} fill{2} the empty seat{1}. Friends who arrive later take their places.";
        public const string LobbyAiFillStory = "{0} AI Warden{1} fill{2} the empty seat{1}. A story case can't be joined once it starts: bring everyone in now.";
        public const string LobbyFullCrew = "A full crew. No AI tonight.";
        public const string LobbyFullCrewStory = "A full crew. Nobody can join once the case starts.";

        // ------------------------------------------------------------ leaving a case (the back button in a stage)
        public const string LeaveTitle = "Leave the case?";
        public const string LeaveBodySolo = "Nothing since the last save is kept.\nThe file stays in the drawer: you can open it again.";
        public const string LeaveBodyOnline = "Your crew carries on without you, and you can't rejoin this case.";
        public const string LeaveStay = "KEEP PLAYING";
        public const string LeaveGo = "LEAVE THE CASE";
    }
}
