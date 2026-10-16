using HollowLaws.Net.Voice;

namespace HollowLaws.Net.Fusion
{
    /// <summary>The game's door to Photon: makes sessions and finds their voice, without exposing any Photon type.</summary>
    public static class PhotonOnline
    {
        /// <summary>The SDK is in and this build has a Fusion App ID.</summary>
        public static bool Ready => FusionNetSession.SdkPresent && PhotonSecrets.HasFusion;
        public static string FixedRegion => PhotonSecrets.Region;

        public static INetSession CreateSession() => new FusionNetSession();

        /// <summary>Diagnostics: the Fusion session as the cloud reports it.</summary>
        public static string Describe(INetSession session) => (session as FusionNetSession)?.Describe() ?? "not a Photon session";

        /// <summary>Tests: freeze a session's runner (a stalled master).</summary>
        public static void Freeze(INetSession session, bool frozen) => (session as FusionNetSession)?.FreezeForTests(frozen);

        /// <summary>Tests: allow several sessions in one process (Fusion multi-peer mode).</summary>
        public static bool MultiPeerForTests { get => FusionNetSession.MultiPeer; set => FusionNetSession.MultiPeer = value; }


        /// <summary>Tests: a session whose voice can be switched off (no microphone in batch runs).</summary>
        public static INetSession CreateSession(bool voice) => new FusionNetSession { WantVoice = _ => voice };

        /// <summary>The player agreed to voice chat: rooms may open the microphone (still only with the OS permission).</summary>
        public static bool MicAllowed { get => FusionVoice.MicAllowed; set => FusionVoice.MicAllowed = value; }

        /// <summary>The OS lets this app record (Android run-time permission).</summary>
        public static bool MicPermitted => FusionVoice.MicPermitted;

        /// <summary>This room's microphone could not be opened (listen-only).</summary>
        public static bool MicFailed(INetSession session) => (session as FusionNetSession)?.Voice?.MicFailed ?? false;

        /// <summary>The voice of a Photon session's room (null when voice is off for the room or not configured).</summary>
        public static IRoomVoice VoiceOf(INetSession session) => (session as FusionNetSession)?.Voice;
    }
}
