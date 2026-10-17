using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Import settings for Harrow Court's sounds (Resources/HarrowAudio, tools/hl/sfx_harrow.py), mobile practice: mono;
    /// anything longer than 5 s (the beds, positional loops, stingers, the piano) Vorbis compressed in memory at 32 kHz,
    /// loaded in the background on first use (a phone holds the compressed data, never the PCM of a minute's loop; a dozen
    /// loops never open a dozen file streams); short one-shots (steps, ticks, knocks) ADPCM decompressed on load, 44.1 kHz
    /// (no decode cost when they fire). Same on Android and iOS. Bump <see cref="GetVersion"/> to reimport them all.
    /// </summary>
    public sealed class HarrowAudioImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Resources/HarrowAudio/";
        public const float LongSeconds = 5f;

        public override uint GetVersion() => 1;

        /// <summary>Seconds of a 16-bit mono WAV from its size (the importer runs before Unity knows the clip).</summary>
        public static float SecondsOf(string assetPath, int rate = 48000)
        {
            var f = new FileInfo(Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? "", assetPath));
            return f.Exists ? Mathf.Max(0, f.Length - 44) / (2f * rate) : 0f;
        }

        public static AudioImporterSampleSettings SettingsFor(float seconds)
        {
            bool longClip = seconds > LongSeconds;
            return new AudioImporterSampleSettings
            {
                loadType = longClip ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad,
                compressionFormat = longClip ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM,
                quality = 0.45f,
                sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate,
                sampleRateOverride = longClip ? 32000u : 44100u,
                preloadAudioData = !longClip,
            };
        }

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder, StringComparison.Ordinal)) return;
            var a = (AudioImporter)assetImporter;
            a.forceToMono = true;
            a.loadInBackground = true;
            var s = SettingsFor(SecondsOf(assetPath));
            a.defaultSampleSettings = s;
            a.SetOverrideSampleSettings("Android", s);
            a.SetOverrideSampleSettings("iOS", s);
        }
    }
}
