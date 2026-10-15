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
    /// The golden assets (research/27 Days 44-45) judged where they live: the real Saltmarsh scene through the player's
    /// own camera (URP, post-processing, the player's arms holding SM_HandTorch, its light at the lens, dimmed near walls
    /// as TorchNearDim does), each asset framed in its room at 1 m, 2.5 m and 6 m, at quality High and Low (Low's URP
    /// asset, LOD bias and half-size textures). Before/after pairs go side by side in reports/screens/golden/.
    /// Needs the GPU:  scripts/unity_graphics.sh HollowLaws.EditorTools.GoldenCapture.RunFromCommandLine -tag after
    /// Writes reports/screens/golden/&lt;tag&gt;_&lt;tier&gt;_&lt;asset&gt;_&lt;distance&gt;.jpg (1600x720). HL_ONLY=door,bed limits it to some assets; HL_NO_TRIM=1 hides the wall trim (a like-for-like "before").
    /// </summary>
    public static class GoldenCapture
    {
        private const string ScenePath = "Assets/Maps/Saltmarsh/Saltmarsh.unity";
        private const int W = 1600, H = 720;

        // asset, the point to look at (Unity metres), the direction from it toward the camera (flat), eye height
        private static readonly (string name, Vector3 target, Vector3 away, float eye)[] Spots =
        {
            ("door", new Vector3(24f, 1.15f, 5f), new Vector3(1f, 0f, -0.45f), 1.62f),              // rotunda -> lower ward, from the ward
            ("bed", new Vector3(27.45f, 0.3f, 2.4f), new Vector3(1f, 0f, -0.25f), 1.62f),           // hide bed, lower ward: side rail, spring edge, castor
            ("bed_end", new Vector3(27f, 0.8f, 3.97f), new Vector3(0.55f, 0f, 1f), 1.62f),            // its end frame: bent tube, rods
            ("lantern", new Vector3(47.58f, 4.95f, 1.4f), new Vector3(-1f, 0f, 0.7f), 5.62f),       // lit, on the matron's office cabinet
            ("lantern_dead", new Vector3(4.2f, 0.15f, 31.4f), new Vector3(1f, 0f, 0.6f), 1.62f),    // burnt out on the morgue floor
            ("trim", new Vector3(24.1f, 0.25f, 2.2f), new Vector3(1f, 0f, 0.25f), 1.62f),             // lower ward, west wall base: cove skirting
            ("trim_cap", new Vector3(24.1f, 1.45f, 2.2f), new Vector3(1f, 0f, 0.25f), 1.62f),         // the cap rail on the tile line, same wall
        };
        private static readonly float[] Distances = { 1f, 2.5f, 6f };

        public static void RunFromCommandLine()
        {
            int code = 0;
            try
            {
                var args = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(args, "-tag");
                Run(Environment.GetEnvironmentVariable("HL_TAG") ?? (i >= 0 && i + 1 < args.Length ? args[i + 1] : "after"));
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        public static void Run(string tag)
        {
            EditorSceneManager.OpenScene(ScenePath);
            string only = Environment.GetEnvironmentVariable("HL_ONLY");
            var fpa = UnityEngine.Object.FindObjectsByType<FirstPersonArms>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault()
                      ?? throw new Exception("no FirstPersonArms in " + ScenePath);
            var cam = fpa.playerCamera;
            fpa.enabled = false;
            cam.fieldOfView = 68f;                                              // GameSettings default
            cam.nearClipPlane = 0.05f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var player = cam.transform;
            player.SetParent(null, true);
            // HL_NO_TRIM=1: the same scene without the golden wall trim (a like-for-like "before" for the trim)
            if (Environment.GetEnvironmentVariable("HL_NO_TRIM") == "1")
                foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (t.name.StartsWith("Trim_", StringComparison.Ordinal) || t.name == "TrimGuard") t.gameObject.SetActive(false);
            // the Matron stays out of the shots
            foreach (var mv in UnityEngine.Object.FindObjectsByType<HollowLaws.Game.Presentation.MatronView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                mv.gameObject.SetActive(false);

            // the player's arms and torch, exactly as FirstPersonArms.Start puts them together (for scale against the hands)
            Transform lens = null;
            var armsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WardenSetup.ArmsPrefabPath);
            var torchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Environment/SM_HandTorch.fbx");
            if (armsPrefab != null && torchPrefab != null)
            {
                var arms = UnityEngine.Object.Instantiate(armsPrefab, player, false).transform;
                arms.localPosition = Vector3.zero;
                arms.localRotation = Quaternion.identity;
                foreach (var r in arms.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
                var anim = arms.GetComponentInChildren<Animator>();
                var idle = AssetDatabase.LoadAllAssetsAtPath(WardenSetup.ArmsPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == "FP_Idle");
                var socket = arms.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "torch_socket.R");
                if (socket != null)
                {
                    var torch = UnityEngine.Object.Instantiate(torchPrefab, socket, false).transform;
                    torch.localPosition = new Vector3(0f, -0.034f, 0f);
                    torch.localRotation = Quaternion.identity;
                    foreach (var r in torch.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    lens = new GameObject("Lens").transform;
                    lens.SetParent(torch, false);
                    lens.localPosition = new Vector3(0f, 0.034f, 0.13f);
                }
                if (idle != null && anim != null) idle.SampleAnimation(anim.gameObject, 0f);
            }
            var light = fpa.torchLight;
            var baseColor = light != null ? light.color : Color.white;
            var dimmer = light != null ? light.GetComponent<HollowLaws.Game.Presentation.TorchNearDim>() : null;

            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens", "golden"));
            Directory.CreateDirectory(dir);

            void Shot(string file)
            {
                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, file + ".jpg"), tex.EncodeToJPG(92));
                cam.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }

            foreach (var tier in new[] { "High", "Low" })
            {
                int q = Array.IndexOf(QualitySettings.names, tier);
                if (q >= 0) QualitySettings.SetQualityLevel(q, true);
                foreach (var (name, target, away, eye) in Spots)
                {
                    if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(name)) continue;
                    var dirAway = away.normalized;
                    foreach (var d in Distances)
                    {
                        var from = new Vector3(target.x, eye, target.z) + dirAway * d;
                        player.SetPositionAndRotation(from, Quaternion.LookRotation(target - from));
                        if (light != null)
                        {
                            light.transform.position = lens != null ? lens.position : from + player.right * 0.12f - player.up * 0.2f;
                            light.transform.rotation = Quaternion.LookRotation(target - light.transform.position);
                            float full = dimmer != null ? dimmer.fullAtM : 4f, min = dimmer != null ? dimmer.minScale : 0.14f;
                            float k = Vector3.Distance(light.transform.position, target) / full;
                            light.color = baseColor * Mathf.Max(min, Mathf.Min(1f, k * Mathf.Sqrt(k)));
                        }
                        Shot($"{tag}_{tier.ToLowerInvariant()}_{name}_{d:0.0}m");
                    }
                }
            }
            Debug.Log("[GoldenCapture] wrote " + tag + "_*.jpg to " + dir);
        }
    }
}
