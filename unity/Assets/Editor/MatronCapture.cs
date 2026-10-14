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
    /// The Matron's close-ups as the player sees them, in the real Saltmarsh scene at quality High through the player's
    /// own camera (URP, post-processing), with the player's torch light at the lens: the binding (her bowed idle pose at
    /// the 1.3 m MatronView keeps), the windup at 1.0 m, and CaughtView's stare (0.75 m from her face) and glimpse
    /// (0.58 m, from under the hair). In a dark room (linen store) and in the lair (boiler room).
    /// Needs the GPU:  scripts/unity_graphics.sh HollowLaws.EditorTools.MatronCapture.RunFromCommandLine -tag after
    /// Writes reports/screens/matron_hair/&lt;tag&gt;_&lt;room&gt;_&lt;shot&gt;.png (1920x864).
    /// </summary>
    public static class MatronCapture
    {
        private const string ScenePath = "Assets/Maps/Saltmarsh/Saltmarsh.unity";
        private const int W = 1920, H = 864;

        private static readonly (string name, Vector3 eye, Vector3 look)[] Rooms =
        {
            ("dark", new Vector3(31f, 1.62f, 15f), new Vector3(25f, 1.62f, 11f)),
            ("lair", new Vector3(12.5f, 1.62f, 22.5f), new Vector3(19f, 1.62f, 27.5f)),
        };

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

        /// <summary>Re-import the Matron (materials, prefab) first, then capture. NB: clips sampled in the same session as
        /// the re-import do not pose her (she stays upright); for poses, run RunFromCommandLine in a second session.</summary>
        public static void ImportAndCaptureFromCommandLine()
        {
            int code = 0;
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                MatronSetup.Run();
                AssetDatabase.SaveAssets();
                Run(Environment.GetEnvironmentVariable("HL_TAG") ?? "after");
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        public static void Run(string tag)
        {
            EditorSceneManager.OpenScene(ScenePath);
            int high = Array.IndexOf(QualitySettings.names, "High");
            if (high >= 0) QualitySettings.SetQualityLevel(high, true);
            var fpa = UnityEngine.Object.FindObjectsByType<FirstPersonArms>(FindObjectsInactive.Include, FindObjectsSortMode.None).First();
            var cam = fpa.playerCamera;
            fpa.enabled = false;
            cam.fieldOfView = 68f;
            cam.nearClipPlane = 0.02f;                                   // CaughtView's close-up clip plane
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            var light = fpa.torchLight;
            var baseColor = light != null ? light.color : Color.white;
            var dimmer = light != null ? light.GetComponent<HollowLaws.Game.Presentation.TorchNearDim>() : null;
            var player = cam.transform;
            player.SetParent(null, true);
            // whatever Matron the scene already has stays out of the shot
            foreach (var mv in UnityEngine.Object.FindObjectsByType<HollowLaws.Game.Presentation.MatronView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                mv.gameObject.SetActive(false);

            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens", "matron_hair"));
            Directory.CreateDirectory(dir);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MatronSetup.PrefabPath);
            var clips = AssetDatabase.LoadAllAssetsAtPath(MatronSetup.ModelPath).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);

            void Shot(string name)
            {
                if (Environment.GetEnvironmentVariable("HL_CROWN_ONLY") == "1" && !name.Contains("crown")) return;
                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing == 0 ? 4 : QualitySettings.antiAliasing) };   // High: MSAA 4x, as on device (alpha-to-coverage needs it)
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"{tag}_{name}.png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }

            foreach (var (room, eye, look) in Rooms)
            {
                var fwd = Vector3.ProjectOnPlane(look - eye, Vector3.up).normalized;
                GameObject m = null;
                Animator anim = null;
                Transform Head() => m.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "head");

                void Stage(float dist, string clip, float at)
                {
                    // a fresh Matron for every pose: once she has been rendered, SampleAnimation no longer poses her
                    if (m != null) UnityEngine.Object.DestroyImmediate(m);
                    m = UnityEngine.Object.Instantiate(prefab);
                    anim = m.GetComponentInChildren<Animator>();
                    if (anim != null) anim.enabled = false;
                    var hide = Environment.GetEnvironmentVariable("HL_HIDE");
                    if (!string.IsNullOrEmpty(hide))
                        foreach (var r in m.GetComponentsInChildren<Renderer>(true)) if (r.name.Contains(hide)) r.enabled = false;
                    m.transform.SetPositionAndRotation(new Vector3(eye.x, 0f, eye.z) + fwd * dist, Quaternion.LookRotation(-fwd));
                    if (clips.TryGetValue(clip, out var c) && anim != null) c.SampleAnimation(anim.gameObject, at * c.length);
                }

                void Aim(Vector3 from, Vector3 at)
                {
                    player.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
                    if (light != null)
                    {
                        light.transform.position = from + player.right * 0.12f - player.up * 0.2f;    // the torch, low right
                        light.transform.rotation = Quaternion.LookRotation(at - light.transform.position);
                        // as TorchNearDim does in play: the beam's colour falls with distance to what it hits inside 4 m
                        float full = dimmer != null ? dimmer.fullAtM : 4f, min = dimmer != null ? dimmer.minScale : 0.14f;
                        float d = Vector3.Distance(light.transform.position, at) / full;
                        light.color = baseColor * Mathf.Max(min, Mathf.Min(1f, d * Mathf.Sqrt(d)));
                    }
                }

                // the binding: her bowed, peering rest pose at the 1.3 m MatronView keeps
                Stage(1.3f, "Matron_Idle", 0.25f);
                var h = Head();
                Aim(eye, h != null ? h.position : eye + fwd);
                Shot($"{room}_binding_1.3m");
                // the windup: drawn up to full height, at 1.0 m
                Stage(1.0f, "Matron_Windup", 0.95f);
                h = Head();
                Aim(eye, h != null ? h.position : eye + fwd);
                Shot($"{room}_windup_1.0m");
                // CaughtView's stare (0.75 m from her face, a little below her eyes) and glimpse (0.58 m, from below)
                Stage(1.3f, "Matron_Idle", 0.25f);
                h = Head();
                var face = (h != null ? h.position : eye + fwd) + Vector3.up * 0.1f;
                var toMe = Vector3.ProjectOnPlane(eye - face, Vector3.up).normalized;
                Aim(face + toMe * 0.75f - Vector3.up * 0.05f, face);
                Shot($"{room}_caught_stare");
                Aim(face + toMe * 0.58f - Vector3.up * 0.22f, face);
                Shot($"{room}_caught_glimpse");
                // the binding seen from above: she bows, MatronView keeps her HEAD 1.1 m+ from the camera, so the
                // player looks down on her crown (3/4 from above at 1.1 and 1.3 m head distance, and a steeper view)
                foreach (var (hd, lift, clip, at) in new[] { (1.1f, 0f, "Matron_Strike", 0.8f), (1.3f, 0f, "Matron_Strike", 0.8f),
                                                             (1.1f, 0.25f, "Matron_Strike", 0.8f), (1.1f, 0f, "Matron_Recover", 0.15f) })
                {
                    Stage(1.0f, clip, at);
                    h = Head();
                    var hp = h != null ? h.position : eye + fwd;
                    var cam0 = eye + Vector3.up * lift;
                    var flat = Vector3.ProjectOnPlane(hp - cam0, Vector3.up);
                    float dy = hp.y - cam0.y;
                    float horiz = Mathf.Sqrt(Mathf.Max(0.01f, hd * hd - dy * dy));
                    m.transform.position += fwd * (horiz - flat.magnitude);              // head exactly hd from the eye
                    h = Head();
                    Aim(cam0, h != null ? h.position : hp);
                    Shot($"{room}_crown_{hd:0.0}m" + (lift > 0 ? "_above" : "") + (clip == "Matron_Recover" ? "_recover" : ""));
                }
                UnityEngine.Object.DestroyImmediate(m);
            }
            Debug.Log("[MatronCapture] wrote " + tag + "_*.png to " + dir);
        }
    }
}
