using System.Collections.Generic;
using HollowLaws.Sim.Core;
using Xunit;

namespace HollowLaws.Net.Tests
{
    /// <summary>Research/12 §4 rules 1, 3, 4, 5: region codes, version keys, failure messages, quick-play choices.</summary>
    public class RoomCodeTests
    {
        private static RoomCode Gen(ulong seed, string region = "eu")
        {
            var rng = new Rng(seed);
            return RoomCode.Generate(region, () => rng.NextUInt());
        }

        [Fact]
        public void GeneratedCodesHaveTheRegionAndReadBack()
        {
            for (ulong s = 1; s < 2000; s++)
            {
                var c = Gen(s, s % 2 == 0 ? "eu" : "usw");
                Assert.Matches(@"^(EU|USW)-[0-9A-HJKMNP-TV-Y]{5}$", c.ToString());
                Assert.Equal(RoomCodeError.None, RoomCode.TryParse(c.ToString(), out var back));
                Assert.Equal(c, back);
            }
        }

        [Theory]
        [InlineData("eu-k7q9f")]
        [InlineData("  EU K7Q 9F ")]
        [InlineData("euk7q9f")]
        [InlineData("EU_K7Q9F")]
        [InlineData("https://hollowlaws.game/j/EU-K7Q9F")]
        public void TypedVariantsNormalise(string typedTemplate)
        {
            var code = Gen(42);
            // put the real key into the template's shape
            string typed = typedTemplate.Replace("k7q9f", code.Key.ToLowerInvariant()).Replace("K7Q9F", code.Key)
                                        .Replace("K7Q 9F", code.Key.Substring(0, 3) + " " + code.Key.Substring(3));
            Assert.Equal(RoomCodeError.None, RoomCode.TryParse(typed, out var parsed));
            Assert.Equal(code, parsed);
        }

        [Fact]
        public void LookAlikeLettersAreReadAsTheDigits()
        {
            // find a code with a 0 and a 1 in it, then type them as O and I/L
            for (ulong s = 1; ; s++)
            {
                var c = Gen(s);
                if (!c.Key.Contains("0") && !c.Key.Contains("1")) continue;
                string typed = "eu-" + c.Key.Replace('0', 'o').Replace('1', 'l');
                Assert.Equal(RoomCodeError.None, RoomCode.TryParse(typed, out var parsed));
                Assert.Equal(c, parsed);
                return;
            }
        }

        [Fact]
        public void EverySingleWrongSymbolAndEveryNeighbourSwapIsCaught()
        {
            var c = Gen(7);
            for (int i = 0; i < RoomCode.KeyLength; i++)
                foreach (char alt in RoomCode.Alphabet)
                {
                    if (alt == c.Key[i]) continue;
                    var k = c.Key.ToCharArray();
                    k[i] = alt;
                    Assert.Equal(RoomCodeError.BadChecksum, RoomCode.TryParse("EU-" + new string(k), out _));
                }
            for (int i = 0; i + 1 < RoomCode.KeyLength; i++)
            {
                if (c.Key[i] == c.Key[i + 1]) continue;
                var k = c.Key.ToCharArray();
                (k[i], k[i + 1]) = (k[i + 1], k[i]);
                Assert.Equal(RoomCodeError.BadChecksum, RoomCode.TryParse("EU-" + new string(k), out _));
            }
        }

        [Theory]
        [InlineData("", RoomCodeError.Empty)]
        [InlineData("K7Q9F", RoomCodeError.MissingRegion)]
        [InlineData("XX-K7Q9F", RoomCodeError.UnknownRegion)]
        [InlineData("EU-K7Q", RoomCodeError.BadLength)]
        [InlineData("EU-K7Q9!", RoomCodeError.BadCharacter)]
        public void BadInputSaysWhy(string typed, RoomCodeError expected)
        {
            Assert.Equal(expected, RoomCode.TryParse(typed, out _));
            Assert.False(string.IsNullOrEmpty(RoomCode.Explain(expected)));
        }

        [Fact]
        public void RegionsMapToPhotonTokens()
        {
            Assert.Equal("eu", new RoomCode("EU", "00000").PhotonRegion);
            Assert.Equal("usw", NetRegions.ToPhoton("USW"));
            Assert.Equal("", NetRegions.ToPhoton("XX"));
            Assert.Equal("ASIA", NetRegions.ToPrefix("asia"));
            Assert.Equal("https://hollowlaws.game/j/EU-00000", new RoomCode("EU", "00000").InviteLink);
        }

        [Fact]
        public void EveryFailureHasAMessageAndCreateInsteadWhereItHelps()
        {
            foreach (JoinFailure f in System.Enum.GetValues(typeof(JoinFailure)))
            {
                if (f == JoinFailure.None) continue;
                Assert.False(string.IsNullOrEmpty(JoinFailureText.Title(f)));
                Assert.False(string.IsNullOrEmpty(JoinFailureText.Message(f)));
            }
            foreach (var f in new[] { JoinFailure.NotFound, JoinFailure.Full, JoinFailure.Closed, JoinFailure.WrongVersion, JoinFailure.WrongRegion })
                Assert.True(JoinFailureText.OffersCreateInstead(f));
            Assert.False(JoinFailureText.OffersCreateInstead(JoinFailure.Network));
            Assert.False(JoinFailureText.OffersCreateInstead(JoinFailure.OnlineUnavailable));
            Assert.Contains("US", JoinFailureText.Message(JoinFailure.WrongRegion, "us"));
            Assert.Contains("Photon App ID", JoinFailureText.Message(JoinFailure.OnlineUnavailable));
        }

        [Fact]
        public void BuildKeysDifferAcrossBuilds()
        {
            Assert.NotEqual(NetVersion.BuildKey("0.3.1"), NetVersion.BuildKey("0.3.2"));
            Assert.StartsWith("0.3.1+n", NetVersion.BuildKey("0.3.1"));
            Assert.StartsWith("hl-net", NetVersion.PhotonAppVersion);
        }

        [Fact]
        public void QuickPlayPicksTheBestRegionAndTheFullestRoomOfThisBuild()
        {
            Assert.Equal("eu", QuickPlay.BestRegion(new List<RegionPing> { new RegionPing("us", 120), new RegionPing("eu", 35), new RegionPing("asia", 35) }));
            Assert.Null(QuickPlay.BestRegion(new List<RegionPing>()));
            var rooms = new List<RoomListing>
            {
                new RoomListing { Key = "A", Region = "eu", BuildKey = "b1", QuickPlay = true, Open = true, Players = 1, MaxPlayers = 5 },
                new RoomListing { Key = "B", Region = "eu", BuildKey = "b2", QuickPlay = true, Open = true, Players = 4, MaxPlayers = 5 },   // other build
                new RoomListing { Key = "C", Region = "eu", BuildKey = "b1", QuickPlay = false, Open = true, Players = 3, MaxPlayers = 5 },  // friends room
                new RoomListing { Key = "D", Region = "eu", BuildKey = "b1", QuickPlay = true, Open = true, Players = 3, MaxPlayers = 5 },
                new RoomListing { Key = "E", Region = "eu", BuildKey = "b1", QuickPlay = true, Open = true, Players = 5, MaxPlayers = 5 },   // full
                new RoomListing { Key = "F", Region = "eu", BuildKey = "b1", QuickPlay = true, Open = false, Players = 2, MaxPlayers = 5 },  // closed
                new RoomListing { Key = "G", Region = "us", BuildKey = "b1", QuickPlay = true, Open = true, Players = 4, MaxPlayers = 5 },   // other region
            };
            Assert.Equal(3, QuickPlay.PickRoom(rooms, "b1", "eu"));
            Assert.Equal(-1, QuickPlay.PickRoom(rooms, "b3", "eu"));
            Assert.False(QuickPlay.ShouldStart(4.9f, 2));
            Assert.True(QuickPlay.ShouldStart(5f, 1));
            Assert.True(QuickPlay.ShouldStart(0f, 5));
            Assert.Equal(3, QuickPlay.AiFill(1));
            Assert.Equal(0, QuickPlay.AiFill(5));
        }
    }
}
