using System;
using System.Collections;
using System.IO;
using HollowLaws.Game.Office;
using HollowLaws.Game.Online;
using HollowLaws.Game.Player;
using HollowLaws.Net;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    /// <summary>
    /// The Ward Sister (SK_WardenF) in the Warden Room, judged where players see her up close: the turntable as the
    /// room shows it (front three-quarter, side, back), head close-ups lit by the room's own tube and rim light, and the
    /// lobby portrait exactly as the stage renders it. Into reports/screens/wardenf_hair/&lt;tag&gt;_room_*.png. Opt-in,
    /// needs the GPU (no -nographics):
    ///   HL_CAPTURE=1 HL_TAG=after Unity -batchmode -projectPath unity -runTests -testPlatform PlayMode
    ///     -testFilter HollowLaws.Tests.WardenSisterCapture
    /// HL_CAPTURE_TIER=Low for the Low tier (suffix _low).
    /// </summary>
    public class WardenSisterCapture
    {
        private const int W = 2400, H = 1080;
        private string _dir, _tag, _suffix = "";

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CaptureTheWardSister()
        {
            if (Environment.GetEnvironmentVariable("HL_CAPTURE") != "1") Assert.Ignore("set HL_CAPTURE=1 (and run with graphics) to capture");
            LogAssert.ignoreFailingMessages = true;
            _tag = Environment.GetEnvironmentVariable("HL_TAG") ?? "after";
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens", "wardenf_hair"));
            Directory.CreateDirectory(_dir);
            string tier = Environment.GetEnvironmentVariable("HL_CAPTURE_TIER") ?? "High";
            int q = Array.IndexOf(QualitySettings.names, tier);
            if (q >= 0) QualitySettings.SetQualityLevel(q, true);
            if (tier != "High") _suffix = "_" + tier.ToLowerInvariant();
            string saved = PlayerPrefs.GetString(PlayerProfile.Key, "");
            NetService.ForceLoopback = true;
            NetService.LoadSceneOnStart = false;
            NetService.FakeFriends = 0;
            Camera close = null;
            RenderTexture rt = null;
            try
            {
#if UNITY_EDITOR
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    "Assets/Maps/Office/Office.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
                yield return null;
                var menu = UnityEngine.Object.FindAnyObjectByType<OfficeMenu>();
                Assert.IsNotNull(menu);
                yield return null;
                var stage = WardenStage.Find();
                Assert.IsNotNull(stage, "no Warden stage in the office");
                rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
                var cam = menu.officeCamera;
                var canvas = menu.GetComponentInChildren<Canvas>();
                if (canvas != null) canvas.enabled = false;                      // the Warden, not the panel
                cam.targetTexture = rt;

                menu.OpenWardenRoom();
                yield return Wait(2.0f);
                menu.Warden.Select(1);
                menu.Warden.SelectTint(0);
                yield return Wait(2.0f);
                yield return Shot(rt, "room_turntable_front");
                foreach (var (yaw, name) in new[] { (90f, "side"), (180f, "back"), (250f, "back_tq") })
                {
                    stage.ResetSpin(yaw);
                    yield return Wait(1.2f);
                    yield return Shot(rt, "room_turntable_" + name);
                }

                // head close-ups with a second camera made like the office one (same URP settings, post-processing)
                close = UnityEngine.Object.Instantiate(cam.gameObject).GetComponent<Camera>();
                foreach (var c in close.GetComponents<MonoBehaviour>()) if (!(c is UniversalAdditionalCameraData)) c.enabled = false;
                foreach (var l in close.GetComponents<AudioListener>()) l.enabled = false;
                close.fieldOfView = 24f;
                close.targetTexture = rt;
                cam.targetTexture = null;
                cam.enabled = false;
                Transform head = null;
                foreach (var t in stage.turntable.GetComponentsInChildren<Transform>())
                    if (t.name == "head" && t.gameObject.activeInHierarchy) head = t;
                Assert.IsNotNull(head, "no head bone on the turntable");
                foreach (var (yaw, name) in new[] { (20f, "front_tq"), (90f, "side"), (165f, "back_tq"), (210f, "back") })
                {
                    stage.ResetSpin(yaw);
                    yield return Wait(1.2f);
                    var target = head.position + head.up * 0.07f;
                    var from = target + (stage.view.position - target).normalized * 0.75f;
                    from.y = target.y + 0.06f;
                    close.transform.SetPositionAndRotation(from, Quaternion.LookRotation(target - from));
                    yield return Shot(rt, "room_close_" + name);
                }
                close.enabled = false;
                cam.enabled = true;
                cam.targetTexture = rt;
                stage.ResetSpin();
                menu.Back();
                yield return Wait(1.0f);

                // the lobby portrait, exactly as the stage renders it for a seat card
                var portrait = stage.PortraitOf(1, 0, false, out bool ready);
                Assert.IsNotNull(portrait, "the stage has no portrait camera");
                float until = Time.realtimeSinceStartup + 5f;
                while (!ready && Time.realtimeSinceStartup < until)
                {
                    yield return null;
                    portrait = stage.PortraitOf(1, 0, false, out ready);
                }
                Save(portrait, "room_lobby_portrait");
                stage.ReleasePortraits();
            }
            finally
            {
                PlayerPrefs.SetString(PlayerProfile.Key, saved);
                PlayerPrefs.Save();
                NetService.ForceLoopback = false;
                NetService.LoadSceneOnStart = true;
                NetService.FakeFriends = 2;
                if (NetService.Instance != null) UnityEngine.Object.Destroy(NetService.Instance.gameObject);
                if (close != null) UnityEngine.Object.Destroy(close.gameObject);
                if (rt != null) rt.Release();
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private IEnumerator Shot(RenderTexture rt, string name)
        {
            yield return null;
            yield return null;
            Save(rt, name);
        }

        private void Save(RenderTexture rt, string name)
        {
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(_dir, $"{_tag}_{name}{_suffix}.png"), tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
            Debug.Log("[WardenSisterCapture] " + name);
        }
    }
}
