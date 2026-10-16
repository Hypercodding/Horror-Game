using System;
using System.Collections;
using System.IO;
using HollowLaws.Game.Office;
using HollowLaws.Game.Online;
using HollowLaws.Game.Player;
using HollowLaws.Net;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HollowLaws.Tests
{
    /// <summary>
    /// Screenshots of the Warden Room (each Warden) and the lobby (1 human + AI, then 3 humans on the loopback cloud) in
    /// the real office scene, UI included, at 2400 x 1080 (a 20:9 phone) into reports/screens/lobby/. Opt-in and needs the
    /// GPU (no -nographics):  HL_CAPTURE=1 Unity -batchmode -projectPath unity -runTests -testPlatform PlayMode
    ///   -testFilter HollowLaws.Tests.LobbyCapture   (scripts/capture_lobby.sh)
    /// The office canvas is switched to camera space for the capture so the camera's texture holds the UI too.
    /// </summary>
    public class LobbyCapture
    {
        private const int W = 2400, H = 1080;
        private RenderTexture _rt;
        private Camera _cam;
        private string _dir;
        private string _savedProfile;
        private string _suffix = "";

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CaptureTheWardenRoomAndTheLobby()
        {
            if (Environment.GetEnvironmentVariable("HL_CAPTURE") != "1") Assert.Ignore("set HL_CAPTURE=1 (and run with graphics) to capture");
            LogAssert.ignoreFailingMessages = true;
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens", "lobby"));
            Directory.CreateDirectory(_dir);
            string tier = Environment.GetEnvironmentVariable("HL_CAPTURE_TIER") ?? "High";
            int q = Array.IndexOf(QualitySettings.names, tier);
            if (q >= 0) QualitySettings.SetQualityLevel(q, true);
            if (tier != "High") _suffix = "_" + tier.ToLowerInvariant();
            _savedProfile = PlayerPrefs.GetString(PlayerProfile.Key, "");
            var p = PlayerProfile.Load();
            p.name = "Sam Hale"; p.character = 0; p.tint = 0;
            p.Save();
            NetService.ForceLoopback = true;
            NetService.LoadSceneOnStart = false;
            NetService.FakeFriends = 0;
            int savedConsent = PlayerPrefs.GetInt(VoiceConsent.Key, 0), savedSeen = PlayerPrefs.GetInt(HollowLaws.Game.Case.HowToPlay.SeenKey, 0);
            VoiceConsent.ResetForTests();                                   // the first lobby asks about voice, then shows how to play
            PlayerPrefs.DeleteKey(HollowLaws.Game.Case.HowToPlay.SeenKey);
            try
            {
#if UNITY_EDITOR
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    "Assets/Maps/Office/Office.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
                yield return null;
                var menu = UnityEngine.Object.FindAnyObjectByType<OfficeMenu>();
                Assert.IsNotNull(menu);
                yield return null;                                           // Start builds the UI
                _cam = menu.officeCamera;
                _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
                _cam.targetTexture = _rt;
                var canvas = menu.GetComponentInChildren<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = _cam;
                canvas.planeDistance = 0.2f;
                // on the UI layer, as the lobby's frozen office camera still draws that layer (an overlay canvas needs nothing)
                foreach (var t in canvas.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
                yield return Wait(2.5f);
                yield return Shot("00_office_home");

                menu.OpenWardenRoom();
                yield return Wait(2.5f);
                Assert.IsTrue(menu.Warden.HasStage, "the office scene has no locker room");
                yield return Shot("01_warden_room_porter");
                menu.Warden.Select(1);
                menu.Warden.SelectTint(3);
                yield return Wait(2.0f);
                yield return Shot("02_warden_room_sister");
                menu.Warden.Select(2);
                menu.Warden.SelectTint(2);
                menu.Warden.TypeName("Old Joe");
                yield return Wait(2.0f);
                yield return Shot("03_warden_room_senior");
                menu.Warden.TypeName("x");
                yield return Wait(0.3f);
                yield return Shot("04_warden_room_name_error");
                menu.Warden.TypeName("Sam Hale");
                menu.Warden.Select(0);
                menu.Warden.SelectTint(0);
                menu.Back();
                yield return Wait(1.5f);

                menu.OpenFriends();
                yield return Wait(2.2f);
                yield return Shot("05_friends_ways_in");
                menu.Friends.Create();
                yield return Until(() => menu.Friends.View == "lobby", 5f);
                yield return Wait(2.5f);                                      // portraits render one per frame
                Assert.AreEqual("voice", menu.Friends.Card, "the first friends lobby asks about voice chat first");
                yield return Shot("05b_lobby_voice_card");
                menu.Friends.ShowHowTo(0);
                yield return Wait(0.5f);
                yield return Shot("05c_lobby_how_to_play");
                menu.Friends.ShowHowTo(2);
                yield return Wait(0.3f);
                menu.Friends.ShowHowTo(2);
                PlayerPrefs.SetInt(VoiceConsent.Key, 2);
                menu.Friends.Leave();
                menu.Friends.Create();
                yield return Until(() => menu.Friends.View == "lobby", 5f);
                yield return Wait(2.5f);
                Assert.AreEqual("", menu.Friends.Card, "asked once: the next lobby goes straight in");
                yield return Shot("06_lobby_1_human_ai");

                NetService.FakeFriends = 2;
                menu.Friends.Leave();
                menu.Friends.Create();
                var svc = NetService.Instance;
                yield return Until(() => svc.Driver.Lobby.Count == 3 && svc.Driver.AllReady, 10f);
                yield return Wait(2.5f);
                yield return Shot("07_lobby_3_humans");                     // friends only (AI fill off by default)
                menu.Friends.ToggleAiFill();
                yield return Wait(2.5f);
                yield return Shot("08_lobby_3_humans_ai_on");
                menu.Friends.Leave();
            }
            finally
            {
                PlayerPrefs.SetString(PlayerProfile.Key, _savedProfile);
                PlayerPrefs.SetInt(VoiceConsent.Key, savedConsent);
                PlayerPrefs.SetInt(HollowLaws.Game.Case.HowToPlay.SeenKey, savedSeen);
                PlayerPrefs.Save();
                NetService.ForceLoopback = false;
                NetService.LoadSceneOnStart = true;
                NetService.FakeFriends = 2;
                if (NetService.Instance != null) UnityEngine.Object.Destroy(NetService.Instance.gameObject);
                if (_cam != null) _cam.targetTexture = null;
                if (_rt != null) _rt.Release();
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static IEnumerator Until(Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end) yield return null;
        }

        private IEnumerator Shot(string name)
        {
            yield return null;                                       // (WaitForEndOfFrame never comes in batch mode)
            yield return null;
            var old = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(_dir, name + _suffix + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
            Debug.Log("[LobbyCapture] " + name);
        }
    }
}
