namespace HollowLaws.Game.Maps
{
    /// <summary>What the player chose in the office (carried into the match scene).</summary>
    public enum GameMode { Solo, Friends, QuickMatch, Tutorial }

    public static class GameSession
    {
        public static GameMode Mode = GameMode.Solo;
        /// <summary>AI teammates who come into the next case with you (0 = alone).</summary>
        public static int Teammates;
        public static string CaseId = "case.saltmarsh_01";
        /// <summary>True once the front end has been shown this launch (the splash plays only once).</summary>
        public static bool SplashShown;
    }

    /// <summary>What the office opens on arrival after an online case (the room's lobby instead of the front page).</summary>
    public static class OfficeReturn
    {
        public static bool ToLobby;
    }
}
