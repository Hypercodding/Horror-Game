using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HollowLaws.Game.Maps;
using HollowLaws.Game.Office;
using HollowLaws.Game.Online;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Game.Story;
using HollowLaws.Net;
using HollowLaws.Sim.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    /// <summary>
    /// Tomorrow's Files mode shell (research/31 P3) under Unity's runtime: the drawer and its file actions, the desk phone
    /// (the opening call gates BEGIN; voicemails after an outcome), the paper per outcome, the stage flow and its saves
    /// (Tomorrow -> home -> Today -> the Deadline's save point -> resume -> home), and the lobby's mode switch over the
    /// loopback cloud (two phones agree on the mode, the case and the stage). No scene loads: navigation is captured.
    /// </summary>
    public class TomorrowShellTests
    {
        private const string Case = "scenario.case1_kitchen_2b";
        private GameObject _office, _rig;
        private readonly List<(string key, string line)> _went = new List<(string, string)>();

        [SetUp]
        public void SetUp()
        {
            StorySaves.EraseAll(Case);
            NetService.LoadSceneOnStart = false;
            StorySession.GoOverride = (k, l) => _went.Add((k, l));
            StorySession.Active = false;
            StorySession.Home = StorySession.HomeReason.None;
            _went.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            if (_office != null) Object.Destroy(_office);
            if (_rig != null) Object.Destroy(_rig);
            if (StoryStage.Instance != null) Object.Destroy(StoryStage.Instance.gameObject);
            if (NetService.Instance != null) Object.Destroy(NetService.Instance.gameObject);
            NetService.ForceLoopback = false;
            NetService.LoadSceneOnStart = true;
            NetService.FakeFriends = 2;
            StorySession.GoOverride = null;
            StorySession.Active = false;
            StorySession.Online = false;
            StorySaves.EraseAll(Case);
        }

        private IEnumerator Office()
        {
            _office = new GameObject("Office");
            _office.AddComponent<OfficeMenu>();
            yield return null;
        }

        private OfficeMenu Menu => _office.GetComponent<OfficeMenu>();

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end) yield return null;
        }

        private static StoryTextDef Text => SimContent.Load().StoryTexts[Case];
        private static CaseDef CaseDef => SimContent.Load().Scenarios[Case];

        private static void HearEveryCall(params string[] when)
        {
            var log = StorySaves.LoadDesk();
            foreach (var c in Text.Calls) if (c.Kind == "call" && when.Contains(c.When)) log.MarkHeard(c.Id);
            StorySaves.SaveDesk(log);
        }

        // ---------------------------------------------------------------- the drawer and the phone

        [UnityTest]
        public IEnumerator TheCabinetOpensTheDrawerAndTheOpeningCallComesBeforeTheFile()
        {
            yield return Office();
            var s = Menu.Story;
            Assert.IsNotNull(s);
            Assert.IsTrue(s.PhoneRinging, "the opening call rings before case 1");
            s.OpenCabinet();
            Assert.AreEqual("cabinet", Menu.Current);
            s.OpenDrawer();
            Assert.AreEqual("drawer", Menu.Current);
            StringAssert.Contains(Case + "|UNOPENED|BEGIN", s.DrawerText);
            s.Begin(Case, FileAction.Begin);
            Assert.AreEqual("phone", Menu.Current, "BEGIN waits for the phone");
            StringAssert.StartsWith("ringing call.case1.opening", s.PhoneText);
            Assert.IsEmpty(_went);
            Assert.IsTrue(s.PickUp());
            Assert.IsTrue(s.CallPlaying);
            StringAssert.Contains("Your sister", s.CallLine + string.Join(" ", Text.Call("call.case1.opening").Lines.Select(l => l.Who)));
            for (int i = 0; i < 40 && s.CallPlaying; i++) s.NextLine();
            Assert.IsFalse(s.CallPlaying);
            Assert.IsFalse(s.PhoneRinging);
            StringAssert.Contains("|msg call.case1.opening", s.PhoneText);     // the machine keeps it
            s.Begin(Case, FileAction.Begin);
            Assert.AreEqual(1, _went.Count);
            Assert.AreEqual(MapKeys.HarrowTomorrow, _went[0].key);
            Assert.IsTrue(StorySession.Active);
            Assert.AreEqual(Stage.Tomorrow, StorySession.Start.Stage);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EachOutcomeLeavesItsVoicemailAndItsHeadline()
        {
            HearEveryCall("before_case", "after_tomorrow");
            var seen = new HashSet<string>();
            foreach (var oid in new[] { "outcome.unchanged", "outcome.wrong_man", "outcome.saved_named" })
            {
                var p = new CaseProgress(Case) { Stage = CaseStage.Finished, OutcomeId = oid, Runs = 1 };
                p.Files.Add(oid);
                StorySaves.Save(p);
                yield return Office();
                var s = Menu.Story;
                var o = CaseDef.Outcomes.First(x => x.Id == oid);
                var expected = Text.Paper(oid)?.Headline ?? o.Headline;
                Assert.IsTrue(s.PhoneRinging, oid + ": the voicemail waits");
                s.OpenPhone();
                StringAssert.StartsWith("ringing " + o.Voicemail, s.PhoneText);
                s.PickUp();
                for (int i = 0; i < 40 && s.CallPlaying; i++) s.NextLine();
                Assert.IsFalse(s.PhoneRinging);
                StringAssert.Contains("|msg " + o.Voicemail, s.PhoneText);
                s.OpenPaper();
                Assert.AreEqual(expected, s.PaperText, oid);
                seen.Add(s.PaperText);
                s.OpenDrawer();
                StringAssert.Contains("OUTCOME ON FILE|REPLAY FROM TODAY|BACK TO TOMORROW", s.DrawerText);
                Object.Destroy(_office);
                yield return null;
                var log = StorySaves.LoadDesk();
                log.Heard.RemoveWhere(k => k.StartsWith("vm."));
                StorySaves.SaveDesk(log);
            }
            Assert.AreEqual(3, seen.Count, "the headline changes with the outcome");
        }

        // ---------------------------------------------------------------- the stage flow

        /// <summary>A bare Warden rig like the stage scenes' (controller, eyes, HUD) for StoryStage to install into.</summary>
        private StoryStage MakeStage(HollowLaws.Sim.Story.Stage stage, bool resume = false)
        {
            if (_rig != null) Object.DestroyImmediate(_rig);                     // the next stage must not find the last rig
            if (StoryStage.Instance != null) Object.DestroyImmediate(StoryStage.Instance.gameObject);
            _rig = new GameObject("Warden");
            _rig.AddComponent<CharacterController>();
            var eye = new GameObject("Eye");
            eye.transform.SetParent(_rig.transform, false);
            eye.transform.localPosition = new Vector3(0, 1.6f, 0);
            eye.AddComponent<Camera>().tag = "MainCamera";
            var w = _rig.AddComponent<WardenController>();
            w.cameraPivot = eye.transform;
            w.enabled = false;                                                   // no floor here: nobody walks or falls
            StorySession.CaseId = Case;
            StorySession.Start = new SessionStart { Stage = stage, Resume = resume };
            StorySession.Online = false;
            StorySession.Active = true;
            return new GameObject("StoryStage").AddComponent<StoryStage>();
        }

        [UnityTest]
        public IEnumerator TheStagesRunSaveAndComeHome()
        {
            // ---- Tomorrow: read the scene, leave by the lobby
            var st = MakeStage(HollowLaws.Sim.Story.Stage.Tomorrow);
            yield return null;
            Assert.IsTrue(st.Tomorrow);
            st.Invulnerable(true);
            foreach (var room in new[] { "room.2b_kitchen", "room.lobby" })
            {
                st.TeleportTo(room);
                yield return null;
                foreach (var c in st.Match.Scenario.Def.Clues.Where(c => c.Room == room))
                    st.Command(new StoryCommand(StoryCommandKind.InspectClue, st.LocalId, c.Id));
                yield return new WaitForSeconds(0.2f);
            }
            var hud = st.GetComponent<StoryHud>();
            Assert.IsNotNull(hud);
            Assert.IsTrue(hud.ObjectiveText.StartsWith("Read the scene"), hud.ObjectiveText);
            Assert.GreaterOrEqual(st.Match.Progress.Clues.Count, 5);
            st.Command(new StoryCommand(StoryCommandKind.LeaveScene, st.LocalId));
            yield return Until(() => st.Ended, 2f);
            Assert.IsTrue(st.Ended);
            yield return Until(() => _went.Count > 0, 6f);
            Assert.AreEqual(MapKeys.Office, _went.Last().key);
            var save = StorySaves.Load(Case);
            Assert.AreEqual(CaseStage.TomorrowDone, save.Stage);
            Assert.AreEqual(StorySession.HomeReason.AfterTomorrow, StorySession.Home);

            // ---- home: the evidence, the call between the stages, CONTINUE
            HearEveryCall("before_case");
            yield return Office();
            StringAssert.StartsWith("evidence", Menu.Story.HomeText);
            StringAssert.Contains("clue.cctv_tape", Menu.Story.HomeText);
            Assert.AreEqual("storyhome", Menu.Current);
            Assert.IsTrue(Menu.Story.PhoneRinging, "the sister calls between the stages");
            Menu.Story.OpenDrawer();
            StringAssert.Contains("TOMORROW DONE|CONTINUE", Menu.Story.DrawerText);
            _went.Clear();
            Menu.Story.Begin(Case, FileAction.Continue);
            Assert.IsEmpty(_went, "CONTINUE waits for the call");
            Menu.Story.PickUp();
            for (int i = 0; i < 40 && Menu.Story.CallPlaying; i++) Menu.Story.NextLine();
            Menu.Story.Begin(Case, FileAction.Continue);
            Assert.AreEqual(MapKeys.HarrowToday, _went.Last().key);
            Object.Destroy(_office);

            // ---- Today into the Deadline: the save point
            st = MakeStage(HollowLaws.Sim.Story.Stage.Today);
            yield return null;
            Assert.AreEqual(HollowLaws.Sim.Story.Stage.Today, st.Match.Stage);
            Assert.AreEqual(save.Clues.Count, st.Match.Progress.Clues.Count, "Today knows what Tomorrow found");
            yield return null;
            StringAssert.Contains("15:0", st.GetComponent<StoryHud>().ClockText);   // D-24: Today starts in the afternoon
            st.TeleportTo("room.2b_kitchen");
            st.Command(new StoryCommand(StoryCommandKind.Intervene, st.LocalId, "intervention.lock_hatch"));
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(st.Match.HasFlag("hatch_locked"), st.Match.LastRefusal);
            st.RunUntil("23:11");
            yield return null;
            Assert.AreEqual(HollowLaws.Sim.Story.Stage.Deadline, st.Match.Stage);
            Assert.IsTrue(st.SavePointWritten);
            save = StorySaves.Load(Case);
            Assert.AreEqual(CaseStage.TodayDone, save.Stage);
            Assert.IsNotNull(save.Resume);
            yield return Office();
            StringAssert.Contains("TODAY DONE  ·  DEADLINE NEXT|CONTINUE AT 23:10", Menu.Story.DrawerText.Length > 0 ? Menu.Story.DrawerText : RefreshDrawer());
            Object.Destroy(_office);

            // ---- resume at 23:10 and run out the night
            st = MakeStage(HollowLaws.Sim.Story.Stage.Deadline, resume: true);
            yield return null;
            Assert.AreEqual(HollowLaws.Sim.Story.Stage.Deadline, st.Match.Stage, "resumed at the save point");
            Assert.IsTrue(st.Match.HasFlag("hatch_locked"), "the resumed night remembers the locked hatch");
            _went.Clear();
            st.RunUntil("23:40");
            yield return Until(() => _went.Count > 0, 6f);
            save = StorySaves.Load(Case);
            Assert.AreEqual(CaseStage.Finished, save.Stage);
            Assert.AreEqual("outcome.dead_killer_named", save.OutcomeId, "lock the hatch alone: Mrs Rook sees him, Irene still dies");
            Assert.AreEqual(StorySession.HomeReason.AfterDeadline, StorySession.Home);
            yield return Office();
            StringAssert.StartsWith("consequence", Menu.Story.HomeText);
            StringAssert.Contains(save.OutcomeId, Menu.Story.HomeText);
            Assert.IsTrue(Menu.Story.PhoneRinging, "the outcome's voicemail");
        }

        /// <summary>D-24 audit: WAIT in Today runs the clock on (solo: one ask is everyone), never in the Deadline; at the time
        /// jump the story stands the Warden on its floor's landing ("placed") and the character follows it.</summary>
        [UnityTest]
        public IEnumerator TodayWaitsAndTheJumpPlacesTheWarden()
        {
            var st = MakeStage(HollowLaws.Sim.Story.Stage.Today);
            yield return null;
            yield return null;
            var m = st.Match;
            var hud = st.GetComponent<StoryHud>();
            st.TeleportTo("room.3_corridor");                                   // out of everyone's way at 15:00
            yield return null;
            Assert.IsTrue(hud.WaitShown, "WAIT shows in Today");
            Assert.IsTrue(hud.WaitAllowed, m.WhyNotWait(st.LocalId));
            int from = m.Minute;
            hud.RequestWait("+15");
            yield return Until(() => m.Events.Exists(e => e.Kind == "wait_end"), 3f);
            Assert.IsTrue(m.Events.Exists(e => e.Kind == "wait_start"), "the wait started");
            var end = m.Events.FindLast(e => e.Kind == "wait_end");
            Assert.IsNotNull(end, "the wait ended");
            Assert.Greater(m.Minute, from, end.Detail);
            Assert.LessOrEqual(m.Minute, from + 16, end.Detail);

            st.TeleportTo("room.2b_kitchen");
            yield return null;
            st.RunUntil("23:11");
            yield return null;
            yield return null;
            Assert.AreEqual(HollowLaws.Sim.Story.Stage.Deadline, m.Stage);
            Assert.IsTrue(m.Events.Exists(e => e.Kind == "placed" && e.Actor == st.LocalId), "the jump placed the Warden");
            var p = m.PlayerById(st.LocalId);
            var at = st.player.position;
            Assert.Less(new Vector2(at.x - p.Pos.X, at.z - p.Pos.Y).magnitude, 0.5f, $"the character is where the sim put it ({m.RoomIdOf(p.Pos)})");
            Assert.IsFalse(hud.WaitShown, "the Deadline does not wait");
        }

        private string RefreshDrawer()
        {
            Menu.Story.OpenDrawer();
            return Menu.Story.DrawerText;
        }

        // ---------------------------------------------------------------- the lobby's mode

        /// <summary>Owner QA 2026-10-20 ("multiplayer is not active on the new game"): WITH FRIENDS from the Tomorrow's
        /// Files tab opens the room on the story, not on Hollow Laws.</summary>
        [UnityTest]
        public IEnumerator FriendsFromTheStoryTabOpensAStoryRoom()
        {
            NetService.ForceLoopback = true;
            NetService.FakeFriends = 1;
            yield return Office();
            Menu.SetMode(OfficeMenu.FrontMode.TomorrowsFiles);
            Menu.OpenFriends();
            var friends = Menu.Friends;
            friends.Create();
            yield return Until(() => friends.View == "lobby", 3f);
            yield return new WaitForSecondsRealtime(0.5f);
            var d = NetService.Instance.Driver;
            Assert.IsTrue(d.Mode.IsStory, "a room from the story tab is a story room");
            StringAssert.Contains("TOMORROW'S FILES", friends.ModeText);
        }

        [UnityTest]
        public IEnumerator TheHostPicksTomorrowsFilesAndTheGuestsSeeIt()
        {
            NetService.ForceLoopback = true;
            NetService.FakeFriends = 1;
            yield return Office();
            Menu.SetMode(OfficeMenu.FrontMode.HollowLaws);               // from the Hollow Laws tab: the room opens on Hollow Laws
            Menu.OpenFriends();
            var friends = Menu.Friends;
            friends.Create();
            yield return Until(() => friends.View == "lobby", 3f);
            var d = NetService.Instance.Driver;
            yield return Until(() => d.Lobby.Count == 2 && d.AllReady, 8f);
            yield return new WaitForSecondsRealtime(0.5f);
            StringAssert.Contains("HOLLOW LAWS", friends.ModeText);
            friends.CycleMode();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(d.Mode.IsStory);
            Assert.AreEqual(Case, d.Mode.CaseId);
            Assert.AreEqual(HollowLaws.Sim.Story.Stage.Tomorrow, d.Mode.Stage);
            StringAssert.Contains("TOMORROW'S FILES  ·  CASE 1  ·  TOMORROW", friends.ModeText);
            StringAssert.Contains("TOMORROW'S FILES", friends.Cards[0].ModeShown);
            FakePhoneOf(d, out var guest);
            Assert.IsNotNull(guest, "the fake friend's phone");
            Assert.IsTrue(guest.Driver.Mode.SameAs(d.Mode), "the guest sees the host's choice");
            // the stage starts on both, the same case and stage
            NetService.LoadSceneOnStart = true;                                  // the scene load itself is captured
            d.StartMatch();
            yield return Until(() => d.Story != null && guest.Driver.Story != null, 4f);
            Assert.AreEqual(NetPhase.Playing, guest.Driver.Phase);
            Assert.AreEqual(d.Story.Scenario.Id, guest.Driver.Story.Scenario.Id);
            Assert.AreEqual(d.Story.Stage, guest.Driver.Story.Stage);
            Assert.AreEqual(1, _went.Count, "the host goes into Harrow Court");
            Assert.AreEqual(MapKeys.HarrowTomorrow, _went[0].key);
            Assert.IsTrue(StorySession.Online);
        }

        private static void FakePhoneOf(NetMatchDriver host, out HollowLaws.Net.Loopback.FakePhone guest)
        {
            guest = null;
            foreach (var p in NetService.Instance.Rig.Phones)
                if (p.Driver != host && p.Session.Room.Equals(host.Session.Room)) guest = p;
        }
    }
}
