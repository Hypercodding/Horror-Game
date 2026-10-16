using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>Tomorrow: the scene, its clues and echoes, "understood too much", and the Echo bound by the honest-monster rules.</summary>
    public class TomorrowTests
    {
        [Fact]
        public void BotsReadEveryClueAndLeaveTogether()
        {
            var m = StoryFixture.Tomorrow();
            foreach (var p in m.Tomorrow!.Players) p.Invulnerable = true;     // the reading, not the Echo (EchoTests has that)
            m.RunToEnd();
            Assert.True(StoryFixture.Has(m, "stage_end", "tomorrow", "left"));
            Assert.Equal(m.Scenario.Def.Clues.Count, m.Progress.Clues.Count);
            Assert.Equal(CaseStage.TomorrowDone, m.Progress.Stage);
            Assert.Null(m.Outcome);
        }

        [Fact]
        public void ThreeKeyCluesWakeTheEchoAndBuzzTheStreetDoor()
        {
            var m = StoryFixture.Tomorrow();
            while (!m.Understood && !m.Finished) m.Step();
            Assert.True(m.Understood);
            Assert.Equal(3, m.KeyCluesFound);
            Assert.NotEqual(EntityState.Dormant, m.Tomorrow!.Entity.State);
            Assert.True(StoryFixture.Has(m, "understood_too_much", "director"));
        }

        [Fact]
        public void BotsCanLeaveOnceTheyUnderstoodTooMuch()
        {
            var m = StoryFixture.Tomorrow(leaveWhenUnderstood: true);
            m.RunToEnd();
            Assert.True(m.Understood);
            Assert.True(StoryFixture.Has(m, "stage_end", "tomorrow", "left"));
            Assert.True(m.Progress.Clues.Count < m.Scenario.Def.Clues.Count);
        }

        [Fact]
        public void ACluesIsReadInItsRoomAndOnlyOnce()
        {
            var m = StoryFixture.Tomorrow(bots: 0, humans: 1);
            Assert.False(m.Apply(new StoryCommand(StoryCommandKind.InspectClue, "p1", "clue.knife")));   // the knife is upstairs
            Assert.True(m.Apply(new StoryCommand(StoryCommandKind.InspectClue, "p1", "clue.cctv_tape")));  // the tape is in the lobby
            Assert.False(m.InspectClue("p1", "clue.cctv_tape"));
            Assert.Contains("clue.cctv_tape", m.Progress.Clues);
        }

        [Fact]
        public void TheVictimsEchoesReplayOnTime()
        {
            var m = StoryFixture.Tomorrow(bots: 0, humans: 1);
            m.Run(SimTime.Seconds(m.Scenario.Def.Stages.Tomorrow.Echoes.Max(e => e.AtS) + 1));
            var echoes = m.Events.Where(e => e.Kind == "echo").ToList();
            // every echo due before the scene ended (an idle Warden may be taken before the late ones), and the first 200 s
            var due = m.Scenario.Def.Stages.Tomorrow.Echoes.Select(e => SimTime.Seconds(e.AtS)).Where(t => t < m.Tick).ToList();
            Assert.Equal(due, echoes.Select(e => e.Tick));
            Assert.True(due.Count(t => t <= SimTime.Seconds(200)) == m.Scenario.Def.Stages.Tomorrow.Echoes.Count(e => e.AtS <= 200));
            Assert.Equal("echo.chair_scrape", echoes[0].Detail);
        }

        [Fact]
        public void LeavingNeedsEveryoneStandingAtTheExit()
        {
            var m = StoryFixture.Tomorrow(bots: 0, humans: 2);
            m.Tomorrow!.Players[1].Pos = StoryFixture.Center(m, "room.2b_kitchen");     // p2 is still upstairs
            Assert.False(m.LeaveScene("p1"));
            m.Tomorrow.Players[1].Pos = StoryFixture.Center(m, "room.lobby");
            Assert.True(m.Apply(new StoryCommand(StoryCommandKind.LeaveScene, "p1")));
            Assert.True(m.Finished);
        }

        [Fact]
        public void TheSceneEndsWhenTimeRunsOut()
        {
            var m = StoryFixture.Tomorrow(bots: 0, humans: 1);
            m.RunToEnd();
            Assert.True(m.Tick <= m.Scenario.TomorrowTicks);
            Assert.True(StoryFixture.Has(m, "stage_end", "tomorrow"));
            Assert.Equal(CaseStage.TomorrowDone, m.Progress.Stage);
        }

        [Fact]
        public void HollowLawsCommandsWorkInTheSceneOnly()
        {
            var t = StoryFixture.Tomorrow(bots: 0, humans: 1);
            Assert.True(t.Apply(new MatchCommand(CommandKind.Background, "p1")));
            Assert.True(t.Tomorrow!.PlayerById("p1")!.Away);
            var today = StoryFixture.Living(bots: 0, humans: 1);
            Assert.Null(today.Tomorrow);                                           // Today has no monster
            Assert.False(today.Apply(new MatchCommand(CommandKind.Background, "p1")));
        }

        /// <summary>
        /// CLAUDE.md rule 4 in the story mode: a person wanders the scene while bots read clues and the story wakes the
        /// Echo; every hit comes at least 0.6 s after its windup and the Echo never moves faster than it can walk.
        /// </summary>
        [Theory]
        [InlineData(1UL)]
        [InlineData(2UL)]
        [InlineData(3UL)]
        public void TheEchoStaysHonest(ulong seed)
        {
            var m = StoryFixture.Tomorrow(bots: 1, humans: 1, seed: seed);
            var e = m.Tomorrow!.Entity;
            var prev = e.Pos;
            float maxStep = 0f;
            while (!m.Finished)
            {
                var p = m.Tomorrow.PlayerById("p1")!;
                float t = m.Tick * SimTime.Dt;
                var target = new Vec2(13f + 8f * (float)System.Math.Sin(t * 0.1), 7.5f, p.Pos.Floor);
                var step = target - p.Pos;
                var next = step.Length > 0.07f ? p.Pos + step.Normalized() * 0.07f : target;
                m.SetInput("p1", new PlayerInput { Pos = next, Facing = 0f, VoiceLevel = (m.Tick / 60) % 4 == 0 ? 0.7f : 0f });
                m.Step();
                if (e.Pos.Floor == prev.Floor) maxStep = System.Math.Max(maxStep, Vec2.Distance(prev, e.Pos));
                prev = e.Pos;
            }
            var ev = m.Tomorrow.Events;
            var windups = ev.Where(x => x.Kind == "attack_windup").ToList();
            foreach (var hit in ev.Where(x => x.Kind == "attack_hit"))
            {
                var w = windups.LastOrDefault(x => x.Tick <= hit.Tick);
                Assert.NotNull(w);
                Assert.True(hit.Tick - w!.Tick >= SimTime.Seconds(0.6f), $"hit {hit.Tick - w.Tick} ticks after its windup");
            }
            Assert.True(maxStep <= 4.5f * SimTime.Dt, $"the Echo moved {maxStep:0.00} m in one tick");
            Assert.True(m.Understood);                                              // the story did wake it
        }
    }
}
