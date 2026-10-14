using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Applies the project's render, quality and player settings (research/27 Day 21, budgets from research/07).
    /// Settings are only ever changed here, never by editing ProjectSettings YAML (CLAUDE.md rule 1).
    ///
    ///   Unity -batchmode -nographics -projectPath unity -executeMethod HollowLaws.EditorTools.ProjectSetup.ApplyFromCommandLine -quit
    /// </summary>
    public static class ProjectSetup
    {
        public const string RenderFolder = "Assets/Settings/Rendering";

        /// <summary>One quality tier. Values are the research/07 starting budgets.</summary>
        public sealed class Tier
        {
            public string Name = "";
            public float RenderScale;
            public int Msaa;                    // 1 = off
            public bool MainLightShadows;
            public bool AdditionalLightShadows; // the flashlight on the monster: the shadow budget's first spend
            public int ShadowResolution;
            public float ShadowDistance;
            public int AdditionalLightsPerObject;
            public int Ssao;                    // ambient occlusion: 0 off, 1 half resolution, 2 full
        }

        public static readonly Tier[] Tiers =
        {
            new Tier { Name = "Low",  RenderScale = 0.5f,  Msaa = 1, MainLightShadows = false, AdditionalLightShadows = false, ShadowResolution = 512,  ShadowDistance = 0f,  AdditionalLightsPerObject = 2 },
            new Tier { Name = "Mid",  RenderScale = 0.67f, Msaa = 2, MainLightShadows = false, AdditionalLightShadows = true,  ShadowResolution = 1024, ShadowDistance = 20f, AdditionalLightsPerObject = 4 },
            new Tier { Name = "High", RenderScale = 0.85f, Msaa = 4, MainLightShadows = true,  AdditionalLightShadows = true,  ShadowResolution = 2048, ShadowDistance = 30f, AdditionalLightsPerObject = 6, Ssao = 1 },
            // flagship phones (owner 2026-10-14: "remove the cap", COD-like): full resolution, 4K soft shadows on several
            // lights, full-resolution ambient occlusion; picked by DeviceTier, never forced on weaker phones
            new Tier { Name = "Ultra", RenderScale = 1.0f, Msaa = 4, MainLightShadows = true,  AdditionalLightShadows = true,  ShadowResolution = 4096, ShadowDistance = 40f, AdditionalLightsPerObject = 8, Ssao = 2 },
        };

        public const string AppId = "com.hollowlaws.game";
        public const int AndroidMinSdk = 30;
        public const int AndroidTargetSdk = 36;

        [MenuItem("Hollow Laws/Apply Project Settings")]
        public static void Apply()
        {
            var assets = CreateRenderAssets();
            ApplyQualityLevels(assets);
            GraphicsSettings.defaultRenderPipeline = assets[1]; // Mid is the editor default
            ApplyPlayerSettings();
            EditorSettings.serializationMode = SerializationMode.ForceText;
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetup] settings applied");
        }

        /// <summary>Batch entry point: apply, verify, write reports/unity_settings.json, exit 1 on any mismatch.</summary>
        public static void ApplyFromCommandLine()
        {
            int code = 0;
            try
            {
                Apply();
                var problems = Verify(out var report);
                File.WriteAllText(Path.Combine(RepoRoot(), "reports", "unity_settings.json"), report);
                foreach (var p in problems) Debug.LogError("[ProjectSetup] " + p);
                code = problems.Count == 0 ? 0 : 1;
                Debug.Log(code == 0 ? "[ProjectSetup] verified OK" : $"[ProjectSetup] {problems.Count} problem(s)");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                code = 1;
            }
            EditorApplication.Exit(code);
        }

        // ---------------- render pipeline assets ----------------

        private const string PostProcessDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

        private static UniversalRenderPipelineAsset[] CreateRenderAssets()
        {
            Directory.CreateDirectory(RenderFolder);
            var result = new UniversalRenderPipelineAsset[Tiers.Length];
            for (int i = 0; i < Tiers.Length; i++)
            {
                var t = Tiers[i];
                string rendererPath = $"{RenderFolder}/URP_{t.Name}_Renderer.asset";
                string assetPath = $"{RenderFolder}/URP_{t.Name}.asset";

                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, rendererPath);
                }
                renderer.renderingMode = RenderingMode.ForwardPlus;
                // without this URP silently skips ALL post-processing (tonemapping, bloom, grain, exposure): found
                // 2026-10-14 when the brightness setting changed the volume stack but never the picture
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
                ConfigureSsao(renderer, t.Ssao);
                EditorUtility.SetDirty(renderer);

                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
                if (asset == null)
                {
                    asset = UniversalRenderPipelineAsset.Create(renderer);
                    AssetDatabase.CreateAsset(asset, assetPath);
                }
                asset.renderScale = t.RenderScale;
                asset.msaaSampleCount = t.Msaa;
                asset.shadowDistance = t.ShadowDistance;
                asset.supportsHDR = true; // R11G11B10 on phones; without it ACES crushes the darks on Low

                var so = new SerializedObject(asset);
                Set(so, "m_MainLightShadowsSupported", t.MainLightShadows);
                Set(so, "m_AdditionalLightShadowsSupported", t.AdditionalLightShadows);
                Set(so, "m_MainLightShadowmapResolution", t.ShadowResolution);
                Set(so, "m_AdditionalLightsShadowmapResolution", t.ShadowResolution);
                Set(so, "m_AdditionalLightsPerObjectLimit", t.AdditionalLightsPerObject);
                Set(so, "m_SoftShadowsSupported", t.Name != "Low"); // filtered edges; Low has no shadows anyway
                SetF(so, "m_ShadowDepthBias", 2.0f);  // grazing flashlight on long floors: avoid shadow acne stripes
                SetF(so, "m_ShadowNormalBias", 1.5f);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                result[i] = asset;
            }
            AssetDatabase.SaveAssets();
            return result;
        }

        /// <summary>Contact shadows in corners, under furniture, where walls meet: the soft darkening that sells a real room.</summary>
        private static void ConfigureSsao(UniversalRendererData renderer, int level)
        {
            var existing = renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault();
            if (level == 0)
            {
                if (existing != null)
                {
                    renderer.rendererFeatures.Remove(existing);
                    AssetDatabase.RemoveObjectFromAsset(existing);
                    UnityEngine.Object.DestroyImmediate(existing, true);
                }
                return;
            }
            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                existing.name = "SSAO";
                AssetDatabase.AddObjectToAsset(existing, renderer);
                renderer.rendererFeatures.Add(existing);
            }
            var so = new SerializedObject(existing);
            Prop(so, "m_Settings.Downsample").boolValue = level == 1;
            Prop(so, "m_Settings.Intensity").floatValue = 1.6f;
            Prop(so, "m_Settings.Radius").floatValue = 0.3f;
            Prop(so, "m_Settings.DirectLightingStrength").floatValue = 0.2f;
            Prop(so, "m_Settings.Falloff").floatValue = 40f;
            so.ApplyModifiedPropertiesWithoutUndo();
            existing.SetActive(true);
            EditorUtility.SetDirty(existing);
        }

        private static SerializedProperty Prop(SerializedObject so, string name) =>
            so.FindProperty(name) ?? throw new InvalidOperationException($"{so.targetObject.GetType().Name} has no field {name} (URP version changed?)");

        private static void Set(SerializedObject so, string name, bool v) => Prop(so, name).boolValue = v;
        private static void Set(SerializedObject so, string name, int v) => Prop(so, name).intValue = v;
        private static void SetF(SerializedObject so, string name, float v) => Prop(so, name).floatValue = v;

        // ---------------- quality levels ----------------

        private static void ApplyQualityLevels(UniversalRenderPipelineAsset[] assets)
        {
            var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = Prop(qs, "m_QualitySettings");
            levels.arraySize = Tiers.Length;
            for (int i = 0; i < Tiers.Length; i++)
            {
                var level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = Tiers[i].Name;
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = assets[i];
                level.FindPropertyRelative("antiAliasing").intValue = 0; // URP asset owns MSAA
                level.FindPropertyRelative("vSyncCount").intValue = 0;   // frame rate set by the game (30/60)
            }
            Prop(qs, "m_CurrentQuality").intValue = 1;
            var perPlatform = Prop(qs, "m_PerPlatformDefaultQuality");
            for (int i = 0; i < perPlatform.arraySize; i++)
            {
                var e = perPlatform.GetArrayElementAtIndex(i);
                string platform = e.FindPropertyRelative("first").stringValue;
                // phones start on Low; the quality governor (Day 27) steps up when the device keeps its frame rate
                // a safe start before DeviceTier reads the hardware (Boot picks the real tier at launch)
                e.FindPropertyRelative("second").intValue = 1;
            }
            qs.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- player settings ----------------

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Hollow Laws";
            PlayerSettings.productName = "Hollow Laws";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.enableFrameTimingStats = true; // CPU/GPU frame times for the perf recorder
            // Input System package only (touch, gamepad, gyro); the old Input Manager is off
            var player = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            Prop(player, "activeInputHandler").intValue = 1;
            player.ApplyModifiedPropertiesWithoutUndo();
            // first-person horror plays in landscape only (either way up)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)AndroidMinSdk;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)AndroidTargetSdk;
            PlayerSettings.Android.optimizedFramePacing = true;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, AppId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { GraphicsDeviceType.Metal });
        }

        // ---------------- verification ----------------

        public static List<string> Verify(out string reportJson)
        {
            var problems = new List<string>();
            var lines = new List<string>();
            void Check(string what, object actual, object expected)
            {
                bool ok = Equals(actual, expected) || (actual is float a && expected is float b && Mathf.Abs(a - b) < 1e-4f);
                lines.Add($"    {{\"setting\": \"{what}\", \"value\": \"{actual}\", \"expected\": \"{expected}\", \"ok\": {(ok ? "true" : "false")}}}");
                if (!ok) problems.Add($"{what}: {actual} (expected {expected})");
            }

            var names = QualitySettings.names;
            Check("quality levels", string.Join("/", names), string.Join("/", Tiers.Select(t => t.Name)));
            for (int i = 0; i < Tiers.Length && i < names.Length; i++)
            {
                var t = Tiers[i];
                var asset = QualitySettings.GetRenderPipelineAssetAt(i) as UniversalRenderPipelineAsset;
                Check($"{t.Name}: URP asset", asset != null ? asset.name : "none", $"URP_{t.Name}");
                if (asset == null) continue;
                Check($"{t.Name}: render scale", asset.renderScale, t.RenderScale);
                Check($"{t.Name}: MSAA", asset.msaaSampleCount, t.Msaa);
                Check($"{t.Name}: main light shadows", asset.supportsMainLightShadows, t.MainLightShadows);
                Check($"{t.Name}: additional light shadows", asset.supportsAdditionalLightShadows, t.AdditionalLightShadows);
                Check($"{t.Name}: shadow distance", asset.shadowDistance, t.ShadowDistance);
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>($"{RenderFolder}/URP_{t.Name}_Renderer.asset");
                Check($"{t.Name}: rendering path", renderer != null ? renderer.renderingMode.ToString() : "none", RenderingMode.ForwardPlus.ToString());
                Check($"{t.Name}: post-processing data", renderer != null && renderer.postProcessData != null, true);
            }
            Check("default pipeline", GraphicsSettings.defaultRenderPipeline != null ? GraphicsSettings.defaultRenderPipeline.name : "none", "URP_Mid");
            Check("color space", PlayerSettings.colorSpace.ToString(), "Linear");
            Check("frame timing stats", PlayerSettings.enableFrameTimingStats, true);
            Check("serialization", EditorSettings.serializationMode.ToString(), "ForceText");
            Check("android backend", PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android).ToString(), "IL2CPP");
            Check("android architectures", PlayerSettings.Android.targetArchitectures.ToString(), "ARM64");
            Check("android graphics", string.Join(",", PlayerSettings.GetGraphicsAPIs(BuildTarget.Android)), "Vulkan,OpenGLES3");
            Check("android min sdk", (int)PlayerSettings.Android.minSdkVersion, AndroidMinSdk);
            Check("android target sdk", (int)PlayerSettings.Android.targetSdkVersion, AndroidTargetSdk);
            Check("android frame pacing", PlayerSettings.Android.optimizedFramePacing, true);
            Check("ios backend", PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS).ToString(), "IL2CPP");
            Check("ios graphics", string.Join(",", PlayerSettings.GetGraphicsAPIs(BuildTarget.iOS)), "Metal");
            Check("app id", PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), AppId);
            Check("input handling", new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]).FindProperty("activeInputHandler").intValue, 1);
            Check("orientation: landscape only", PlayerSettings.allowedAutorotateToLandscapeLeft && PlayerSettings.allowedAutorotateToLandscapeRight
                && !PlayerSettings.allowedAutorotateToPortrait && !PlayerSettings.allowedAutorotateToPortraitUpsideDown, true);

            reportJson = "{\n  \"unity\": \"" + Application.unityVersion + "\",\n  \"checks\": [\n" + string.Join(",\n", lines) + "\n  ]\n}\n";
            return problems;
        }

        private static string RepoRoot() => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
    }
}
