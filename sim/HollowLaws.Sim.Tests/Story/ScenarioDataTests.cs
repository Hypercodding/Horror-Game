using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>The case-1 data (data/scenarios/case1_kitchen_2b.yaml) loads, checks clean, and its clock is whole ticks.</summary>
    public class ScenarioDataTests
    {
        private static CaseDef Def => StoryFixture.Content.Scenarios[StoryFixture.CaseId];

        [Fact]
        public void Case1Loads()
        {
            var s = StoryFixture.Scenario;
            Assert.Equal("The Kitchen at 2B", s.Def.Name);
            Assert.Equal("person.irene_vale", s.Def.Victim);
            Assert.Equal(7, s.Def.People.Count);
            Assert.Equal(6, s.Def.Interventions.Count);
            Assert.True(s.Def.Clues.Count >= 10);
            Assert.Contains(s.Def.Events, e => e.Id == "event.milk_poisoned" && e.At == "22:46" && e.Actor == "person.dennis_harker");
            Assert.Contains(s.Def.Events, e => e.Id == "event.martin_arrives" && e.At == "23:31");
        }

        [Fact]
        public void Case1ChecksCleanOnTheFixture() =>
            Assert.Empty(ScenarioLoader.Check(StoryFixture.Content, Def, StoryFixture.MapId));

        /// <summary>The contract with P2: every room the case names exists in Harrow Court (once the map is in data/).</summary>
        [Fact]
        public void Case1RoomsAllExistInHarrowCourt()
        {
            if (!StoryFixture.Content.Maps.ContainsKey("map.harrow_court")) return;
            Assert.Empty(ScenarioLoader.Check(StoryFixture.Content, Def, "map.harrow_court"));
        }

        [Fact]
        public void TheClockTurnsStoryTimeIntoWholeTicks()
        {
            var s = StoryFixture.Scenario;
            Assert.Equal(130 * 100, s.TodayTicks);                       // 21:00 -> 23:10 at 100 ticks a minute
            Assert.Equal(130 * 100 + 30 * 240, s.LivingTicks);           // then 23:10 -> 23:40 at 240
            Assert.Equal(11000, s.TickAt("22:50"));
            Assert.Equal(13000 + 5 * 240, s.TickAt("23:15"));
            Assert.Equal(StoryTime.Parse("23:15"), s.MinuteAt(s.TickAt("23:15")));
            Assert.Equal(StoryTime.Parse("23:14"), s.MinuteAt(s.TickAt("23:15") - 1));
            Assert.Equal(Stage.Today, s.StageAt(s.TodayTicks - 1));
            Assert.Equal(Stage.Deadline, s.StageAt(s.TodayTicks));
            Assert.Equal(660 * 20, s.TomorrowTicks);
        }

        [Fact]
        public void StoryTimeParsesFormatsAndRefusesNonsense()
        {
            Assert.Equal(22 * 60 + 50, StoryTime.Parse("22:50"));
            Assert.Equal("09:05", StoryTime.Format(9 * 60 + 5));
            Assert.Throws<FormatException>(() => StoryTime.Parse("24:00"));
            Assert.Throws<FormatException>(() => StoryTime.Parse("9:05"));
            Assert.Throws<FormatException>(() => StoryTime.Parse("22:61"));
        }

        /// <summary>research/31 risks: a fair case reaches every truth through at least two clues.</summary>
        [Fact]
        public void EveryTruthIsReachableByTwoClues()
        {
            foreach (var t in Def.Truths)
                Assert.True(Def.Clues.Count(c => c.Reveals.Contains(t.Id)) >= 2, t.Id);
        }

        [Fact]
        public void OutcomesEndWithTheFallbackAndHaveABest()
        {
            var last = Def.Outcomes.Last();
            Assert.Empty(last.Requires);
            Assert.Empty(last.BlockedBy);
            Assert.Contains(Def.Outcomes, o => o.Best);
            Assert.All(Def.Outcomes, o => { Assert.NotEmpty(o.Photo); Assert.NotEmpty(o.Voicemail); Assert.NotEmpty(o.Headline); });
        }

        /// <summary>Every intervention can be learned in Tomorrow: the clues it needs exist in the case.</summary>
        [Fact]
        public void EveryInterventionIsKnowableFromTomorrow()
        {
            var clues = new HashSet<string>(Def.Clues.Select(c => c.Id));
            foreach (var iv in Def.Interventions)
                Assert.All(iv.NeedsCluesAny, c => Assert.Contains(c, clues));
        }

        private static CaseDef Mutated(Func<string, string> edit)
        {
            var text = File.ReadAllText(Path.Combine(ContentLoader.FindDataDir(), "scenarios", "case1_kitchen_2b.yaml"));
            var c = ContentLoader.LoadFromTexts(new[] { new KeyValuePair<string, string>("scenarios/x.yaml", edit(text)) });
            return c.Scenarios.Values.Single();
        }

        [Fact]
        public void TheLoaderRefusesARoomTheMapDoesNotHave()
        {
            var bad = Mutated(t => t.Replace("id: clue.crate_tag\n    room: room.laundry", "id: clue.crate_tag\n    room: room.nowhere"));
            Assert.Contains(ScenarioLoader.Check(StoryFixture.Content, bad, StoryFixture.MapId), e => e.Contains("room.nowhere"));
        }

        [Fact]
        public void TheLoaderRefusesOverlappingSchedules()
        {
            var bad = Mutated(t => t.Replace("{from: \"21:40\", to: \"22:10\", room: room.lobby}", "{from: \"21:30\", to: \"22:10\", room: room.lobby}"));
            Assert.Contains(ScenarioLoader.Check(StoryFixture.Content, bad, StoryFixture.MapId), e => e.Contains("person.irene_vale") && e.Contains("overlapping"));
        }

        [Fact]
        public void TheLoaderRefusesAnUnknownPersonAndAnUnknownClue()
        {
            var bad = Mutated(t => t.Replace("witness: person.dorothy_rook", "witness: person.nobody")
                                    .Replace("needs_clues_any: [clue.cctv_tape, clue.knife, clue.coroner_tag]", "needs_clues_any: [clue.nothing]"));
            var errors = ScenarioLoader.Check(StoryFixture.Content, bad, StoryFixture.MapId);
            Assert.Contains(errors, e => e.Contains("person.nobody"));
            Assert.Contains(errors, e => e.Contains("clue.nothing"));
        }

        [Fact]
        public void LoadThrowsOnAnUnknownCaseOrMap()
        {
            Assert.Throws<KeyNotFoundException>(() => ScenarioLoader.Load(StoryFixture.Content, "scenario.nope", StoryFixture.MapId));
            Assert.Throws<InvalidOperationException>(() => ScenarioLoader.Load(StoryFixture.Content, StoryFixture.CaseId, "map.nope"));
        }
    }
}
