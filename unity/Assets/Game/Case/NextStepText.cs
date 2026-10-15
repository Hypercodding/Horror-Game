using HollowLaws.Game.Presentation;
using HollowLaws.Sim;
using HollowLaws.Sim.Rules;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// The sim's next step (CaseGuide) in plain words: a short line for the ribbon and a fuller one for the task list.
    /// Names are the crew's own (online: who carries what). Built only when the step changes, never per frame.
    /// </summary>
    public static class NextStepText
    {
        public static void Format(Match m, in CaseStep s, string localId, out string shortLine, out string longLine)
        {
            string room = RoomName(m, s.Room);
            string item = ItemName(m, s.Id);
            switch (s.Kind)
            {
                case CaseStepKind.Search:
                    shortLine = $"Search the rooms for notes, photos and tapes, and READ them ({s.A} of {s.B} found).";
                    longLine = shortLine + " Each one points at a Law she obeys. Some lie.";
                    return;
                case CaseStepKind.MarkOrTest:
                    shortLine = "Test a hunch about her Laws, then mark the Law on the case board (top right).";
                    string hint = s.Id != null && m.Content.Laws.TryGetValue(s.Id, out var law) && !string.IsNullOrEmpty(law.TestHint) ? law.TestHint : "";
                    longLine = hint.Length > 0 ? "Test a hunch: " + hint + " Then mark it on the case board." : shortLine;
                    return;
                case CaseStepKind.WaitForHiddenLaw:
                    shortLine = "One of her Laws is still hidden. Keep searching: its sign comes later.";
                    longLine = shortLine + " Mark it on the board once it shows.";
                    return;
                case CaseStepKind.FindLair:
                    shortLine = "Find her lair: the room where she sleeps.";
                    longLine = shortLine + " Search the rooms you have not been to yet (the map shows them dim).";
                    return;
                case CaseStepKind.BringItems:
                    string count = $"({s.A} of {s.B} there)";
                    if (s.Who == null) shortLine = $"Find the {item} and bring it to her lair, the {room} {count}.";
                    else if (s.Who == localId) shortLine = $"You have the {item}: take it to her lair, the {room} {count}.";
                    else shortLine = $"{TeammateView.NameOf(m, s.Who)} has the {item}: get it to her lair, the {room} {count}.";
                    longLine = shortLine + " You pick an item up as you walk past it.";
                    return;
                case CaseStepKind.StartBinding:
                    shortLine = $"Everything is ready. Stand in her lair, the {room}, to begin the binding.";
                    longLine = shortLine + " Two of you bind her faster.";
                    return;
                case CaseStepKind.HoldBinding:
                    shortLine = $"Stay in the {room} while the binding takes ({s.A} of {s.B}).";
                    longLine = shortLine + " She will fight it.";
                    return;
                case CaseStepKind.GetOut:
                    shortLine = $"She is bound. Get out through the {room}!";
                    longLine = shortLine;
                    return;
                case CaseStepKind.Downed:
                    shortLine = "You are down. Stay where you are: a teammate can pull you up.";
                    longLine = shortLine;
                    return;
                case CaseStepKind.Escaped:
                    shortLine = "You got out.";
                    longLine = shortLine;
                    return;
                default:
                    shortLine = longLine = "";
                    return;
            }
        }

        private static string RoomName(Match m, string id) =>
            id != null && m.Map.TryRoom(id, out var r) ? r.Def.Name.ToLowerInvariant() : "lair";

        private static string ItemName(Match m, string id) =>
            id != null && m.Content.Items.TryGetValue(id, out var i) ? i.Name.ToLowerInvariant() : "binding items";
    }
}
