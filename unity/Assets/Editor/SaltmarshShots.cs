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
    /// The player's own view in the real Saltmarsh scene for art captures (as GoldenCapture builds it): the player camera
    /// with URP post, the first-person arms holding SM_HandTorch, the torch light at the lens and dimmed near walls like
    /// TorchNearDim. The Matron is hidden. Used by ClueGlowCapture and WardenHairCapture.
    /// </summary>
    public sealed class SaltmarshShots
    {
        public const string ScenePath = "Assets/Maps/Saltmarsh/Saltmarsh.unity";
        public Camera Cam { get; private set; }
        public Light Torch { get; private set; }
        public string Dir { get; private set; }
        private Transform _player, _lens;
        private Color _torchColor;
        private float _fullAt = 4f, _minScale = 0.14f;
        private readonly int _w, _h;

        public SaltmarshShots(string folder, int width = 1600, int height = 720)
        {
            _w = width; _h = height;
            EditorSceneManager.OpenScene(ScenePath);
            var fpa = UnityEngine.Object.FindObjectsByType<FirstPersonArms>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault()
                      ?? throw new Exception("no FirstPersonArms in " + ScenePath);
            Cam = fpa.playerCamera;
            fpa.enabled = false;
            Cam.fieldOfView = 68f;
            Cam.nearClipPlane = 0.05f;
            var data = Cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            _player = Cam.transform;
            _player.SetParent(null, true);
            foreach (var mv in UnityEngine.Object.FindObjectsByType<HollowLaws.Game.Presentation.MatronView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                mv.gameObject.SetActive(false);
            var armsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WardenSetup.ArmsPrefabPath);
            var torchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Environment/SM_HandTorch.fbx");
            if (armsPrefab != null && torchPrefab != null)
            {
                var arms = UnityEngine.Object.Instantiate(armsPrefab, _player, false).transform;
                foreach (var r in arms.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
                var anim = arms.GetComponentInChildren<Animator>();
                var idle = AssetDatabase.LoadAllAssetsAtPath(WardenSetup.ArmsPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == "FP_Idle");
                var socket = arms.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "torch_socket.R");
                if (socket != null)
                {
                    var torch = UnityEngine.Object.Instantiate(torchPrefab, socket, false).transform;
                    torch.localPosition = new Vector3(0f, -0.034f, 0f);
                    foreach (var r in torch.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    _lens = new GameObject("Lens").transform;
                    _lens.SetParent(torch, false);
                    _lens.localPosition = new Vector3(0f, 0.034f, 0.13f);
                }
                if (idle != null && anim != null) idle.SampleAnimation(anim.gameObject, 0f);
            }
            Torch = fpa.torchLight;
            _torchColor = Torch != null ? Torch.color : Color.white;
            var dim = Torch != null ? Torch.GetComponent<HollowLaws.Game.Presentation.TorchNearDim>() : null;
            if (dim != null) { _fullAt = dim.fullAtM; _minScale = dim.minScale; }
            Dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens", folder));
            Directory.CreateDirectory(Dir);
        }

        public static void Tier(string tier)
        {
            int q = Array.IndexOf(QualitySettings.names, tier);
            if (q >= 0) QualitySettings.SetQualityLevel(q, true);
        }

        /// <summary>Stand at `from`, look at `target`, the torch (on or off) aimed at it as the player would.</summary>
        public void Aim(Vector3 from, Vector3 target, bool torchOn)
        {
            _player.SetPositionAndRotation(from, Quaternion.LookRotation(target - from));
            if (Torch == null) return;
            Torch.enabled = torchOn;
            Torch.transform.position = _lens != null ? _lens.position : from + _player.right * 0.12f - _player.up * 0.2f;
            Torch.transform.rotation = Quaternion.LookRotation(target - Torch.transform.position);
            float k = Vector3.Distance(Torch.transform.position, target) / _fullAt;
            Torch.color = _torchColor * Mathf.Max(_minScale, Mathf.Min(1f, k * Mathf.Sqrt(k)));
        }

        public void Shot(string file)
        {
            var rt = new RenderTexture(_w, _h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            Cam.targetTexture = rt;
            Cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(_w, _h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, _w, _h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(Dir, file + ".jpg"), tex.EncodeToJPG(92));
            Cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        public static string Arg(string name, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
        }
    }
}
