using System;
using System.IO;
using System.Linq;
using HollowLaws.Game.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Judge the first-person arms where they live: the real Saltmarsh scene, quality High, the player's own camera
    /// (URP, post-processing on), the FPArms prefab and SM_HandTorch put together exactly as FirstPersonArms.Start does
    /// (torch on torch_socket.R at (0, -0.034, 0), the torch light at the lens, aimed where the camera looks). Every
    /// clip is sampled at a few times at a few spots and written to reports/screens/fp_hand/unity_*.png (1920x864).
    /// Needs the GPU:  scripts/unity_graphics.sh HollowLaws.EditorTools.FPHandCapture.RunFromCommandLine
    /// </summary>
    public static class FPHandCapture
    {
        private const string ScenePath = "Assets/Maps/Saltmarsh/Saltmarsh.unity";
        private const int W = 1920, H = 864;

        private static readonly (string name, Vector3 pos, Vector3 look)[] Spots =
        {
            ("rotunda", new Vector3(11.5f, 1.62f, 2f), new Vector3(20f, 1.4f, 10f)),
            ("ward", new Vector3(25f, 1.62f, 1.5f), new Vector3(38f, 1.2f, 8f)),
            ("dark", new Vector3(31f, 1.62f, 15f), new Vector3(25f, 1.2f, 11f)),
        };

        public static void RunFromCommandLine()
        {
            int code = 0;
            try { Run(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        /// <summary>Import the re-exported arms and torch first (materials, prefab, controller), then capture.</summary>
        public static void ImportAndCaptureFromCommandLine()
        {
            int code = 0;
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                KitMaterials.Ensure();
                var imp = (ModelImporter)AssetImporter.GetAtPath("Assets/Art/Environment/SM_HandTorch.fbx");
                imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
                imp.SaveAndReimport();
                WardenSetup.Run();
                AssetDatabase.SaveAssets();
                Run();
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        [MenuItem("Hollow Laws/Characters/Capture First-Person Hands")]
        public static void Run()
        {
            EditorSceneManager.OpenScene(ScenePath);
            int high = Array.IndexOf(QualitySettings.names, "High");
            if (high >= 0) QualitySettings.SetQualityLevel(high, true);
            var fpa = UnityEngine.Object.FindObjectsByType<FirstPersonArms>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault()
                      ?? throw new Exception("no FirstPersonArms in " + ScenePath);
            var cam = fpa.playerCamera;
            fpa.enabled = false;
            cam.fieldOfView = 68f;                                              // GameSettings default
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var armsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WardenSetup.ArmsPrefabPath);
            var torchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Environment/SM_HandTorch.fbx");

            // exactly as FirstPersonArms.Start
            var arms = UnityEngine.Object.Instantiate(armsPrefab, cam.transform, false).transform;
            arms.localPosition = Vector3.zero;
            arms.localRotation = Quaternion.identity;
            foreach (var r in arms.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            var anim = arms.GetComponentInChildren<Animator>();
            var socket = arms.GetComponentsInChildren<Transform>(true).First(t => t.name == "torch_socket.R");
            var torch = UnityEngine.Object.Instantiate(torchPrefab, socket, false).transform;
            torch.localPosition = new Vector3(0f, -0.034f, 0f);
            torch.localRotation = Quaternion.identity;
            foreach (var r in torch.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lens = new GameObject("Lens").transform;
            lens.SetParent(torch, false);
            lens.localPosition = new Vector3(0f, 0.034f, 0.13f);
            var light = fpa.torchLight;
            FirstPersonArms.MakeSpill(cam.transform, light);

            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens", "fp_hand"));
            Directory.CreateDirectory(dir);
            var clips = AssetDatabase.LoadAllAssetsAtPath(WardenSetup.ArmsPath).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
            var player = cam.transform;

            void Pose(AnimationClip clip, float t)
            {
                clip.SampleAnimation(anim.gameObject, t);
                if (light != null)
                {
                    light.transform.position = lens.position;
                    light.transform.rotation = player.rotation;
                }
            }

            void Shot(string name)
            {
                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"unity_{name}.png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }

            void Place(Vector3 pos, Vector3 look)
            {
                player.SetParent(null, true);
                player.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
            }

            foreach (var (name, pos, look) in Spots)
            {
                Place(pos, look);
                foreach (var clipName in new[] { "FP_Idle", "FP_Walk", "FP_Run", "FP_Crouch" })
                {
                    if (!clips.TryGetValue(clipName, out var clip)) continue;
                    if (name != "rotunda" && clipName != "FP_Idle") continue;            // every clip in one spot
                    var times = name == "rotunda" ? new[] { 0f, 0.33f, 0.66f } : new[] { 0f };
                    foreach (var f in times)
                    {
                        Pose(clip, f * clip.length);
                        Shot($"{name}_{clipName}_{Mathf.RoundToInt(f * 100):00}");
                    }
                }
            }
            // facing a wall at 1 m: find the nearest wall from the ward spot
            {
                var from = Spots[1].pos;
                Vector3 best = Vector3.forward; float bestD = 99f;
                for (int a = 0; a < 360; a += 10)
                {
                    var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                    if (Physics.Raycast(from, d, out var hit, 20f) && hit.distance < bestD) { bestD = hit.distance; best = d; }
                }
                var hitPt = from + best * bestD;
                var pos = hitPt - best * 1.0f;
                Place(pos, pos + best);
                Pose(clips["FP_Idle"], 0f);
                Shot("wall_1m_FP_Idle_00");
            }
            // the torch alone at arm's length in the dark room, lit by the player's torch (how teammates' torches read)
            {
                Place(Spots[2].pos, Spots[2].look);
                arms.gameObject.SetActive(false);
                var lone = UnityEngine.Object.Instantiate(torchPrefab);
                if (light != null) { light.transform.position = player.position + player.up * 0.1f; light.transform.rotation = player.rotation; }
                // in the edge of the beam (how you see a teammate's torch), then in its hot spot
                lone.transform.SetPositionAndRotation(player.TransformPoint(new Vector3(0.22f, -0.2f, 0.7f)),
                    player.rotation * Quaternion.Euler(-10f, 140f, 0f));                // lens half toward you
                Shot("torch_close");
                lone.transform.SetPositionAndRotation(player.TransformPoint(new Vector3(0.0f, -0.05f, 0.9f)),
                    player.rotation * Quaternion.Euler(-10f, 60f, 0f));
                Shot("torch_in_beam");
                UnityEngine.Object.DestroyImmediate(lone);
                arms.gameObject.SetActive(true);
            }
            // a teammate holding the same torch, as TeammateView puts it on their torch_socket.R
            {
                Place(Spots[0].pos, Spots[0].look);
                arms.gameObject.SetActive(false);
                var mate = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(WardenSetup.PrefabPath));
                var fwd = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
                var at = player.position + fwd * 1.6f + Vector3.Cross(Vector3.up, fwd) * 0.35f;
                at.y = player.position.y - 1.62f;
                mate.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Quaternion.Euler(0, -60f, 0) * -fwd));
                var manim = mate.GetComponentInChildren<Animator>();
                var mclip = AssetDatabase.LoadAllAssetsAtPath(WardenSetup.ModelPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == "Warden_Idle");
                if (mclip != null) mclip.SampleAnimation(manim.gameObject, 0.3f);
                var msock = mate.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "torch_socket.R");
                if (msock != null)
                {
                    var mt = UnityEngine.Object.Instantiate(torchPrefab, msock, false).transform;
                    mt.localPosition = new Vector3(0f, -0.034f, 0f);
                    mt.localRotation = Quaternion.identity;
                }
                if (light != null) { light.transform.position = player.position; light.transform.rotation = Quaternion.LookRotation((at + Vector3.up * 1.0f) - player.position); }
                player.rotation = Quaternion.LookRotation((at + Vector3.up * 1.1f) - player.position);
                Shot("teammate_torch");
                UnityEngine.Object.DestroyImmediate(mate);
                arms.gameObject.SetActive(true);
            }
            Debug.Log("[FPHandCapture] wrote unity_*.png to " + dir);
        }
    }
}
