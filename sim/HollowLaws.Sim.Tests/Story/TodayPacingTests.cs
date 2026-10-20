using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>
    /// Keeping the player busy in Today (owner, 2026-10-20: "how will we keep the user active?"): something heard or seen
    /// in the building every few minutes of play, a sound of the timeline or a person going somewhere. Today runs
    /// 3.6 s a story minute, so 12 story minutes is about 43 seconds.
    /// </summary>
    public class TodayPacingTests
    {
        public const int MaxQuietMinutes = 12;

        [Fact]
        public void TheAfternoonIsNeverQuietForLong()
        {
            var m = StoryFixture.Living(bots: 0, humans: 1);
            var beats = new List<int> { m.Scenario.TodayFrom };
            var where = m.People.Select(a => a.Offsite ? "offsite" : m.RoomIdOf(a.Pos)).ToArray();
            while (m.Stage == Stage.Today)
            {
                int mark = m.Events.Count;
                m.Step();
                for (int i = mark; i < m.Events.Count; i++)
                    if (m.Events[i].Kind == "timeline" && (m.Events[i].Detail ?? "").StartsWith("sound.")) beats.Add(m.Minute);
                for (int i = 0; i < m.People.Count; i++)
                {
                    var r = m.People[i].Offsite ? "offsite" : m.RoomIdOf(m.People[i].Pos);
                    if (r != where[i]) { where[i] = r; beats.Add(m.Minute); }
                }
            }
            beats.RemoveAll(b => b > m.Scenario.TodayTo);                     // the jump's tick is the Deadline's
            beats.Add(m.Scenario.TodayTo);
            beats.Sort();
            for (int i = 1; i < beats.Count; i++)
                Assert.True(beats[i] - beats[i - 1] <= MaxQuietMinutes,
                    $"nothing happens from {StoryTime.Format(beats[i - 1])} to {StoryTime.Format(beats[i])}");
        }

        /// <summary>Every sound the timeline plays in Today has its caption in the case's cues.</summary>
        [Fact]
        public void EveryAfternoonSoundHasACaption()
        {
            var def = StoryFixture.Scenario.Def;
            foreach (var e in def.Events.Where(e => e.Presentation != null && e.Presentation.StartsWith("sound.")))
                Assert.NotNull(def.Cue(e.Presentation));
        }
    }
}
