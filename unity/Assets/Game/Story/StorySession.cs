using HollowLaws.Game.Maps;
using HollowLaws.Sim.Story;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace HollowLaws.Game.Story
{
    /// <summary>
    /// The stage flow of Tomorrow's Files (research/31 §4, §11 P3): the drawer (or the lobby) starts a stage, the stage
    /// plays in Harrow Court (P2's greybox core scene for the stage's state: map.harrow_tomorrow / map.harrow_today),
    /// and its end saves the case and brings everyone home to the office, which shows what came back: the evidence after
    /// Tomorrow, the consequence (paper, photo, voicemail) after the Deadline. Navigation only; the rules are in
    /// HollowLaws.Sim.Story (CaseFiles, CaseDesk, StoryMatch).
    /// </summary>
    public static class StorySession
    {
        public enum HomeReason { None, AfterTomorrow, AfterToday, AfterDeadline }

        /// <summary>A story stage is being played (the stage scene installs its rig when it sees this).</summary>
        public static bool Active;
        public static string CaseId = "scenario.case1_kitchen_2b";
        public static SessionStart Start;
        /// <summary>The stage runs on the room's master (NetService's driver), not on this phone alone.</summary>
        public static bool Online;
        /// <summary>What the office shows on arrival, and the save the stage ended with.</summary>
        public static HomeReason Home;
        public static CaseProgress HomeProgress;
        /// <summary>The key the stage was loaded with (tests read it).</summary>
        public static string LoadedKey;

        /// <summary>Tests: called instead of loading a scene (key, line).</summary>
        public static System.Action<string, string> GoOverride;

        private static void Load(string key, string line)
        {
            if (GoOverride != null) GoOverride(key, line);
            else SceneFlow.Go(key, line);
        }

        public static string State(Stage s) => s == Stage.Tomorrow ? "tomorrow" : "today";

        /// <summary>Is this key in the build's Addressables catalogue?</summary>
        public static bool HasKey(string key)
        {
            foreach (var loc in Addressables.ResourceLocators)
                if (loc.Locate(key, null, out _)) return true;
            return false;
        }

        /// <summary>Harrow Court in the stage's state (P2's core scene; its levels stream in round the player).</summary>
        public static string MapKeyFor(Stage s)
        {
            var harrow = MapKeys.Harrow(State(s));
            if (!HasKey(harrow)) Debug.LogWarning($"[Story] this build has no {harrow} (Harrow Court is a development map: a release build leaves it out)");
            return harrow;
        }

        public static string LineFor(Stage s) => s == Stage.Tomorrow
            ? "Tomorrow's Files  ·  Harrow Court  ·  Thursday  ·  23:52"
            : s == Stage.Deadline ? "Tomorrow's Files  ·  Harrow Court  ·  23:10  ·  the deadline"
            : "Tomorrow's Files  ·  Harrow Court  ·  Thursday  ·  21:00";

        /// <summary>Solo, from the drawer: open a case's file with one of its actions.</summary>
        public static void BeginSolo(string caseId, FileAction action)
        {
            CaseId = caseId;
            Start = CaseFiles.Start(action);
            Online = false;
            Go();
        }

        /// <summary>Online: the room's host started a story stage (NetService follows the driver).</summary>
        public static void BeginOnline(string caseId, Stage stage)
        {
            CaseId = caseId;
            Start = new SessionStart { Stage = stage };
            Online = true;
            Go();
        }

        private static void Go()
        {
            Active = true;
            Home = HomeReason.None;
            HomeProgress = null;
            GameSession.Mode = Online ? GameMode.Friends : GameMode.Solo;
            LoadedKey = MapKeyFor(Start.Stage);
            Debug.Log($"[Story] stage {Start.Stage}{(Start.Resume ? " (resume)" : "")} of {CaseId}{(Online ? " online" : "")}: {LoadedKey}");
            Load(LoadedKey, LineFor(Start.Stage));
        }

        /// <summary>The stage is over: keep the save (a guest keeps the host's copy) and go home to the office.</summary>
        public static void EndStage(CaseProgress progress, bool tomorrow)
        {
            if (progress != null) StorySaves.Save(progress);
            Active = false;
            HomeProgress = progress;
            Home = tomorrow ? HomeReason.AfterTomorrow
                : progress != null && progress.Stage == CaseStage.Finished ? HomeReason.AfterDeadline : HomeReason.AfterToday;
            if (Online) OfficeReturn.ToLobby = true;
            Load(MapKeys.Office, tomorrow ? "Back at the desk  ·  what you found" : "Back at the desk  ·  the morning paper");
        }

        /// <summary>Leave a stage before its end (the pause menu): nothing new is saved beyond the last save point.</summary>
        public static void Abandon()
        {
            Active = false;
            Home = HomeReason.None;
            Load(MapKeys.Office, "Back to the office");
        }
    }
}
