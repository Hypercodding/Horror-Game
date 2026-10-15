using System.Collections.Generic;
using System.Linq;
using HollowLaws.Net.Loopback;
using HollowLaws.Sim.State;
using Xunit;

namespace HollowLaws.Net.Tests
{
    /// <summary>Player names and looks: validation, sanitising what arrives, and every phone seeing everyone's choice.</summary>
    public class ProfileTests
    {
        private const string Build = "test+n2s1";

        [Theory]
        [InlineData("Sam", NameProblem.None, "Sam")]
        [InlineData("  Ana   María  ", NameProblem.None, "Ana María")]
        [InlineData("O'Neil_9-x", NameProblem.None, "O'Neil_9-x")]
        [InlineData("", NameProblem.Blank, "")]
        [InlineData("   ", NameProblem.Blank, "")]
        [InlineData("--__''", NameProblem.Blank, "--__''")]
        [InlineData("A", NameProblem.TooShort, "A")]
        [InlineData("Seventeen chars!!", NameProblem.BadCharacters, "Seventeen chars!!")]
        [InlineData("Abcdefghijklmnopq", NameProblem.TooLong, "Abcdefghijklmnopq")]
        [InlineData("Ward<b>en", NameProblem.BadCharacters, "Ward<b>en")]
        [InlineData("Мария", NameProblem.BadCharacters, "Мария")]
        [InlineData("sh1thead", NameProblem.NotAllowed, "sh1thead")]
        [InlineData("Big Dick", NameProblem.NotAllowed, "Big Dick")]
        [InlineData("Dickens", NameProblem.None, "Dickens")]
        [InlineData("Hancock", NameProblem.None, "Hancock")]
        [InlineData("Cassidy", NameProblem.None, "Cassidy")]
        public void NamesAreCheckedAsTyped(string raw, NameProblem expected, string clean)
        {
            Assert.Equal(expected, PlayerNames.Check(raw, out var c));
            Assert.Equal(clean, c);
            if (expected != NameProblem.None) Assert.NotEmpty(PlayerNames.Explain(expected));
        }

        [Theory]
        [InlineData("Sam", "Sam")]
        [InlineData("<color=red>Host</color>", "colorredHostcolo")]
        [InlineData("Tab\there\nnew", "Tab here new")]
        [InlineData("‮evil​", "evil")]
        [InlineData("A name that is far too long for a tag", "A name that is f")]
        [InlineData("!!!", "FALLBACK")]
        [InlineData("", "FALLBACK")]
        [InlineData("fuck you", "FALLBACK")]
        public void ReceivedNamesAreSanitised(string raw, string expected)
        {
            Assert.Equal(expected, PlayerNames.Sanitize(raw, "FALLBACK"));
            Assert.Equal(NameProblem.None, PlayerNames.Check(PlayerNames.Sanitize(raw, "Warden"), out _));
        }

        [Fact]
        public void ACleanNameIsReturnedAsIs()
        {
            const string name = "Night Nurse";
            Assert.Same(name, PlayerNames.Sanitize(name, "x"));
        }

        [Fact]
        public void TheDefaultNameIsValid()
        {
            Assert.Equal("Warden 3F9A", PlayerNames.Default("3f9a0c1d"));
            Assert.Equal(NameProblem.None, PlayerNames.Check(PlayerNames.Default(""), out _));
        }

        [Fact]
        public void LooksFromTheWireAreClamped()
        {
            var l = WardenLooks.Sanitize(200, 99);
            Assert.Equal(0, l.Character);
            Assert.Equal(0, l.Tint);
            l = WardenLooks.Sanitize(2, 4);
            Assert.Equal(2, l.Character);
            Assert.Equal(4, l.Tint);
        }

        [Fact]
        public void AiFillInsTakeTheBodiesNobodyChose()
        {
            var bots = new List<TeamLooks.Bot>();
            TeamLooks.AssignBots(new[] { 0 }, 3, bots);
            Assert.Equal(new[] { 1, 2, 0 }, bots.Select(b => b.Character));
            // the names fit the bodies: the ward sister is Mara, the men Eli and Tomas
            Assert.Equal(new[] { "Mara", "Eli", "Tomas" }, bots.Select(b => TeamLooks.BotNames[b.Name]));

            TeamLooks.AssignBots(new[] { 1, 2 }, 2, bots);
            Assert.Equal(0, bots[0].Character);
            Assert.NotEqual(bots[0].Name, bots[1].Name);

            TeamLooks.AssignBots(new int[0], 4, bots);
            Assert.Equal(4, bots.Select(b => b.Name).Distinct().Count());
            Assert.Equal(3, bots.Select(b => b.Character).Distinct().Count());
        }

        private static LoopbackRig Lobby(params (string name, WardenLook look)[] people)
        {
            var rig = new LoopbackRig(NetTestContent.Get(), Build, 3);
            var host = rig.AddPhone(people[0].name, look: people[0].look);
            host.Driver.CreateRoom("eu");
            rig.Run(2f, until: () => host.Driver.Phase == NetPhase.Lobby);
            for (int i = 1; i < people.Length; i++) rig.AddPhone(people[i].name, look: people[i].look).Driver.JoinRoom(host.Session.Room);
            rig.Run(6f, until: () => rig.Phones.All(p => p.Driver.Lobby.Count == people.Length) && host.Driver.AllReady);
            return rig;
        }

        [Fact]
        public void ThreePhonesSeeEachOthersNamesAndLooks()
        {
            var rig = Lobby(("Sam", new WardenLook(0, 0)), ("Ines", new WardenLook(1, 3)), ("Old Joe", new WardenLook(2, 2)));
            foreach (var p in rig.Phones)
            {
                Assert.Equal(3, p.Driver.Lobby.Count);
                var byName = p.Driver.Lobby.ToDictionary(e => e.Name);
                Assert.Equal(new[] { "Ines", "Old Joe", "Sam" }, byName.Keys.OrderBy(k => k));
                Assert.Equal(1, byName["Ines"].Look.Character);
                Assert.Equal(3, byName["Ines"].Look.Tint);
                Assert.Equal(2, byName["Old Joe"].Look.Character);
                Assert.True(byName["Sam"].IsMaster);
            }

            // a guest changes their look in the lobby: everyone sees it
            var ines = rig.Phones[1];
            ines.Driver.SetProfile("Ines R", new WardenLook(2, 1));
            rig.Run(2f);
            foreach (var p in rig.Phones)
            {
                var e = p.Driver.Lobby.Single(x => x.SeatKey == NetCodec.SeatKey("token-Ines"));
                Assert.Equal("Ines R", e.Name);
                Assert.Equal(2, e.Look.Character);
                Assert.Equal(1, e.Look.Tint);
            }

            // pings arrive (the loopback links have latency)
            rig.Run(4f);
            Assert.All(rig.Phones[0].Driver.Lobby, e => Assert.True(e.PingMs >= 0, e.Name + " has no ping"));

            // the match carries them in its seats, to every phone (the host turned AI fill on: one AI in the fourth seat)
            rig.Phones[0].Driver.SetAiFill(true);
            rig.Run(1f);
            Assert.All(rig.Phones, p => Assert.True(p.Driver.AiFill));
            rig.Phones[0].Driver.StartMatch();
            rig.Run(4f, until: () => rig.Phones.All(p => p.Driver.Match != null && p.Driver.LocalPlayerId != null));
            foreach (var p in rig.Phones)
            {
                Assert.Equal(3, p.Driver.Slots.Count);
                var s = p.Driver.Slots.Single(x => x.Name == "Old Joe");
                Assert.Equal(2, s.Look.Character);
                Assert.Equal(2, s.Look.Tint);
                Assert.Equal("Ines R", p.Driver.Slots.Single(x => x.SeatKey == NetCodec.SeatKey("token-Ines")).Name);
                Assert.True(p.Driver.SlotsVersion > 0);
            }
            // AI fill-ins (team of four): one bot, who takes the body with the fewest humans in it
            var m = rig.Phones[1].Driver.Match!;
            Assert.Equal(4, m.Players.Count);
            var bots = new List<TeamLooks.Bot>();
            TeamLooks.AssignBots(rig.Phones[1].Driver.Slots.Select(x => (int)x.Look.Character).ToList(), 1, bots);
            Assert.Equal(1, bots[0].Character);      // humans wear 0, 2, 2: the ward sister is free
        }

        [Fact]
        public void HostileNamesAndLooksAreCleanedOnReceipt()
        {
            var rig = Lobby(("Host", default), ("<b>Bad‮</b>", new WardenLook(9, 77)));
            foreach (var p in rig.Phones)
            {
                var e = p.Driver.Lobby.Single(x => x.SeatKey == NetCodec.SeatKey("token-<b>Bad‮</b>"));
                Assert.Equal("bBadb", e.Name);
                Assert.Equal(0, e.Look.Character);
                Assert.Equal(0, e.Look.Tint);
            }
            // a forged profile with a refused word falls back to "Warden" + the seat key, never the token
            // (sent raw, as a modified client would: the honest client cleans its own name before sending)
            var guest = rig.Phones[1];
            var w = new StateWriter();
            w.Byte((byte)NetMsg.Profile); w.Str("fuckface"); w.Byte(1); w.Byte(1); w.Byte(255);
            guest.Session.Send(NetTarget.Master, NetChannel.Reliable, w.Buffer, 0, w.Length);
            rig.Run(2f);
            var shown = rig.Phones[0].Driver.Lobby.Single(x => !x.IsMaster).Name;
            Assert.StartsWith("Warden ", shown);
            Assert.Equal(NameProblem.None, PlayerNames.Check(shown, out _));
        }

        [Fact]
        public void SeatsWithBadNamesAreCleanedByEveryReader()
        {
            var w = new StateWriter();
            var slots = new List<NetSlot> { new NetSlot { PlayerId = "p2", SeatKey = "k", Name = "\u0000\u0001", Look = new WardenLook(250, 250) } };
            NetCodec.Slots(w, slots);
            var r = new StateReader(new StringPool());
            r.Begin(new System.ArraySegment<byte>(w.Buffer, 0, w.Length));
            var read = new List<NetSlot>();
            Assert.True(NetCodec.ReadSlots(r, read));
            Assert.Equal("Warden 2", read[0].Name);
            Assert.Equal(0, read[0].Look.Character);
            // the same seats again: nothing changed, nothing to rebuild
            r.Begin(new System.ArraySegment<byte>(w.Buffer, 0, w.Length));
            Assert.False(NetCodec.ReadSlots(r, read));
        }
    }
}
