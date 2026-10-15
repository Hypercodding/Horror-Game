using System.Linq;
using HollowLaws.Game.Player;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using HollowLaws.Net;
using HollowLaws.Sim;
using NUnit.Framework;
using UnityEngine;

namespace HollowLaws.Tests.EditMode
{
    /// <summary>The player profile is kept on the phone, repairs itself, and the night shift avoids the player's Warden.</summary>
    public class PlayerProfileTests
    {
        private string _saved, _oldName;

        [SetUp]
        public void SetUp()
        {
            _saved = PlayerPrefs.GetString(PlayerProfile.Key, null);
            _oldName = PlayerPrefs.GetString("hl.net.name", null);
            PlayerPrefs.DeleteKey(PlayerProfile.Key);
            PlayerPrefs.DeleteKey("hl.net.name");
            TeamIdentity.Invalidate();
        }

        [TearDown]
        public void TearDown()
        {
            if (_saved != null) PlayerPrefs.SetString(PlayerProfile.Key, _saved); else PlayerPrefs.DeleteKey(PlayerProfile.Key);
            if (_oldName != null) PlayerPrefs.SetString("hl.net.name", _oldName);
            PlayerPrefs.Save();
            TeamIdentity.Invalidate();
        }

        [Test]
        public void AProfileIsSavedAndLoaded()
        {
            var p = PlayerProfile.Load();
            StringAssert.StartsWith("Warden ", p.name);                       // a new install's default
            Assert.AreEqual(NameProblem.None, PlayerNames.Check(p.name, out _));
            p.name = "  Ines   Varga ";
            p.character = 1;
            p.tint = 3;
            p.Save();
            var q = PlayerProfile.Load();
            Assert.AreEqual("Ines Varga", q.name);
            Assert.AreEqual(1, q.character);
            Assert.AreEqual(3, q.tint);
            Assert.AreEqual(1, q.Look.Character);
        }

        [Test]
        public void ADamagedOrForgedSaveIsRepaired()
        {
            PlayerPrefs.SetString(PlayerProfile.Key, "{\"name\":\"<b>x\",\"character\":42,\"tint\":-3}");
            var p = PlayerProfile.Load();
            StringAssert.StartsWith("Warden ", p.name);
            Assert.AreEqual(0, p.character);
            Assert.AreEqual(0, p.tint);
            PlayerPrefs.SetString(PlayerProfile.Key, "not json {");
            Assert.DoesNotThrow(() => PlayerProfile.Load());
        }

        [Test]
        public void TheFirstOnlineBuildsNameIsKept()
        {
            PlayerPrefs.SetString("hl.net.name", "Night Owl");
            Assert.AreEqual("Night Owl", PlayerProfile.Load().name);
        }

        [Test]
        public void TheNightShiftWearsTheBodiesThePlayerDidNot()
        {
            var p = PlayerProfile.Load();
            p.name = "Sam";
            p.character = 1;                                                  // the ward sister
            p.Save();
            TeamIdentity.Invalidate();
            var m = new Match(SimContent.Load(), new MatchOptions { Seed = 7, Humans = 1, Bots = 3 });
            var me = TeamIdentity.Of(m, "p1", "p1");
            Assert.AreEqual("Sam", me.Name);
            Assert.AreEqual(1, me.Character);
            var bots = m.Players.Where(x => x.IsBot).Select(x => TeamIdentity.Of(m, x.Id, "p1")).ToList();
            Assert.AreEqual(3, bots.Count);
            // the two free bodies first; the third AI shares the least used one (three bodies, four Wardens)
            CollectionAssert.AreEquivalent(new[] { 0, 2 }, bots.Take(2).Select(b => b.Character).ToArray());
            Assert.IsTrue(bots.All(b => b.Character != 1) || bots.Count(b => b.Character == 1) <= 1);
            Assert.AreEqual(3, bots.Select(b => b.Name).Distinct().Count());
            Assert.IsTrue(bots.All(b => TeamLooks.BotNames.Contains(b.Name)));
            // stable: asking again gives the same people
            Assert.AreEqual(bots[0].Name, TeamIdentity.Of(m, m.Players.First(x => x.IsBot).Id, "p1").Name);
        }
    }
}
