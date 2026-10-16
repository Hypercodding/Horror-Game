using System.Collections.Generic;

namespace HollowLaws.Sim.Story
{
    /// <summary>What a case's file in the TOMORROW'S FILES drawer says about it (research/31 §4.5, §8).</summary>
    public enum FileStatus : byte { Unopened = 0, TomorrowDone = 1, TodayDone = 2, Outcome = 3 }

    /// <summary>What the player can do with a case's file.</summary>
    public enum FileAction : byte
    {
        /// <summary>Open the file for the first time: into Tomorrow.</summary>
        Begin = 0,
        /// <summary>Tomorrow is done: into Today (21:00).</summary>
        Continue = 1,
        /// <summary>The save point between Today and the Deadline: resume at 23:10 (solo; needs the saved session).</summary>
        ContinueDeadline = 2,
        /// <summary>Live Today again (a new run, the clues kept) to try other interventions.</summary>
        ReplayFromToday = 3,
        /// <summary>Go back into tomorrow's scene (clues already read stay read).</summary>
        ReplayTomorrow = 4,
    }

    /// <summary>Where a session starts for a file action.</summary>
    public struct SessionStart
    {
        public Stage Stage;
        /// <summary>Restore the progress's saved session (the Deadline save point) instead of starting fresh.</summary>
        public bool Resume;
    }

    /// <summary>
    /// The mode shell's rules for the drawer (research/31 §4.5): the status of a case's file, the actions it offers, which
    /// session each action starts, and which cases are unlocked. Pure functions of the case saves, so the drawer, the
    /// lobby and the tests agree.
    /// </summary>
    public static class CaseFiles
    {
        public static FileStatus Status(CaseProgress? p)
        {
            if (p == null) return FileStatus.Unopened;
            switch (p.Stage)
            {
                case CaseStage.TomorrowDone: return FileStatus.TomorrowDone;
                case CaseStage.TodayDone: return FileStatus.TodayDone;
                case CaseStage.Finished: return FileStatus.Outcome;
                default: return FileStatus.Unopened;
            }
        }

        /// <summary>The file's actions, the main one first. Online there is no mid-session resume (a stage starts fresh).</summary>
        public static List<FileAction> Actions(CaseProgress? p, bool online = false)
        {
            var a = new List<FileAction>(3);
            switch (Status(p))
            {
                case FileStatus.Unopened: a.Add(FileAction.Begin); break;
                case FileStatus.TomorrowDone: a.Add(FileAction.Continue); a.Add(FileAction.ReplayTomorrow); break;
                case FileStatus.TodayDone:
                    a.Add(!online && p!.Resume != null ? FileAction.ContinueDeadline : FileAction.Continue);
                    a.Add(FileAction.ReplayTomorrow);
                    break;
                case FileStatus.Outcome: a.Add(FileAction.ReplayFromToday); a.Add(FileAction.ReplayTomorrow); break;
            }
            return a;
        }

        public static SessionStart Start(FileAction action)
        {
            switch (action)
            {
                case FileAction.Begin:
                case FileAction.ReplayTomorrow: return new SessionStart { Stage = Stage.Tomorrow };
                case FileAction.ContinueDeadline: return new SessionStart { Stage = Stage.Deadline, Resume = true };
                default: return new SessionStart { Stage = Stage.Today };
            }
        }

        public static string Label(FileAction action)
        {
            switch (action)
            {
                case FileAction.Begin: return "BEGIN";
                case FileAction.Continue: return "CONTINUE";
                case FileAction.ContinueDeadline: return "CONTINUE AT 23:10";
                case FileAction.ReplayFromToday: return "REPLAY FROM TODAY";
                default: return "BACK TO TOMORROW";
            }
        }

        public static string StatusText(FileStatus s)
        {
            switch (s)
            {
                case FileStatus.TomorrowDone: return "TOMORROW DONE";
                case FileStatus.TodayDone: return "TODAY DONE  ·  DEADLINE NEXT";
                case FileStatus.Outcome: return "OUTCOME ON FILE";
                default: return "UNOPENED";
            }
        }

        /// <summary>Case 1 is always open; case N opens once case N-1 has an outcome on file.</summary>
        public static bool Unlocked(CaseDef c, IEnumerable<CaseDef> all, System.Func<string, CaseProgress?> progressOf)
        {
            if (c.CaseNumber <= 1) return true;
            foreach (var other in all)
                if (other.CaseNumber == c.CaseNumber - 1)
                {
                    var p = progressOf(other.Id);
                    return p != null && p.Stage == CaseStage.Finished;
                }
            return false;
        }

        /// <summary>The cases in drawer order (by case number, then id).</summary>
        public static List<CaseDef> InOrder(IEnumerable<CaseDef> cases)
        {
            var l = new List<CaseDef>(cases);
            l.Sort((a, b) => a.CaseNumber != b.CaseNumber ? a.CaseNumber.CompareTo(b.CaseNumber) : string.CompareOrdinal(a.Id, b.Id));
            return l;
        }
    }
}
