#nullable enable
namespace HollowLaws.Net
{
    /// <summary>Why getting into a room failed (research/12 §4 rule 4: always say why).</summary>
    public enum JoinFailure
    {
        None = 0,
        /// <summary>The typed code is not a valid code (see <see cref="RoomCodeError"/>).</summary>
        InvalidCode,
        NotFound,
        Full,
        /// <summary>The room exists but no longer takes players (the case ended or the host closed it).</summary>
        Closed,
        /// <summary>The room was made by a different build (rule 3).</summary>
        WrongVersion,
        /// <summary>The code's region is not where the room is, or this build cannot reach that region.</summary>
        WrongRegion,
        /// <summary>No connection, a timeout, or the cloud refused us.</summary>
        Network,
        /// <summary>This build has no online transport (no Photon App ID configured).</summary>
        OnlineUnavailable,
        /// <summary>Left on purpose, or the room was shut down by the master.</summary>
        Left,
        /// <summary>Back after leaving this case for good (LEAVE, or away past the 120 s hold): the case goes on without
        /// you; the next one starts from the room's lobby.</summary>
        LeftThisCase,
    }

    /// <summary>Player-facing text for each failure, and whether to offer the one-tap "create instead".</summary>
    public static class JoinFailureText
    {
        public static string Title(JoinFailure f) => f switch
        {
            JoinFailure.None => "",
            JoinFailure.InvalidCode => "Check the code",
            JoinFailure.NotFound => "Room not found",
            JoinFailure.Full => "Room is full",
            JoinFailure.Closed => "Room is closed",
            JoinFailure.WrongVersion => "Different game version",
            JoinFailure.WrongRegion => "Wrong region",
            JoinFailure.Network => "Can't connect",
            JoinFailure.OnlineUnavailable => "Online play isn't ready",
            JoinFailure.Left => "Left the room",
            JoinFailure.LeftThisCase => "You left this case",
            _ => "Couldn't join",
        };

        /// <summary>The explanation. <paramref name="detail"/>: the region the room is really in, or a code error.</summary>
        public static string Message(JoinFailure f, string? detail = null) => f switch
        {
            JoinFailure.None => "",
            JoinFailure.InvalidCode => string.IsNullOrEmpty(detail) ? "That isn't a room code." : detail!,
            JoinFailure.NotFound => "No room has that code. It may have ended, or a character is wrong.",
            JoinFailure.Full => "Five Wardens are already in that room.",
            JoinFailure.Closed => "That room isn't taking anyone now: the case ended or the host closed it.",
            JoinFailure.WrongVersion => "You and the host are on different versions of the game. Both update, then try again.",
            JoinFailure.WrongRegion => string.IsNullOrEmpty(detail)
                ? "That room is in another region. Check the letters before the dash."
                : $"That room is in {NetRegions.Name(detail!)}. Try {detail!.ToUpperInvariant()}- in front of the code.",
            JoinFailure.Network => "We can't reach the game servers. Check your connection and try again.",
            JoinFailure.OnlineUnavailable => "Online play isn't set up in this build (no Photon App ID). Solo and Night Shift work offline.",
            JoinFailure.Left => "You left the room.",
            JoinFailure.LeftThisCase => "Your Warden left this case for good. Your crew plays on; join them again when it ends.",
            _ => "Something went wrong joining that room.",
        };

        /// <summary>True when "create a room instead" is a sensible next step.</summary>
        public static bool OffersCreateInstead(JoinFailure f) =>
            f == JoinFailure.NotFound || f == JoinFailure.Full || f == JoinFailure.Closed || f == JoinFailure.WrongVersion || f == JoinFailure.WrongRegion;
    }
}
