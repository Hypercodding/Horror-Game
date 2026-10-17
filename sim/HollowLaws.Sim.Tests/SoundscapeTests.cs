using System.Linq;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.World;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>
    /// Harrow Court's sound (data/audio/harrow_court.yaml, P7): it loads with the content, every floor has a bed in every
    /// state and stage, zones, surfaces and cues resolve, the Low tier is small, and every sound the case plays in the
    /// building or on the office phone has a clip. Presentation data: nothing here is read by a rule.
    /// </summary>
    public class SoundscapeTests
    {
        private static SoundscapeDef Harrow() => Soundscape.ForMap(TestContent.Get(), "map.harrow_court")!;
        private static WorldMap Map() => new WorldMap(TestContent.Get().Maps["map.harrow_court"]);

        [Fact]
        public void LoadsWithTheContent()
        {
            var s = Harrow();
            Assert.NotNull(s);
            Assert.Equal("soundscape.harrow_court", s.Id);
            Assert.Equal("HarrowAudio", s.Clips);
            Assert.NotEmpty(s.Beds);
            Assert.NotNull(s.Phone);
        }

        [Fact]
        public void EveryFloorHasABedInEveryStateAndStage()
        {
            var s = Harrow();
            var map = Map();
            foreach (var floor in map.Rooms.Select(r => r.Floor).Distinct())
            {
                var t = Soundscape.Bed(s, floor, "state.tomorrow", "tomorrow");
                Assert.NotNull(t);
                foreach (var stage in new[] { "today", "deadline" })
                    Assert.NotNull(Soundscape.Bed(s, floor, "state.today", stage));
                Assert.NotSame(t, Soundscape.Bed(s, floor, "state.today", "today"));        // the two states sound different
            }
        }

        [Fact]
        public void TodayHasLifeAndTomorrowHasNone()
        {
            var s = Harrow();
            foreach (var floor in Enumerable.Range(0, 5))
            {
                var tomorrow = Soundscape.Bed(s, floor, "state.tomorrow", "tomorrow")!;
                Assert.DoesNotContain(tomorrow.Layers, l => l.Life);
                Assert.DoesNotContain(tomorrow.Oneshots, o => o.Life);
            }
            foreach (var floor in new[] { 1, 2, 3, 4 })
                Assert.Contains(Soundscape.Bed(s, floor, "state.today", "today")!.Layers, l => l.Life);
        }

        /// <summary>D-24: Today is a dry afternoon (no rain, no wet street, no televisions); the Deadline is the night, with
        /// its own beds (rain still falling, as at 23:52 in Tomorrow) and the TVs through the walls.</summary>
        [Fact]
        public void TheAfternoonIsDryAndTheDeadlineHasItsOwnNight()
        {
            var s = Harrow();
            bool Wet(string clip) => clip.Contains("rain") || clip.Contains("wet") || clip.Contains("tv");
            foreach (var floor in Enumerable.Range(0, 6))
            {
                var today = Soundscape.Bed(s, floor, "state.today", "today")!;
                var night = Soundscape.Bed(s, floor, "state.today", "deadline")!;
                Assert.NotSame(today, night);
                Assert.DoesNotContain(today.Layers, l => Wet(l.Clip));
                Assert.DoesNotContain(today.Oneshots, o => o.Clips.Any(Wet));
                Assert.Contains("deadline", night.Stages);
            }
            foreach (var e in s.Emitters.Where(e => e.Clip.Contains("tv")))
            {
                Assert.False(Soundscape.EmitterPlays(e, "state.today", "today"), e.Id);
                Assert.True(Soundscape.EmitterPlays(e, "state.today", "deadline"), e.Id);
            }
            var fridge = s.Emitters.First(e => e.Id == "emit.2b_fridge");
            Assert.True(Soundscape.EmitterPlays(fridge, "state.today", "today") && Soundscape.EmitterPlays(fridge, "state.today", "deadline"));
            Assert.False(Soundscape.EmitterPlays(fridge, "state.tomorrow", "tomorrow"));
        }

        [Fact]
        public void ZonesAndSurfacesResolveOnTheRealMap()
        {
            var s = Harrow();
            Assert.Equal("zone.boiler", Soundscape.Zone(s, "room.boiler", "state.today")!.Id);
            Assert.Equal("zone.stair_core", Soundscape.Zone(s, "room.2_stair", "state.today")!.Id);
            Assert.Equal("zone.stair_core_tomorrow", Soundscape.Zone(s, "room.2_stair", "state.tomorrow")!.Id);
            Assert.Null(Soundscape.Zone(s, "room.2b_kitchen", "state.today"));
            Assert.Equal("terrazzo", Soundscape.Surface(s, "room.lobby", 1));
            Assert.Equal("terrazzo", Soundscape.Surface(s, "room.2_stair", 3));
            Assert.Equal("lino", Soundscape.Surface(s, "room.2_corridor", 3));
            Assert.Equal("lino", Soundscape.Surface(s, "room.2b_kitchen", 3));
            Assert.Equal("parquet", Soundscape.Surface(s, "room.2b_living", 3));
            Assert.Equal("concrete", Soundscape.Surface(s, "room.laundry", 0));
            Assert.Equal("concrete", Soundscape.Surface(s, "room.roof_walk", 5));
            var map = Map();
            foreach (var r in map.Rooms)
                Assert.Contains(Soundscape.Surface(s, r.Id, r.Floor), s.Surfaces.Steps.Keys);
        }

        [Fact]
        public void PatternsMatchOnlyWhatTheySay()
        {
            Assert.True(Soundscape.Matches("room.*_stair", "room.2_stair"));
            Assert.False(Soundscape.Matches("room.*_stair", "room.r_stair_head"));
            Assert.True(Soundscape.Matches("room.lobby", "room.lobby"));
            Assert.False(Soundscape.Matches("room.lobby", "room.lobby2"));
            Assert.False(Soundscape.Matches("room.*_hall", ""));
        }

        [Fact]
        public void TheLowTierIsSmallAndTiersGrow()
        {
            var s = Harrow();
            var low = Soundscape.Budget(s, 0);
            Assert.True(low.Beds + low.Emitters + low.Oneshots <= 8);
            for (int t = 1; t <= 3; t++)
            {
                var a = Soundscape.Budget(s, t - 1);
                var b = Soundscape.Budget(s, t);
                Assert.True(b.Beds >= a.Beds && b.Emitters >= a.Emitters && b.Oneshots >= a.Oneshots);
            }
            Assert.Same(Soundscape.Budget(s, 3), Soundscape.Budget(s, 9));
        }

        [Fact]
        public void EverySoundTheCasePlaysInTheBuildingAndOnThePhoneHasAClip()
        {
            var c = TestContent.Get();
            var s = Harrow();
            var def = c.Scenarios["scenario.case1_kitchen_2b"];
            foreach (var e in def.Events)
                if (e.Presentation != null && e.Presentation.StartsWith("sound."))
                    Assert.True(Soundscape.Cue(s, e.Presentation) != null, e.Id + " " + e.Presentation);
            foreach (var call in c.StoryTexts["scenario.case1_kitchen_2b"].Calls)
                foreach (var line in call.Lines)
                    if (line.Cue != null && line.Cue.StartsWith("sound."))
                        Assert.True(Soundscape.PhoneCue(s, line.Cue) != null, call.Id + " " + line.Cue);
            foreach (var stage in new[] { "tomorrow", "today", "deadline" })
                Assert.NotNull(Soundscape.Stinger(s, stage));
        }

        [Fact]
        public void EverySpeakerOnThePhoneHasALineSound()
        {
            var c = TestContent.Get();
            var s = Harrow();
            Assert.NotEmpty(Soundscape.PhoneVoice(s, "Your sister"));
            Assert.NotEmpty(Soundscape.PhoneVoice(s, "Somebody new"));                  // the default
            foreach (var call in c.StoryTexts["scenario.case1_kitchen_2b"].Calls)
                foreach (var line in call.Lines)
                    if (!string.IsNullOrEmpty(line.Who)) Assert.NotEmpty(Soundscape.PhoneVoice(s, line.Who));
        }

        [Fact]
        public void EmittersSitInTheirRooms()
        {
            var s = Harrow();
            var map = Map();
            foreach (var e in s.Emitters)
            {
                Assert.True(map.TryRoom(e.Room, out var r), e.Id);
                if (e.Pos.Count == 2) Assert.True(r.Contains(new Core.Vec2(e.Pos[0], e.Pos[1], r.Floor)), e.Id);
            }
        }
    }
}
