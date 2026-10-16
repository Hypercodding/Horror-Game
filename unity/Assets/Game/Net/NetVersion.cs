#nullable enable
using HollowLaws.Sim.State;

namespace HollowLaws.Net
{
    /// <summary>
    /// Version gating (research/12 §4 rule 3). Two keys:
    /// <list type="bullet">
    /// <item><see cref="PhotonAppVersion"/>: the Photon AppVersion (Fusion: PhotonAppSettings.AppVersion). Builds that
    /// speak a different wire protocol are in different Photon pools and never meet at all.</item>
    /// <item><see cref="BuildKey"/>: the exact build, stored in the room's session properties ("v"). Quick play only
    /// matches rooms with the same key, so different builds never see each other's rooms; a code join to another build's
    /// room fails with <see cref="JoinFailure.WrongVersion"/> instead of a confusing "not found".</item>
    /// </list>
    /// </summary>
    public static class NetVersion
    {
        /// <summary>Bump when any message layout in <see cref="NetMessages"/> changes.</summary>
        public const int Protocol = 4;            // 2: names and looks (Hello, Lobby, Profile, seats); 3: Bye, AI fill, Refused reason, back to the lobby;
                                                  // 4: room mode in Lobby (Hollow Laws | Tomorrow's Files case + stage), Story* messages

        public const string PropertyKey = "v";
        public const string QuickPlayKey = "qp";

        public static string PhotonAppVersion => "hl-net" + Protocol + "-s" + MatchSnapshot.FormatVersion;

        /// <summary>The app version (Unity: Application.version) plus the protocol and snapshot format.</summary>
        public static string BuildKey(string appVersion) => (string.IsNullOrEmpty(appVersion) ? "0" : appVersion) + "+n" + Protocol + "s" + MatchSnapshot.FormatVersion;
    }
}
