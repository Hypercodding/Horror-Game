using System.Collections.Generic;
using UnityEngine;

namespace HollowLaws.Game.Audio.Voice
{
    /// <summary>
    /// A spoken line's recording by its stable voice id (tools/voice_lines: dlg.irene.kitchen, say.harker.hunt1,
    /// call.case1.opening.01...): Resources/Voices/&lt;id&gt;. Loaded once and cached, a missing clip included, so a line
    /// with no recording (the player's own lines) is simply silent, never an error, and asking again costs nothing.
    /// </summary>
    public static class VoiceClips
    {
        public const string Folder = "Voices";

        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>(256);

        /// <summary>The clip for this line id, or null (no id, or nothing recorded for it).</summary>
        public static AudioClip Get(string lineId)
        {
            if (string.IsNullOrEmpty(lineId)) return null;
            // cached, a miss included (null); a clip unloaded under us (destroyed) is loaded again
            if (Cache.TryGetValue(lineId, out var c) && (ReferenceEquals(c, null) || c != null)) return c;
            c = Resources.Load<AudioClip>(Folder + "/" + lineId);
            // not preloaded (VoiceAudioImport): start decoding in the background now, it is about to be said
            if (c != null && c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
            Cache[lineId] = c;
            return c;
        }

        /// <summary>Seconds of the line's recording; 0 when there is none.</summary>
        public static float Length(string lineId)
        {
            var c = Get(lineId);
            return c != null ? c.length : 0f;
        }

        public static bool Has(string lineId) => Get(lineId) != null;
    }
}
