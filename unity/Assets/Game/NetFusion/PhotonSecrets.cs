using UnityEngine;

namespace HollowLaws.Net.Fusion
{
    /// <summary>
    /// The Photon App IDs, read at runtime from the git-ignored Resources file scripts/sync_sim.sh copies from
    /// config/photon.secret.json. Never written into any asset (tools/secrets_check fails the tests if one is).
    /// </summary>
    public static class PhotonSecrets
    {
        [System.Serializable]
        private sealed class File
        {
            public string fusionAppId = "";
            public string voiceAppId = "";
            public string region = "";
        }

        private static File _file;
        private static bool _loaded;

        private static File Get()
        {
            if (_loaded) return _file;
            _loaded = true;
            var text = Resources.Load<TextAsset>("HollowLawsSecrets/photon");
            if (text != null)
            {
                try { _file = JsonUtility.FromJson<File>(text.text); }
                catch (System.Exception) { _file = null; }
            }
            return _file;
        }

        public static string FusionAppId => Get()?.fusionAppId ?? "";
        public static string VoiceAppId => Get()?.voiceAppId ?? "";
        /// <summary>A fixed region for testing (empty: Photon picks the best one).</summary>
        public static string Region => Get()?.region ?? "";
        public static bool HasFusion => FusionAppId.Length > 0;
        public static bool HasVoice => VoiceAppId.Length > 0;
    }
}
