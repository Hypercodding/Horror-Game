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
            Assert.AreEqual(1, d.Match.Players.FindAll(p => p.IsBot).Count);   // one AI fills the team of four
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
