using System.Collections;
using HollowLaws.Game.Office;
using HollowLaws.Game.Online;
using HollowLaws.Net;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    /// <summary>The office's FRIENDS screens on the loopback cloud: create, lobby, start; join failures; no-SDK message.</summary>
    public class FriendsFlowTests
    {
        private GameObject _office;

        [SetUp]
        public void SetUp()
        {
            NetService.LoadSceneOnStart = false;
        }

        [TearDown]
        public void TearDown()
        {
            if (_office != null) Object.Destroy(_office);
            if (NetService.Instance != null) Object.Destroy(NetService.Instance.gameObject);
            NetService.ForceLoopback = false;
            NetService.ForceNoOnline = false;
            NetService.LoadSceneOnStart = true;
        }

        private IEnumerator Office()
        {
            _office = new GameObject("Office");
            var menu = _office.AddComponent<OfficeMenu>();
            yield return null;                                         // Start builds the UI
            menu.SetMode(OfficeMenu.FrontMode.HollowLaws);              // the tab is remembered between runs; these rooms are Hollow Laws
            menu.OpenFriends();
            Assert.AreEqual("friends", menu.Current);
            Assert.IsNotNull(menu.Friends);
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator CreateFillsTheLobbyAndTheHostStarts()
        {
            NetService.ForceLoopback = true;
            yield return Office();
            var friends = _office.GetComponent<OfficeMenu>().Friends;
            friends.Create();
            Assert.AreEqual("busy", friends.View);
            yield return Until(() => friends.View == "lobby", 3f);
            Assert.AreEqual("lobby", friends.View);
            var d = NetService.Instance.Driver;
            Assert.IsTrue(d.Session.IsMaster);
            Assert.IsTrue(d.Session.Room.IsValid);
            yield return Until(() => d.Lobby.Count == 3 && d.AllReady, 8f);      // two fake friends join and get ready
            Assert.AreEqual(3, d.Lobby.Count);
            d.StartMatch();
            yield return Until(() => d.Match != null && d.Match.Tick > 20, 4f);
            Assert.AreEqual(NetPhase.Playing, d.Phase);
            Assert.AreEqual(3, d.Match.Players.FindAll(p => !p.IsBot).Count);
            Assert.AreEqual(0, d.Match.Players.FindAll(p => p.IsBot).Count);   // friends rooms start without AI (owner 2026-10-15)
        }

        [UnityTest]
        public IEnumerator TheHostsAiSwitchFillsEmptySeatsAndTheLobbySaysSo()
        {
            NetService.ForceLoopback = true;
            yield return Office();
            var friends = _office.GetComponent<OfficeMenu>().Friends;
            friends.Create();
            yield return Until(() => friends.View == "lobby", 3f);
            var d = NetService.Instance.Driver;
            yield return Until(() => d.Lobby.Count == 3 && d.AllReady, 8f);
            yield return new WaitForSecondsRealtime(0.5f);                       // the lobby refreshes five times a second
            Assert.AreEqual("AI WARDENS: OFF", friends.AiSwitchText);
            StringAssert.StartsWith("Friends only: 3 Wardens", friends.AiNote);
            Assert.AreEqual("open", friends.Cards[3].Kind);
            Assert.AreEqual("open", friends.Cards[4].Kind);
            friends.ToggleAiFill();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(d.AiFill);
            Assert.AreEqual("AI WARDENS: ON", friends.AiSwitchText);
            StringAssert.StartsWith("1 AI Warden fills the empty seat", friends.AiNote);
            Assert.AreEqual("ai", friends.Cards[3].Kind);
            Assert.AreEqual("open", friends.Cards[4].Kind);                     // the AI team is four
            foreach (var phone in NetService.Instance.Rig.Phones)                // the guests see the switch (read-only)
                if (phone.Session.Room.Equals(d.Session.Room)) Assert.IsTrue(phone.Driver.AiFill);
            d.StartMatch();
            yield return Until(() => d.Match != null && d.Match.Tick > 20, 4f);
            Assert.AreEqual(3, d.Match.Players.FindAll(p => !p.IsBot).Count);
            Assert.AreEqual(1, d.Match.Players.FindAll(p => p.IsBot).Count);     // one AI in the empty seat, at the start
        }

        [UnityTest]
        public IEnumerator TheFirstLobbyAsksAboutVoiceThenShowsHowToPlayNeverInTheMatch()
        {
            // lead QA 2026-10-16: the Android microphone dialog came up at match start and stayed over the game
            int consent = PlayerPrefs.GetInt(HollowLaws.Game.Player.VoiceConsent.Key, 0), seen = PlayerPrefs.GetInt(HollowLaws.Game.Case.HowToPlay.SeenKey, 0);
            try
            {
                HollowLaws.Game.Player.VoiceConsent.ResetForTests();
                PlayerPrefs.DeleteKey(HollowLaws.Game.Case.HowToPlay.SeenKey);
                NetService.ForceLoopback = true;
                NetService.FakeFriends = 0;
                yield return Office();
                var friends = _office.GetComponent<OfficeMenu>().Friends;
                friends.Create();
                yield return Until(() => friends.View == "lobby", 3f);
                Assert.AreEqual("voice", friends.Card, "our own explainer comes first, in the lobby");
                Assert.IsFalse(HollowLaws.Game.Player.VoiceConsent.Asked);
                friends.ShowVoiceCard();
                // NOT NOW: declined, no system dialog; then how a case works
                var no = friends.GetComponentsInChildren<UnityEngine.UI.Button>(true);
                foreach (var b in no) if (b.GetComponentInChildren<UnityEngine.UI.Text>()?.text == "NOT NOW") { b.onClick.Invoke(); break; }
                Assert.AreEqual(HollowLaws.Game.Player.VoiceConsent.State.Declined, HollowLaws.Game.Player.VoiceConsent.Current);
                Assert.AreEqual("howto0", friends.Card);
                friends.ShowHowTo(2);
                Assert.AreEqual("howto2", friends.Card);
                friends.Leave();
                friends.Create();
                yield return Until(() => friends.View == "lobby", 3f);
                Assert.AreEqual("", friends.Card, "asked once");
            }
            finally
            {
                PlayerPrefs.SetInt(HollowLaws.Game.Player.VoiceConsent.Key, consent);
                PlayerPrefs.SetInt(HollowLaws.Game.Case.HowToPlay.SeenKey, seen);
                NetService.FakeFriends = 2;
            }
        }

        [UnityTest]
        public IEnumerator AFullRoomSaysSoAndOffersToCreateInstead()
        {
            NetService.ForceLoopback = true;
            yield return Office();
            var friends = _office.GetComponent<OfficeMenu>().Friends;
            var svc = NetService.Ensure();                                       // builds the dev cloud and its rooms
            var full = svc.DevRooms.Find(r => r.label == "full").code;
            friends.TypeCode(full.ToString().ToLowerInvariant());
            friends.Join();
            yield return Until(() => friends.View == "join", 3f);
            Assert.AreEqual("join", friends.View);
            StringAssert.Contains("full", friends.Status.ToLowerInvariant());
            friends.TypeCode("EU-K7Q");
            friends.Join();                                                      // not a code: says why, does not try
            Assert.AreEqual("join", friends.View);
        }

        [UnityTest]
        public IEnumerator WithoutOnlineItExplainsInsteadOfFailing()
        {
            NetService.ForceLoopback = false;
            NetService.ForceNoOnline = true;                                     // a build without Photon App IDs
            yield return Office();
            var friends = _office.GetComponent<OfficeMenu>().Friends;
            Assert.IsFalse(NetService.OnlineAvailable);
            friends.Create();
            Assert.AreEqual("home", friends.View);
            StringAssert.Contains("Online play", friends.Status);
        }
    }
}
