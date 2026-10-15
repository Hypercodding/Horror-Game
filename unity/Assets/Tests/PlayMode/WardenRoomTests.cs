using System.Collections;
using System.Linq;
using HollowLaws.Game.Office;
using HollowLaws.Game.Online;
using HollowLaws.Game.Player;
using HollowLaws.Net;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    /// <summary>The Warden Room and the redesigned lobby build and work (no office scene: the screens alone).</summary>
    public class WardenRoomTests
    {
        private GameObject _office;
        private string _saved;

        [SetUp]
        public void SetUp()
        {
            _saved = PlayerPrefs.GetString(PlayerProfile.Key, null);
            PlayerPrefs.DeleteKey(PlayerProfile.Key);
            NetService.LoadSceneOnStart = false;
        }

        [TearDown]
        public void TearDown()
        {
            if (_office != null) Object.Destroy(_office);
            if (NetService.Instance != null) Object.Destroy(NetService.Instance.gameObject);
            NetService.ForceLoopback = false;
            NetService.LoadSceneOnStart = true;
            NetService.FakeFriends = 2;
            if (_saved != null) PlayerPrefs.SetString(PlayerProfile.Key, _saved); else PlayerPrefs.DeleteKey(PlayerProfile.Key);
            PlayerPrefs.Save();
        }

        private IEnumerator Office()
        {
            _office = new GameObject("Office");
            _office.AddComponent<OfficeMenu>();
            yield return null;
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator TheWardenRoomChangesAndSavesWhoYouAre()
        {
            yield return Office();
            var menu = _office.GetComponent<OfficeMenu>();
            menu.OpenWardenRoom();
            Assert.AreEqual("warden", menu.Current);
            var room = menu.Warden;
            Assert.IsNotNull(room);
            Assert.AreEqual(0, room.Character);
            room.Next();
            room.Next();
            Assert.AreEqual(2, room.Character);
            room.Next();
            Assert.AreEqual(0, room.Character);
            room.Previous();
            Assert.AreEqual(2, room.Character);
            room.SelectTint(4);
            room.TypeName("a");
            yield return null;
            Assert.IsFalse(room.Valid);
            StringAssert.Contains("2", room.NameError);
            room.Save();                                                     // refused: nothing saved
            Assert.AreEqual(0, PlayerProfile.Load().character);
            room.TypeName("Ruth Ellis");
            Assert.IsTrue(room.Valid);
            room.Save();
            var p = PlayerProfile.Load();
            Assert.AreEqual("Ruth Ellis", p.name);
            Assert.AreEqual(2, p.character);
            Assert.AreEqual(4, p.tint);
            // going back keeps a valid change without SAVE
            menu.OpenWardenRoom();
            room.Select(1);
            menu.Back();
            Assert.AreEqual("home", menu.Current);
            Assert.AreEqual(1, PlayerProfile.Load().character);
        }

        [UnityTest]
        public IEnumerator TheLobbyShowsPeopleAndTheAiWhoFillIn()
        {
            NetService.ForceLoopback = true;
            NetService.FakeFriends = 2;
            var p = PlayerProfile.Load();
            p.name = "Sam Hale"; p.character = 0; p.Save();
            yield return Office();
            var menu = _office.GetComponent<OfficeMenu>();
            menu.OpenFriends();
            var friends = menu.Friends;
            friends.Create();
            yield return Until(() => friends.View == "lobby", 3f);
            var d = NetService.Instance.Driver;
            yield return Until(() => d.Lobby.Count == 3 && d.AllReady, 8f);
            friends.ToggleAiFill();                                  // friends rooms start without AI; the host turns it on
            yield return new WaitForSeconds(0.5f);
            var kinds = friends.Cards.Select(c => c.Kind).ToArray();
            CollectionAssert.AreEqual(new[] { "person", "person", "person", "ai", "open" }, kinds);
            Assert.AreEqual("SAM HALE", friends.Cards[0].ShownName);
            Assert.IsTrue(friends.Cards.Take(3).Select(c => c.ShownName).Contains("INES VARGA"));
            // the AI takes a body nobody chose: Sam is the porter, Ines the sister, Joe the senior -> anyone; its name is one of the night shift
            StringAssert.IsMatch("^(MARA|ELI|RUTH|TOMAS)$", friends.Cards[3].ShownName);

            // the host changes Warden in the lobby by tapping their own card: everyone sees it
            friends.ChangeMyLook();
            yield return new WaitForSeconds(1.5f);
            var fake = NetService.Instance.Rig.Phones.First(ph => ph.Session.Name == "Ines Varga");
            var host = fake.Driver.Lobby.First(e => e.IsMaster);
            Assert.AreEqual(1, host.Look.Character);
            Assert.AreEqual("Sam Hale", host.Name);

            d.StartMatch();
            yield return Until(() => d.Match != null, 3f);
            Assert.AreEqual("Sam Hale", d.Slots.First(s => s.PeerId == d.Session.LocalPeerId).Name);
        }
    }
}
