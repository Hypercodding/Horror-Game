using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.Game.Harrow;
using HollowLaws.Game.Maps;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// Harrow Court greybox (Tomorrow's Files P2, research/31 §3 and §11), built from data/maps/harrow_court.yaml:
    /// for each state (tomorrow, today) a CORE scene (stairwell, lift, the player, the streamer, the sim adapter) and six
    /// LEVEL scenes (basement..roof: rooms, doors, furniture blocks, windows, lamps), each its own Addressables bundle
    /// (MapContent), lightmaps baked per scene. Writes data/obstacles/harrow_court.yaml.
    ///   scripts/unity.sh HollowLaws.EditorTools.Harrow.HarrowBuilder.BuildFromCommandLine   (add -nobake to skip the bake)
    /// </summary>
    public static class HarrowBuilder
    {
        public const string MapId = "map.harrow_court";
        public const string Root = "Assets/Maps/Harrow";
        public static readonly string[] States = { "tomorrow", "today" };

        /// <summary>The states this run builds and captures: both, or the one named by -harrowState (look iterations).</summary>
        private static string[] Selected()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-harrowState");
            return i >= 0 && i + 1 < args.Length ? States.Where(s => s == args[i + 1]).ToArray() : States;
        }

        public static string ScenePath(string state, string section) => $"{Root}/{state}/Harrow_{state}_{section}.unity";

        [MenuItem("Hollow Laws/Maps/Build Harrow Court greybox")]
        public static void BuildMenu() => Build(true);

        public static void Build(bool bake)
        {
            HarrowMesh.EnsureOwnMaterials();
            HarrowArt.EnsureMaterials();        // P6: the golden surfaces and hero props
            HarrowProps.BeginBuild();
            HarrowScene.Forget();
            HarrowMesh.BeginBuild();
            HarrowDressing.BeginBuild();
            var content = SimContent.Load();
            var map = new WorldMap(content.Maps[MapId]);
            HarrowGeometry.Storey = map.Def.StoreyHeightM;
            var scenes = new List<string>();
            foreach (var state in Selected())
            {
                var st = map.Def.States.First(s => s.Id == "state." + state);
                Directory.CreateDirectory($"{Root}/{state}");
                scenes.Add(BuildCore(map, st, state));
                for (int f = 0; f < 6; f++) scenes.Add(BuildLevel(map, st, state, f, collectObstacles: state == States[0]));
            }
            if (Selected().Contains(States[0])) HarrowDressing.ExportObstacles();   // obstacles come from the first state's build
            AssetDatabase.SaveAssets();
            if (bake)
                foreach (var path in scenes) Bake(path);
            MapContent.Register();
            Debug.Log($"[Harrow] built {scenes.Count} scenes ({(bake ? "baked" : "not baked")})");
        }

        // ---------------------------------------------------------------- the core (always loaded)

        private static string BuildCore(WorldMap map, MapStateDef st, string state)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Harrow_Core").transform;
            var statics = new List<GameObject>();
            for (int f = 0; f < 6; f++)
            {
                HarrowGeometry.Build(map, f, true, root, statics);
                HarrowDressing.Hatches(map, f, true, root, statics);
                HarrowDressing.Lights(map, f, true, root, st, statics);
                HarrowDressing.Lights(map, f, false, root, st, statics, lightsOnly: true);   // the flats' lamps on the shared walls
                HarrowScene.Probes(map, f, true, root);
            }
            var runtime = new GameObject("HarrowRuntime").AddComponent<HarrowRuntime>();
            runtime.stateId = st.Id;
            var (warden, torch) = DarkCorridorBuilder.BuildPlayer();
            // the lobby, by the street door, looking in
            var lobby = map.Room("room.lobby");
            warden.transform.SetPositionAndRotation(new Vector3(lobby.X + lobby.W / 2f, lobby.Floor * map.Def.StoreyHeightM + 0.05f, lobby.Y + 1.2f), Quaternion.identity);
            warden.GetComponentInChildren<Camera>().farClipPlane = 60f;
            // owner review 2026-10-17: Today is an ordinary lit evening at home; nobody carries a torch round their own block
            bool today = state == "today";
            if (today) Object.DestroyImmediate(torch.gameObject);
            else { torch.intensity = 16f; torch.range = 20f; }
            var budget = new GameObject("TierLightBudget").AddComponent<TierLightBudget>();
            budget.flashlights = today ? new Light[0] : new[] { torch };
            budget.fogCards = new GameObject[0];
            budget.beams = new GameObject[0];
            var lift = HarrowLift.Build(map, root, warden.transform);
            var streamer = new GameObject("HarrowStreamer").AddComponent<HarrowStreamer>();
            streamer.player = warden.transform;
            var test = new GameObject("HarrowWalkTest").AddComponent<HarrowWalkTest>();
            test.player = warden.transform;
            test.lift = lift;
            Atmosphere(state, true);
            MarkStatic(statics);
            string path = ScenePath(state, "Core");
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[Harrow] {path}: {statics.Count} static pieces");
            return path;
        }

        // ---------------------------------------------------------------- one level (streamed)

        private static string BuildLevel(WorldMap map, MapStateDef st, string state, int f, bool collectObstacles)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject($"Harrow_L{f}").transform;
            var statics = new List<GameObject>();
            var shell = HarrowGeometry.Build(map, f, false, root, statics);
            HarrowDressing.Doors(map, f, root, st, statics);
            HarrowDressing.Hatches(map, f, false, root, statics);
            HarrowDressing.Exits(map, f, root, statics);
            HarrowDressing.Windows(shell, f, state, root, statics);
            HarrowProps.LightsOn = st.Lights == "on";       // today the flats' lamps burn; tomorrow their shades are dark
            int before = HarrowDressing.Obstacles.Count;
            HarrowDressing.Furniture(map, f, root, statics);
            if (!collectObstacles) HarrowDressing.Obstacles.RemoveRange(before, HarrowDressing.Obstacles.Count - before);
            HarrowDressing.Lights(map, f, false, root, st, statics);
            HarrowScene.Dress(map, f, state, root, statics, shell);
            HarrowScene.Probes(map, f, false, root);
            Atmosphere(state, false);
            MarkStatic(statics);
            string path = ScenePath(state, "L" + f);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[Harrow] {path}: {statics.Count} static pieces, {shell.Windows.Count} windows");
            return path;
        }

        private static void MarkStatic(List<GameObject> statics)
        {
            foreach (var go in statics.Where(g => g != null))
            {
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                    StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
                var gi = HarrowProps.Placed.Contains(go) ? ReceiveGI.LightProbes : ReceiveGI.Lightmaps;   // furniture: probes
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = gi;
            }
        }

        /// <summary>Today: a lived-in evening, every room lit as people light their homes (owner review 2026-10-17: "very
        /// dark"; Today must read clearly so Tomorrow's dark is a contrast). Tomorrow: night, almost black but for the torch
        /// and the few lamps left on. Every scene carries the same ambient so each bakes the same; the core's volume grades it.</summary>
        private static void Atmosphere(string state, bool withVolume)
        {
            bool today = state == "today";
            if (today)
            {
                // warm bounce from lit rooms: a soft trilight so no corner of a lit flat goes black
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.30f, 0.28f, 0.25f);
                RenderSettings.ambientEquatorColor = new Color(0.26f, 0.23f, 0.19f);
                RenderSettings.ambientGroundColor = new Color(0.16f, 0.13f, 0.10f);
            }
            else
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.018f, 0.02f, 0.026f);
            }
            RenderSettings.skybox = null;
            RenderSettings.fog = !today;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.015f, 0.018f, 0.02f);
            RenderSettings.fogDensity = 0.035f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;
            if (!withVolume) return;
            string profilePath = $"{Root}/{state}/HarrowVolume_{state}.asset";
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var adj = profile.Add<ColorAdjustments>(true); adj.postExposure.Override(today ? 0.35f : 1.1f); adj.saturation.Override(today ? 5f : -18f); adj.contrast.Override(today ? 4f : 8f);
            var grain = profile.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(today ? 0.05f : 0.2f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(today ? 0.12f : 0.32f); vig.smoothness.Override(0.45f);
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(0.9f); bloom.intensity.Override(0.3f); bloom.highQualityFiltering.Override(false);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("PostVolume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // ---------------------------------------------------------------- bake (each scene alone; greybox resolution)

        private static void Bake(string path)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var settings = new LightingSettings
            {
                lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
                bakedGI = true,
                realtimeGI = false,
                lightmapResolution = 8f,          // P6: 8 texels/m (greybox 5): the skirting and units' contact shadows read
                lightmapMaxSize = 1024,
                directionalityMode = LightmapsMode.NonDirectional,
                maxBounces = 2,
                directSampleCount = 12,
                indirectSampleCount = 48,
                environmentSampleCount = 16,
                filteringMode = LightingSettings.FilterMode.Auto,
                ao = true,
                aoMaxDistance = 0.8f,
                lightmapCompression = LightmapCompression.LowQuality,
            };
            string lp = Path.ChangeExtension(path, ".lighting");
            AssetDatabase.DeleteAsset(lp);
            AssetDatabase.CreateAsset(settings, lp);
            Lightmapping.lightingSettings = settings;
            var t0 = System.DateTime.Now;
            if (!Lightmapping.Bake()) throw new System.InvalidOperationException("lightmap bake failed: " + path);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Harrow] baked {path} in {(System.DateTime.Now - t0).TotalSeconds:0} s");
        }

        /// <summary>Editor pictures for the report (GPU needed: run without -nographics): a plan of every level and an
        /// eye-level view per level, both states, to reports/screens/harrow_greybox/editor_*.png.</summary>
        public static void CaptureFromCommandLine()
        {
            int code = 0;
            try
            {
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens", "harrow_greybox"));
                Directory.CreateDirectory(dir);
                var map = new WorldMap(SimContent.Load().Maps[MapId]);
                float storey = map.Def.StoreyHeightM;
                var views = new (string name, int floor, Vector3 eye, Vector3 look)[]
                {
                    ("passage", 0, new Vector3(2f, 1.6f, 7.5f), new Vector3(20f, 1.2f, 7.5f)),
                    ("lobby", 1, new Vector3(13f, 1.6f, 1.2f), new Vector3(13f, 1.4f, 8f)),
                    ("corridor1", 2, new Vector3(24.5f, 1.6f, 7.5f), new Vector3(10f, 1.2f, 7.5f)),
                    ("kitchen2b", 3, new Vector3(18.6f, 1.6f, 6.9f), new Vector3(15.8f, 1.0f, 10.6f)),
                    ("darkroom3d", 4, new Vector3(20.4f, 1.6f, 5.0f), new Vector3(20.4f, 1.0f, 2.5f)),
                    ("roof", 5, new Vector3(3f, 1.6f, 7.5f), new Vector3(20f, 1.2f, 7.5f)),
                    ("stair", 1, new Vector3(12.2f, 1.6f, 7.2f), new Vector3(11.4f, 2.5f, 12f)),
                    ("lift", 2, new Vector3(14.7f, 1.6f, 6.4f), new Vector3(14.7f, 1.6f, 9.5f)),
                };
                foreach (var state in States)
                {
                    for (int f = 0; f < 6; f++)
                    {
                        EditorSceneManager.OpenScene(ScenePath(state, "Core"), OpenSceneMode.Single);
                        EditorSceneManager.OpenScene(ScenePath(state, "L" + f), OpenSceneMode.Additive);
                        if (f < 5) EditorSceneManager.OpenScene(ScenePath(state, "L" + (f + 1)), OpenSceneMode.Additive);
                        var cam = new GameObject("CaptureCam").AddComponent<Camera>();
                        cam.clearFlags = CameraClearFlags.SolidColor;
                        cam.backgroundColor = new Color(0.08f, 0.08f, 0.09f);
                        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c != cam) c.enabled = false;
                        // the plan: from above, everything over this level's walls hidden (ceilings, the floors above), flat light
                        var amb = RenderSettings.ambientLight;
                        bool fog = RenderSettings.fog;
                        RenderSettings.ambientLight = new Color(0.6f, 0.6f, 0.6f);
                        RenderSettings.fog = false;
                        var hidden = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.min.y > f * storey + 2.5f).ToList();
                        foreach (var r in hidden) r.enabled = false;
                        cam.orthographic = true; cam.orthographicSize = 8.2f;
                        cam.nearClipPlane = 0.05f; cam.farClipPlane = 8f;
                        cam.transform.SetPositionAndRotation(new Vector3(13f, f * storey + 6f, 7.5f), Quaternion.Euler(90, 0, 0));
                        Shot(cam, Path.Combine(dir, $"editor_{state}_plan_L{f}.jpg"), 1600, 940);
                        foreach (var r in hidden) r.enabled = true;
                        RenderSettings.ambientLight = amb;
                        RenderSettings.fog = fog;
                        cam.orthographic = false; cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
                        foreach (var v in views.Where(v => v.floor == f))
                        {
                            var off = new Vector3(0, f * storey, 0);
                            cam.transform.SetPositionAndRotation(v.eye + off, Quaternion.LookRotation(v.look - v.eye));
                            Shot(cam, Path.Combine(dir, $"editor_{state}_L{f}_{v.name}.jpg"), 1280, 720);
                        }
                    }
                }
                Debug.Log("[Harrow] captured to " + dir);
            }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        /// <summary>P6 pictures: the greybox views (before_* in reports/screens/harrow_golden were taken from them) and closer
        /// ones of 2B and the darkroom, both states, through the game's grade (post-processing on), to after_*.jpg.</summary>
        public static void CaptureGoldenFromCommandLine()
        {
            int code = 0;
            try
            {
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens", "harrow_golden"));
                Directory.CreateDirectory(dir);
                var views = new (string name, int floor, Vector3 eye, Vector3 look)[]
                {
                    ("passage", 0, new Vector3(2f, 1.6f, 7.5f), new Vector3(20f, 1.2f, 7.5f)),
                    ("lobby", 1, new Vector3(13f, 1.6f, 1.2f), new Vector3(13f, 1.4f, 8f)),
                    ("corridor1", 2, new Vector3(24.5f, 1.6f, 7.5f), new Vector3(10f, 1.2f, 7.5f)),
                    ("kitchen2b", 3, new Vector3(18.6f, 1.6f, 6.9f), new Vector3(15.8f, 1.0f, 10.6f)),
                    ("darkroom3d", 4, new Vector3(20.4f, 1.6f, 5.0f), new Vector3(20.4f, 1.0f, 2.5f)),
                    ("roof", 5, new Vector3(3f, 1.6f, 7.5f), new Vector3(20f, 1.2f, 7.5f)),
                    ("stair", 1, new Vector3(12.2f, 1.6f, 7.2f), new Vector3(11.4f, 2.5f, 12f)),
                    ("lift", 2, new Vector3(14.7f, 1.6f, 6.4f), new Vector3(14.7f, 1.6f, 9.5f)),
                    ("kitchen2b_in", 3, new Vector3(18.9f, 1.62f, 8.7f), new Vector3(16.6f, 1.05f, 11.0f)),
                    ("kitchen2b_hatch", 3, new Vector3(18.4f, 1.55f, 9.2f), new Vector3(15.5f, 0.9f, 10.8f)),
                    ("hall2b", 3, new Vector3(20.4f, 1.6f, 8.7f), new Vector3(19.4f, 1.4f, 10.4f)),
                    ("living2b", 3, new Vector3(22.1f, 1.6f, 8.8f), new Vector3(25.2f, 0.9f, 14.0f)),
                    ("corridor2", 3, new Vector3(1.2f, 1.6f, 7.5f), new Vector3(20f, 1.3f, 7.5f)),
                    ("door2b", 3, new Vector3(19.2f, 1.6f, 6.95f), new Vector3(20.45f, 1.2f, 8.4f)),
                    ("door2a", 3, new Vector3(4.3f, 1.6f, 7.0f), new Vector3(5.55f, 1.3f, 8.4f)),
                    ("living2b_win", 3, new Vector3(23.0f, 1.55f, 9.2f), new Vector3(25.0f, 1.2f, 14.6f)),
                    ("darkroom3d_in", 4, new Vector3(21.4f, 1.6f, 2.2f), new Vector3(19.6f, 1.3f, 3.9f)),
                    ("bedroom2b", 3, new Vector3(18.7f, 1.6f, 11.6f), new Vector3(16.0f, 0.8f, 14.2f)),
                };
                foreach (var state in Selected())
                    for (int f = 0; f < 6; f++)
                    {
                        if (!views.Any(v => v.floor == f)) continue;
                        EditorSceneManager.OpenScene(ScenePath(state, "Core"), OpenSceneMode.Single);
                        EditorSceneManager.OpenScene(ScenePath(state, "L" + f), OpenSceneMode.Additive);
                        if (f < 5) EditorSceneManager.OpenScene(ScenePath(state, "L" + (f + 1)), OpenSceneMode.Additive);
                        // in edit mode only the active scene's probes light things: make it the level (the flats' probes)
                        UnityEngine.SceneManagement.SceneManager.SetActiveScene(UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath(state, "L" + f)));
                        LightProbes.Tetrahedralize();               // the levels' probes, as HarrowStreamer merges them in play
                        var cam = new GameObject("CaptureCam").AddComponent<Camera>();
                        cam.clearFlags = CameraClearFlags.SolidColor;
                        cam.backgroundColor = Color.black;
                        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c != cam) c.enabled = false;
                        cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
                        // the player's torch, from the eye, as in play (tomorrow is lit by little else)
                        var torch = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Spot);
                        foreach (var v in views.Where(v => v.floor == f))
                        {
                            var off = new Vector3(0, f * HarrowGeometry.Storey, 0);
                            cam.transform.SetPositionAndRotation(v.eye + off, Quaternion.LookRotation(v.look - v.eye));
                            if (torch != null) torch.transform.SetPositionAndRotation(cam.transform.position + cam.transform.right * 0.25f - cam.transform.up * 0.2f, cam.transform.rotation);
                            Shot(cam, Path.Combine(dir, $"after_{state}_L{f}_{v.name}.jpg"), 1280, 720);
                        }
                    }
                Debug.Log("[Harrow] golden captures to " + dir);
            }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        private static void Shot(Camera cam, string file, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt; cam.aspect = (float)w / h; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToJPG(88));
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }

        public static void BuildFromCommandLine()
        {
            int code = 0;
            try { Build(!System.Environment.GetCommandLineArgs().Contains("-nobake")); }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
