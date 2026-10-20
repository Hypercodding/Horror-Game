using System;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Import settings for the recorded voices (Resources/Voices/&lt;line id&gt;.mp3, tools/hl/voice_render.py), mobile
    /// practice: mono (one speaker, placed by the game); Vorbis compressed in memory at 32 kHz, quality 0.4 (about 12 min
    /// of speech in roughly 6-8 MB on a phone: a line decodes as it plays, no PCM is held, nothing streams from disk, so
    /// two people talking never open two file streams); not preloaded, loaded in the background on first use (a scene
    /// does not wait for 191 clips). Same on Android and iOS. Bump <see cref="GetVersion"/> to reimport them all.
    /// </summary>
    public sealed class VoiceAudioImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Resources/Voices/";
        public const uint SampleRate = 32000;
        public const float Quality = 0.4f;

        public override uint GetVersion() => 1;

        public static AudioImporterSampleSettings Settings() => new AudioImporterSampleSettings
        {
            loadType = AudioClipLoadType.CompressedInMemory,
            compressionFormat = AudioCompressionFormat.Vorbis,
            quality = Quality,
            sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate,
            sampleRateOverride = SampleRate,
            preloadAudioData = false,
        };

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder, StringComparison.Ordinal)) return;
            var a = (AudioImporter)assetImporter;
            a.forceToMono = true;
            a.loadInBackground = true;
            var s = Settings();
            a.defaultSampleSettings = s;
            a.SetOverrideSampleSettings("Android", s);
            a.SetOverrideSampleSettings("iOS", s);
        }
    }
}
