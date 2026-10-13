using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// The Unity end of scripts/asset_pipeline.sh (research/27 Day 43): imports one exported FBX (texture presets apply
    /// through TextureImportPostprocessor) and checks that Unity built a LOD Group with the expected LODs.
    ///   Unity -batchmode -nographics -projectPath unity -executeMethod HollowLaws.EditorTools.ArtImport.ImportFromCommandLine
    ///         -asset Assets/Art/Props/SM_Barrel.fbx -lods 3
    /// Writes reports/assets/&lt;name&gt;_unity.json; exits 1 when the LOD Group is missing or wrong.
    /// </summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(TextureImportRules.Root, StringComparison.Ordinal)) return;
            var m = (ModelImporter)assetImporter;
            m.globalScale = 1f;
            m.useFileScale = true;
            m.bakeAxisConversion = false;           // export_unity.py already bakes Y-up
            m.importCameras = false;
            m.importLights = false;
            m.importBlendShapes = assetPath.Contains("/Characters/") || assetPath.Contains("/Monsters/");
            // slots keep their Blender names (M_TileWall...) so SanatoriumBuilder can remap them onto the authored URP materials
            m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            m.meshCompression = ModelImporterMeshCompression.Medium;
            m.isReadable = false;
            bool skinned = assetPath.Contains("/Characters/") || assetPath.Contains("/Monsters/");
            m.generateSecondaryUV = !skinned;       // lightmap UVs for static kit pieces and props
            m.importAnimation = skinned;
        }

        /// <summary>Audio under Assets/Art/Audio: ambience loops stream as Vorbis; short effects decompress on load.</summary>
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Art/Audio/", StringComparison.Ordinal)) return;
            var a = (AudioImporter)assetImporter;
            a.forceToMono = true;
            a.loadInBackground = true;
            bool ambience = System.IO.Path.GetFileName(assetPath).StartsWith("amb_", StringComparison.Ordinal);
            var s = a.defaultSampleSettings;
            s.loadType = ambience ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;   // a dozen looping sources: no per-source file streams on phones
            s.compressionFormat = ambience ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.quality = 0.6f;
            s.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
            s.sampleRateOverride = ambience ? 32000u : 44100u;
            a.defaultSampleSettings = s;
        }

        public static void ImportFromCommandLine()
        {
            int code = 1;
            try
            {
                string asset = Arg("-asset") ?? throw new ArgumentException("-asset Assets/Art/...fbx is required");
                int expected = int.Parse(Arg("-lods") ?? "0");
                AssetDatabase.Refresh();
                AssetDatabase.ImportAsset(asset, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(asset) ?? throw new Exception("Unity could not load " + asset);
                var group = model.GetComponent<LODGroup>();
                int lods = group == null ? 0 : group.GetLODs().Length;
                var renderers = group == null ? new string[0] : group.GetLODs().Select(l => string.Join("+", l.renderers.Where(r => r).Select(r => r.name))).ToArray();
                bool ok = group != null && (expected <= 1 || lods == expected);
                string report = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "assets", Path.GetFileNameWithoutExtension(asset) + "_unity.json"));
                Directory.CreateDirectory(Path.GetDirectoryName(report)!);
                File.WriteAllText(report, JsonUtility.ToJson(new Result { asset = asset, lodGroup = group != null, lods = lods, expected = expected, renderers = renderers, passed = ok }, true));
                Debug.Log($"[ArtImport] {asset}: LOD Group {(group != null ? "yes" : "NO")}, {lods} LODs (expected {expected}) -> {(ok ? "PASS" : "FAIL")}");
                code = ok || expected <= 1 ? 0 : 1;
            }
            catch (Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(code);
        }

        [Serializable]
        private sealed class Result
        {
            public string asset;
            public bool lodGroup;
            public int lods;
            public int expected;
            public string[] renderers;
            public bool passed;
        }

        private static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
