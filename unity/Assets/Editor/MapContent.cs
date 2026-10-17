using System;
using System.IO;
using System.Linq;
using HollowLaws.Game.Maps;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Asset delivery layout (research/07 section 3.9, research/27 Day 30, docs/delivery.md):
    /// the base install holds only the Boot scene; every map scene is an Addressable in its own group, so its own bundle.
    /// Bundles ship inside the APK for now (local build/load paths). Play Asset Delivery and iOS Background Assets
    /// move them out of the base install later without changing these groups.
    /// </summary>
    public static class MapContent
    {
        public const string BootScenePath = "Assets/Game/Maps/Boot.unity";

        public sealed class Map
        {
            public string ScenePath = "";
            public string Key = "";
            public string Group = "";
            /// <summary>A development map (look test, sandbox, benchmark): left out of release builds.</summary>
            public bool Dev;
            /// <summary>A streamed section (Harrow Court's core and levels): several scenes share the map's group and bundle,
            /// so the kit's textures and materials they share are in it once; each scene still loads and unloads alone.</summary>
            public bool Streamed;
        }

        /// <summary>Release builds ship only the game's maps (scripts/build_android.sh --release).</summary>
        public static bool Release;

        /// <summary>Store builds (an Android App Bundle): the maps go into Play Asset Delivery install-time packs, so the base
        /// download stays under Play's 200 MB while the player still installs everything at once (--release --aab).</summary>
        public static bool AppBundle;

        public static readonly Map[] Maps = new Map[]
        {
            new Map { ScenePath = "Assets/Maps/Office/Office.unity", Key = MapKeys.Office, Group = "Map_Office" },
            new Map { ScenePath = "Assets/Maps/Saltmarsh/Saltmarsh.unity", Key = MapKeys.Playable, Group = "Map_Saltmarsh" },
            new Map { ScenePath = "Assets/Maps/Saltmarsh/LookTest_Corridor.unity", Key = MapKeys.LookTest, Group = "Map_LookTestCorridor", Dev = true },
            new Map { ScenePath = "Assets/Sandbox/TouchCorridor.unity", Key = MapKeys.Sandbox, Group = "Map_TouchCorridor", Dev = true },
            new Map { ScenePath = "Assets/Benchmarks/DarkCorridor/DarkCorridor.unity", Key = MapKeys.Benchmark, Group = "Map_DarkCorridor", Dev = true },
        }.Concat(HarrowMaps()).ToArray();

        /// <summary>Harrow Court greybox (Tomorrow's Files P2): per state a core scene (the map key) and six level sections,
        /// all in one group (one bundle: a bundle per scene repeated the kit's textures in each, 14 x 50-80 MB). The streamer
        /// loads only the player's level and its neighbours. Dev until the mode ships.</summary>
        private static System.Collections.Generic.IEnumerable<Map> HarrowMaps()
        {
            foreach (var state in new[] { "tomorrow", "today" })
            {
                const string group = "Map_Harrow";
                string folder = "Assets/Maps/Harrow/" + state;
                yield return new Map { ScenePath = $"{folder}/Harrow_{state}_Core.unity", Key = MapKeys.Harrow(state), Group = group, Dev = true, Streamed = true };
                for (int f = 0; f < 6; f++)
                    yield return new Map { ScenePath = $"{folder}/Harrow_{state}_L{f}.unity", Key = MapKeys.HarrowLevel(state, f), Group = group, Dev = true, Streamed = true };
            }
            // D-24: the Deadline's night levels (today's core stays loaded across the time jump)
            for (int f = 0; f < 6; f++)
                yield return new Map { ScenePath = $"Assets/Maps/Harrow/tonight/Harrow_tonight_L{f}.unity", Key = MapKeys.HarrowLevel("tonight", f), Group = "Map_Harrow", Dev = true, Streamed = true };
        }

        /// <summary>Idempotent: creates the Addressables settings, one group per map, the Boot scene, and sets the
        /// build's scene list to Boot only.</summary>
        [MenuItem("Hollow Laws/Content/Register Map Bundles")]
        public static void Register()
        {
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            foreach (var map in Maps)
            {
                string guid = AssetDatabase.AssetPathToGUID(map.ScenePath);
                if (string.IsNullOrEmpty(guid)) { Debug.LogWarning($"[MapContent] missing {map.ScenePath}"); continue; }
                var group = settings.FindGroup(map.Group) ?? settings.CreateGroup(map.Group, false, false, true, null,
                    typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
                var bundled = group.GetSchema<BundledAssetGroupSchema>();
                bundled.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
                bundled.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
                bundled.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kLocalBuildPath);
                bundled.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kLocalLoadPath);
                bundled.IncludeInBuild = !(Release && map.Dev);       // test maps stay out of what players download
                var entry = settings.CreateOrMoveEntry(guid, group, false, false);
                entry.address = map.Key;
                EditorUtility.SetDirty(group);
            }
            // empty groups the template creates are noise in the delivery layout
            // ... and so are map groups nothing uses any more (renamed or merged map groups)
            var current = new System.Collections.Generic.HashSet<string>(Maps.Select(m => m.Group));
            foreach (var g in settings.groups.Where(g => g != null && g.entries.Count == 0 && !g.Default && (g.Name == "Default Local Group" || (g.Name.StartsWith("Map_") && !current.Contains(g.Name)))).ToList())
                settings.RemoveGroup(g);
            EditorUtility.SetDirty(settings);

            if (AppBundle) SetUpPlayAssetDelivery(settings);
            EnsureBootScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[MapContent] {Maps.Length} map groups registered ({(Release ? "release: dev maps left out" : "all maps")}); build scenes: {BootScenePath}");
        }

        /// <summary>Play Asset Delivery: the package's initialisation and build script, and every shipped map group in its own
        /// install-time asset pack (downloaded with the app, outside the 200 MB base).</summary>
        private static void SetUpPlayAssetDelivery(AddressableAssetSettings settings)
        {
            const string dir = "Assets/AddressableAssetsData";
            if (settings.InitializationObjects.FindIndex(i => i is UnityEditor.AddressableAssets.Android.PlayAssetDeliveryInitializationSettings) == -1)
            {
                var init = ScriptableObject.CreateInstance<UnityEditor.AddressableAssets.Android.PlayAssetDeliveryInitializationSettings>();
                Directory.CreateDirectory(dir + "/InitObjects");
                AssetDatabase.CreateAsset(init, dir + "/InitObjects/PlayAssetDeliveryInitializationSettings.asset");
                settings.AddInitializationObject(init);
            }
            int builder = settings.DataBuilders.FindIndex(b => b is UnityEditor.AddressableAssets.Android.BuildScriptPlayAssetDelivery);
            if (builder == -1)
            {
                var b = ScriptableObject.CreateInstance<UnityEditor.AddressableAssets.Android.BuildScriptPlayAssetDelivery>();
                Directory.CreateDirectory(dir + "/DataBuilders");
                AssetDatabase.CreateAsset(b, dir + "/DataBuilders/BuildScriptPlayAssetDelivery.asset");
                settings.AddDataBuilder(b);
                builder = settings.DataBuilders.Count - 1;
            }
            settings.ActivePlayerDataBuilderIndex = builder;
            foreach (var map in Maps)
            {
                var group = settings.FindGroup(map.Group);
                if (group == null) continue;
                var pad = group.GetSchema<UnityEditor.AddressableAssets.Android.PlayAssetDeliverySchema>() ?? group.AddSchema<UnityEditor.AddressableAssets.Android.PlayAssetDeliverySchema>();
                pad.AssetPackDeliveryType = UnityEngine.AddressableAssets.Android.DeliveryType.InstallTime;
                EditorUtility.SetDirty(group);
            }
            Debug.Log("[MapContent] Play Asset Delivery: maps in install-time asset packs");
        }

        /// <summary>Creates the Boot scene if missing and (re)sets the splash's font and sting.</summary>
        private static void EnsureBootScene()
        {
            var previous = EditorSceneManager.GetActiveScene().path;
            UnityEngine.SceneManagement.Scene scene;
            if (File.Exists(BootScenePath)) scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var cam = new GameObject("BootCamera").AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                new GameObject("Boot").AddComponent<Boot>();
            }
            var boot = UnityEngine.Object.FindAnyObjectByType<Boot>();
            boot.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/BarlowSemiCondensed-SemiBold.ttf");
            boot.sting = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/sfx_splash_sting.wav");
            EditorUtility.SetDirty(boot);
            Directory.CreateDirectory(Path.GetDirectoryName(BootScenePath)!);
            EditorSceneManager.SaveScene(scene, BootScenePath);
            if (!string.IsNullOrEmpty(previous) && previous != BootScenePath && File.Exists(previous)) EditorSceneManager.OpenScene(previous);
        }

        /// <summary>Builds the map bundles; called by BuildScript before every player build.</summary>
        public static void BuildContent()
        {
            Register();
            AddressableAssetSettings.CleanPlayerContent();
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
            if (!string.IsNullOrEmpty(result.Error)) throw new Exception("[MapContent] Addressables build failed: " + result.Error);
            foreach (var b in result.FileRegistry.GetFilePaths().Where(p => p.EndsWith(".bundle", StringComparison.Ordinal)))
                Debug.Log($"[MapContent] bundle {Path.GetFileName(b)} {new FileInfo(b).Length} bytes");
        }

        public static void RegisterFromCommandLine()
        {
            int code = 1;
            try { Register(); code = 0; }
            catch (Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(code);
        }
    }
}
