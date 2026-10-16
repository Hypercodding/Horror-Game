using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Headless Unity runs (tests, captures, builds) are silent. PlayMode tests load the real map, and its sound used to
    /// play through the Mac's speakers while the owner was elsewhere (2026-10-16). Only batch mode is muted: the editor
    /// the owner opens, and every build, keep their sound.
    /// </summary>
    [InitializeOnLoad]
    internal static class BatchAudioMute
    {
        static BatchAudioMute()
        {
            if (!Application.isBatchMode) return;
            EditorUtility.audioMasterMute = true;
            EditorApplication.playModeStateChanged += _ => EditorUtility.audioMasterMute = true;
        }
    }
}
