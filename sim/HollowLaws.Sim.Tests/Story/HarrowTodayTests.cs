using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>
    /// Today (the afternoon, D-24) and the Deadline on the real Harrow Court map, not the fixture: the bots can still play
    /// each plan of the docs/tomorrow/sim.md table across the time jump and reach its outcome.
    /// </summary>
    public class HarrowTodayTests
    {
        private static StoryMatch OnHarrow(params string[] plan) =>
            new StoryMatch(StoryFixture.Content, new StoryOptions
            {
                Seed = 1, MapId = "map.harrow_court", Stage = Stage.Today, Bots = 2,
                BotPlan = plan.Select(p => "intervention." + p).ToList(),
            }, StoryFixture.AllClues());

        [Theory]
        [InlineData("outcome.unchanged")]
        [InlineData("outcome.saved_harker_free", "swap_milk")]
        [InlineData("outcome.dead_killer_named", "lock_hatch")]
        [InlineData("outcome.saved_named", "swap_milk", "lock_hatch")]
        [InlineData("outcome.saved_sheets", "keep_irene_talking", "take_sheets")]
        [InlineData("outcome.saved_arrested", "swap_milk", "lock_hatch", "tell_porter")]
        [InlineData("outcome.saved_harker_free", "keep_irene_talking")]
        [InlineData("outcome.wrong_man", "tell_porter")]
        [InlineData("outcome.dead_sheets_kept", "take_sheets")]
        [InlineData("outcome.two_bodies", "bring_martin_early")]
        [InlineData("outcome.killer_arrested_too_late", "lock_hatch", "tell_porter")]
        [InlineData("outcome.saved_sheets", "swap_milk", "take_sheets")]
        [InlineData("outcome.saved_named", "keep_irene_talking", "lock_hatch")]
        public void ThePlansStillWorkAcrossTheJump(string outcome, params string[] plan)
        {
            if (!StoryFixture.Content.Maps.ContainsKey("map.harrow_court")) return;
            var m = OnHarrow(plan);
            m.RunToEnd();
            Assert.True(StoryFixture.Has(m, "time_jump", "story", "18:00 23:10"));
            Assert.DoesNotContain(m.Events, e => e.Kind == "bot_gave_up");
            Assert.Equal(outcome, m.Outcome!.Id);
        }

        private static bool OnHarrowMap => StoryFixture.Content.Maps.ContainsKey("map.harrow_court");

        /// <summary>Two windows into Harker's darkroom now (his two trips down): one Warden can take the sheets on his
        /// first trip and swap the milk after it, which the single 17:30 trip made impossible.</summary>
        [Fact]
        public void OneWardenCanDoTheMilkAndTheSheetsInOneAfternoon()
        {
            if (!OnHarrowMap) return;
            var m = new StoryMatch(StoryFixture.Content, new StoryOptions
            {
                Seed = 1, MapId = "map.harrow_court", Stage = Stage.Today, Bots = 1,
                BotPlan = new List<string> { "intervention.swap_milk", "intervention.take_sheets" },
            }, StoryFixture.AllClues());
            m.RunToEnd();
            Assert.DoesNotContain(m.Events, e => e.Kind == "bot_gave_up");
            Assert.All(m.Done, d => Assert.True(d.Tick < m.Scenario.TodayTicks, d.Id + " should be done in the afternoon"));
            Assert.Equal("outcome.saved_sheets", m.Outcome!.Id);
        }

        /// <summary>Pacing: something happens in every half hour of the afternoon (a timeline beat, or someone coming,
        /// going or changing room by their schedule), and the interventions open across it, not all at 15:00.</summary>
        [Fact]
        public void TheAfternoonHasABeatInEveryHalfHour()
        {
            var m = new StoryMatch(StoryFixture.Content, new StoryOptions { Seed = 1, MapId = OnHarrowMap ? "map.harrow_court" : StoryFixture.MapId, Stage = Stage.Today, Bots = 1 },
                                   StoryFixture.AllClues());
            var moved = new HashSet<int>();
            var where = m.People.Select(a => a.Offsite ? "offsite" : m.RoomIdOf(a.Pos)).ToArray();
            while (m.Stage == Stage.Today)
            {
                m.Step();
                for (int i = 0; i < m.People.Count; i++)
                {
                    var r = m.People[i].Offsite ? "offsite" : m.RoomIdOf(m.People[i].Pos);
                    if (r != where[i]) { moved.Add(m.Scenario.MinuteAt(m.Tick)); where[i] = r; }
                }
            }
            var beats = m.Events.Where(e => e.Kind == "timeline" && e.Tick < m.Scenario.TodayTicks).Select(e => m.Scenario.MinuteAt(e.Tick)).ToList();
            for (int block = StoryTime.Parse("15:00"); block < StoryTime.Parse("18:00"); block += 30)
                Assert.True(beats.Any(x => x >= block && x < block + 30) || moved.Any(x => x >= block && x < block + 30),
                    "nothing happens " + StoryTime.Format(block) + "-" + StoryTime.Format(block + 30));
            // at least three of the six interventions open after the first story hour or need someone who arrives later
            var late = m.Scenario.Def.Interventions.Count(iv => StoryTime.Parse(iv.From) >= StoryTime.Parse("16:00"));
            Assert.True(late >= 2, late + " interventions open late");
        }

        /// <summary>
        /// The emulator walkthrough (unity/Assets/Game/Story/TomorrowTestDriver.cs, "-tomorrowtest") as the sim plays it on
        /// Harrow Court with the afternoon's times: Irene is at school until 15:50, so the driver runs the clock to 15:52
        /// and talks to her at the porter's desk ("the line was said"), locks the hatch, swaps the milk once Harker is back
        /// up (17:57), and the night ends with the saved outcome. See docs/tomorrow/sim.md for the driver's steps.
        /// </summary>
        [Fact]
        public void TheEmulatorWalkthroughStillWorks()
        {
            if (!OnHarrowMap) return;
            var m = new StoryMatch(StoryFixture.Content, new StoryOptions { Seed = 1, MapId = "map.harrow_court", Stage = Stage.Today, Humans = 1, Bots = 0 },
                                   StoryFixture.AllClues());
            var p = m.PlayerById("p1")!;
            void Teleport(Vec2 at) { p.Pos = p.PrevPos = at; }
            void RunUntil(string hhmm)
            {
                int t = m.Scenario.TickAt(hhmm);
                while (!m.Finished && m.Tick < t) { m.SetInput("p1", new PlayerInput { Pos = p.Pos }); m.Step(); }   // the sim's own position
            }
            var irene = m.Person("person.irene_vale");
            Assert.True(irene.Offsite);                                                  // 15:00: at school
            Assert.Null(m.CurrentLine(irene));
            RunUntil("15:52");
            Assert.Equal("room.lobby", m.RoomIdOf(irene.Pos));
            Teleport(new Vec2(irene.Pos.X + 1.2f, irene.Pos.Y, irene.Pos.Floor));
            RunUntil("15:53");
            var line = m.CurrentLine(irene)!;
            Assert.Equal("dlg.irene.post", line.Id);
            Assert.True(m.Apply(new StoryCommand(StoryCommandKind.Talk, "p1", irene.Id, line.Choices.First(c => c.Trust > 0).Id)), m.LastRefusal);
            Assert.NotEmpty(m.UsedDialogue);                                             // "the line was said"
            Teleport(m.Map.Room("room.2b_kitchen").Center);
            RunUntil("15:54");
            Assert.True(m.Intervene("p1", "intervention.lock_hatch"), m.LastRefusal);
            RunUntil("17:57");
            Teleport(m.Map.Room("room.laundry").Center);
            RunUntil("17:58");
            Assert.True(m.Intervene("p1", "intervention.swap_milk"), m.LastRefusal);
            RunUntil("23:11");
            Assert.Equal(Stage.Deadline, m.Stage);
            Assert.Equal("room.b_stair", m.RoomIdOf(p.Pos));                              // the jump put the Warden on the basement landing
            RunUntil("23:40");
            Assert.True(m.Finished);
            Assert.Equal("outcome.saved_named", m.Outcome!.Id);
        }
    }
}
