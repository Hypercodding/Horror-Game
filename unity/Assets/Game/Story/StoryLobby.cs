using System.Collections.Generic;
using HollowLaws.Game.Sim;
using HollowLaws.Net;
using HollowLaws.Sim.Story;

namespace HollowLaws.Game.Story
{
    /// <summary>
    /// The lobby's mode choices for the host (research/31 §9: "the host picks the mode; the room card shows it"): Hollow
    /// Laws, then each unlocked case of Tomorrow's Files at its two stages, the one the host's save says comes next first.
    /// The case save the room plays from is the host's (StorySaves).
    /// </summary>
    public static class StoryLobby
    {
        /// <summary>Every mode the host can pick now, in the switch's order.</summary>
        public static List<RoomMode> Choices()
        {
            var list = new List<RoomMode> { default };
            var content = SimContent.Load();
            var cases = CaseFiles.InOrder(content.Scenarios.Values);
            foreach (var c in cases)
            {
                if (!CaseFiles.Unlocked(c, cases, StorySaves.Load)) continue;
                var save = StorySaves.Load(c.Id);
                bool todayFirst = save != null && save.Stage >= CaseStage.TomorrowDone;
                list.Add(RoomMode.Story(c.Id, c.CaseNumber, todayFirst ? Stage.Today : Stage.Tomorrow));
                list.Add(RoomMode.Story(c.Id, c.CaseNumber, todayFirst ? Stage.Tomorrow : Stage.Today));
            }
            return list;
        }

        /// <summary>The choice after this one (wrapping round to Hollow Laws).</summary>
        public static RoomMode Next(RoomMode current)
        {
            var list = Choices();
            for (int i = 0; i < list.Count; i++)
                if (list[i].SameAs(current)) return list[(i + 1) % list.Count];
            return list.Count > 1 ? list[1] : default;
        }
    }
}
