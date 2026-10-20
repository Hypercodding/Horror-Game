using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>
    /// The stuck nudge (StoryMatch.Hints): two minutes of play (ticks) with no progress and the porter points a Warden at
    /// the most urgent lead, gently first, then directly; in person when he is near, by the lobby phone when he is at his
    /// desk and you are not; never for bots, never during a wait, and per Warden.
    /// </summary>
    public class StuckHintTests
    {
        private static int After => SimTime.Seconds(StoryFixture.Scenario.Leads.Def!.Stuck.AfterS);

        private static SimEvent[] Hints(StoryMatch m, string? who = null) =>
            m.Events.Where(e => e.Kind == "hint" && (who == null || e.Actor == who)).ToArray();

        private static void Stand(StoryMatch m, string id, string room, int ticks)
        {
            var at = StoryFixture.Center(m, room);
            var p = m.PlayerById(id)!;
            p.Pos = p.PrevPos = at;
            for (int i = 0; i < ticks && !m.Finished; i++)
            {
                foreach (var q in m.Players) if (!q.IsBot) m.SetInput(q.Id, new PlayerInput { Pos = q.Pos });
                m.Step();
            }
        }

        [Fact]
        public void AStillWardenIsNudgedGentlyThenDirectly()
        {
            var m = StoryFixture.Living(bots: 0, humans: 1);
            // the lobby: the porter is at his desk from 15:45 (on his round before that, out of earshot: the nudge waits)
            Stand(m, "p1", "room.lobby", After * 3);
            var hints = Hints(m, "p1");
            string all = string.Join("; ", hints.Select(e => e.Tick + " " + e.Detail));
            Assert.True(hints.Length >= 2, all);
            Assert.True(hints[0].Tick >= After);
            Assert.EndsWith(" 1 near", hints[0].Detail);
            Assert.True(hints[1].Detail!.EndsWith(" 2 near"), all);
            Assert.True(hints[1].Tick - hints[0].Tick >= SimTime.Seconds(m.Leads.Def!.Stuck.AgainS));
            // it points at the lead the NEXT line would, among those with nudges
            string lead = hints[0].Detail!.Split(' ')[0];
            Assert.NotNull(m.Leads.Leads.Single(l => l.Id == lead).Hints.FirstOrDefault());
        }

        [Fact]
        public void UpstairsTheLobbyPhoneCarriesIt()
        {
            var m = StoryFixture.Living(bots: 0, humans: 1);
            StoryFixture.RunUntil(m, "15:46");                                      // the porter back at his desk
            Stand(m, "p1", "room.2_corridor", After + 40);
            var h = Hints(m, "p1");
            Assert.NotEmpty(h);
            Assert.EndsWith(" phone", h.Last().Detail);
        }

        [Fact]
        public void NoNudgeWhileThePorterIsOnHisRoundsAndOutOfEarshot()
        {
            var m = StoryFixture.Living(bots: 0, humans: 1);
            // 15:10-15:45 he walks the floors; stand in the cages, far from his route, until just before he is back
            var at = StoryFixture.Center(m, "room.storage_cages");
            StoryFixture.HoldAt(m, "p1", at, "15:44");
            Assert.True(m.Tick > After);
            Assert.Empty(Hints(m));
        }

        [Fact]
        public void BotsAreNeverNudged()
        {
            var m = StoryFixture.Living(bots: 2);
            StoryFixture.RunUntil(m, "18:00");
            Assert.Empty(Hints(m));
        }

        [Fact]
        public void ProgressStartsANewSpell()
        {
            var m = StoryFixture.Living(bots: 0, humans: 1);
            StoryFixture.RunUntil(m, "15:46");
            Assert.True(m.Wait("p1", "+10"));                                       // a wait is progress: the spell restarts after it
            m.Step();
            int waited = m.Events.Last(e => e.Kind == "wait_end").Tick;
            Stand(m, "p1", "room.lobby", After + 20);
            var h = Hints(m, "p1");
            Assert.NotEmpty(h);
            Assert.True(h[0].Tick - waited >= After, $"{h[0].Tick - waited} ticks after the wait");
            Assert.EndsWith(" 1 near", h[0].Detail);                                 // gentle again
        }

        [Fact]
        public void EachWardenHasTheirOwnSpell()
        {
            var m = StoryFixture.Living(bots: 0, humans: 2);
            var p1 = m.PlayerById("p1")!;
            var p2 = m.PlayerById("p2")!;
            p1.Pos = p1.PrevPos = StoryFixture.Center(m, "room.lobby");
            StoryFixture.RunUntil(m, "15:20");
            // p2 talks to Mr Hurst at 15:20: their own progress, not p1's
            var hurst = m.Person("person.leonard_hurst");
            p2.Pos = p2.PrevPos = new Vec2(hurst.Pos.X + 1f, hurst.Pos.Y, hurst.Pos.Floor);
            m.SetInput("p2", new PlayerInput { Pos = p2.Pos });
            m.Step();
            Assert.True(m.Talk("p2", "person.leonard_hurst", "when"), m.LastRefusal);
            int talked = m.Tick;
            Stand(m, "p1", "room.lobby", m.Scenario.TickAt("15:50") - m.Tick);
            var h1 = Hints(m, "p1");
            var h2 = Hints(m, "p2");
            Assert.NotEmpty(h1);
            Assert.All(h2, e => Assert.True(e.Tick - talked >= After));
            Assert.True(h2.Length == 0 || h2[0].Tick > h1[0].Tick);
        }

        [Fact]
        public void NudgesAreDeterministicAndSurviveASnapshot()
        {
            var a = StoryFixture.Living(bots: 1, humans: 1);
            Stand(a, "p1", "room.lobby", a.Scenario.TickAt("15:40"));
            var b = StorySnapshot.Create(StoryFixture.Content, StorySnapshot.Take(a));
            int until = a.Scenario.TickAt("16:40");
            while (a.Tick < until) { a.SetInput("p1", new PlayerInput { Pos = a.PlayerById("p1")!.Pos }); a.Step(); }
            while (b.Tick < until) { b.SetInput("p1", new PlayerInput { Pos = b.PlayerById("p1")!.Pos }); b.Step(); }
            string H(StoryMatch m, int from) => string.Join(",", m.Events.Where(e => e.Kind == "hint" && e.Tick >= from).Select(e => e.Tick + " " + e.Detail));
            int t0 = a.Scenario.TickAt("15:40");
            Assert.NotEqual("", H(a, t0));
            Assert.Equal(H(a, t0), H(b, t0));
            Assert.Equal(a.Fingerprint().Length, b.Fingerprint().Length);
        }
    }
}
