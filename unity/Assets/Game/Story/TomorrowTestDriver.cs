using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HollowLaws.Game.Office;
using HollowLaws.Game.Perf;
using HollowLaws.Sim.Story;
using UnityEngine;

namespace HollowLaws.Game.Story
{
    /// <summary>
    /// Test only (-tomorrowtest): the story mode's whole loop on a device with no human (research/31 P3 "full loop"):
    /// office -> cabinet -> drawer -> the opening call -> Tomorrow (read the scene, understood too much, leave) -> home
    /// (the evidence, the between-stages call) -> Today (WAIT, talk to Irene in the lobby at 15:52, lock the hatch, swap
    /// the milk at 17:57) -> the time jump (the Warden placed on its landing) -> the Deadline
    /// (the save point) -> home (the paper, the voicemail, the drawer). A screenshot per step
    /// (tomorrow_shell_NN_name.png in the app's files folder: adb pull), "[TomorrowTest]" log lines and a JSON summary.
    /// Starts from a clean case save. Lives across scene loads.
    /// </summary>
    public sealed class TomorrowTestDriver : MonoBehaviour
    {
        public const string Case = "scenario.case1_kitchen_2b";
        private static TomorrowTestDriver _instance;
        private int _shot;
        private readonly List<string> _checks = new List<string>();
        private int _failed;
        private readonly StringBuilder _json = new StringBuilder();
        /// <summary>Tomorrow's unease incidents the sim fired in the walkthrough (logged, never a check: they are seeded per run).</summary>
        private readonly List<string> _unease = new List<string>();

        private void OnStoryEvent(HollowLaws.Sim.Model.SimEvent e)
        {
            if (e.Kind != "unease") return;
            var at = $"{e.Tick / 20f:0.0}s";
            _unease.Add(at + " " + (e.Detail ?? ""));
            Log($"unease fired at {at} for {e.Actor}: {e.Detail}");
        }

        /// <summary>The run's result (tests read it): null while running.</summary>
        public static string Result { get; private set; }
        /// <summary>Screenshots go here instead of the app's folder (editor tests).</summary>
        public static string ShotFolder;
        /// <summary>The run finished (passed or not).</summary>
        public static bool Done { get; private set; }

        public static void Ensure()
        {
            if (_instance != null) return;
            var go = new GameObject("TomorrowTestDriver");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<TomorrowTestDriver>();
        }

        private void Start()
        {
            Result = null;
            Done = false;
            StorySaves.EraseAll(Case);
            StartCoroutine(Run());
        }

        private static void Log(string s) => Debug.Log("[TomorrowTest] " + s);

        private void Check(string what, bool ok, string detail = "")
        {
            _checks.Add((ok ? "ok   " : "FAIL ") + what + (detail.Length > 0 ? "  (" + detail + ")" : ""));
            if (!ok) _failed++;
            Log((ok ? "ok: " : "FAIL: ") + what + (detail.Length > 0 ? " (" + detail + ")" : ""));
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string file = $"tomorrow_shell_{++_shot:00}_{name}.png";
            if (ShotFolder != null) file = Path.Combine(ShotFolder, file);
            ScreenCapture.CaptureScreenshot(file);
            Log("shot " + file);
            yield return new WaitForSecondsRealtime(0.4f);
        }

        private static IEnumerator WaitFor(System.Func<bool> until, float seconds)
        {
            float t = 0f;
            while (!until() && t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        }

        private static OfficeMenu Office => FindAnyObjectByType<OfficeMenu>();

        /// <summary>After a teleport or the jump: the target floor and its neighbours are in (HarrowStreamer.Expect).</summary>
        /// <summary>
        /// -uneasesoak: about 7 minutes in Tomorrow before any clue is read, moving between the rooms the unease layer
        /// uses (the lamp corridors, 2B's kitchen beat, 3D's hall beat, flats beside a lit room), so the scheduler's
        /// quiet start passes and incidents fire on a device. A screenshot a second after each one. Never a check:
        /// incidents are seeded per run and may legitimately hold.
        /// </summary>
        private IEnumerator Soak(StoryStage stage)
        {
            var rooms = new[] { "room.2_corridor", "room.lobby", "room.2b_hall", "room.2b_kitchen", "room.2_corridor", "room.3d_hall",
                                "room.3_corridor", "room.2b_living", "room.2a_living", "room.2_corridor", "room.1_corridor", "room.lobby",
                                "room.2b_kitchen", "room.2_corridor" };
            float until = Time.realtimeSinceStartup + 420f;
            int shot = 0, seen = _unease.Count;
            Log("unease soak: 7 minutes in Tomorrow before the clues");
            for (int i = 0; Time.realtimeSinceStartup < until; i++)
            {
                stage.TeleportTo(rooms[i % rooms.Length]);
                yield return WaitForStreamer();
                float stay = Time.realtimeSinceStartup + 30f;
                while (Time.realtimeSinceStartup < stay)
                {
                    if (_unease.Count > seen)
                    {
                        seen = _unease.Count;
                        yield return new WaitForSecondsRealtime(1f);
                        yield return Shot("unease_" + (++shot));
                    }
                    yield return new WaitForSecondsRealtime(0.25f);
                }
            }
            Log($"unease soak done: {_unease.Count} fired");
        }

        private static IEnumerator WaitForStreamer()
        {
            yield return null;
            yield return WaitFor(() => HollowLaws.Game.Harrow.HarrowStreamer.Instance == null || HollowLaws.Game.Harrow.HarrowStreamer.Instance.Ready, 20f);
        }

        private IEnumerator Run()
        {
            Log("start");
            // ---------------------------------------------------------------- the office
            yield return WaitFor(() => Office != null && Office.Story != null, 60f);
            yield return new WaitForSecondsRealtime(4f);                 // the splash fades off, the room settles
            var office = Office;
            Check("office up with the story parts", office != null && office.Story != null);
            if (office == null) { Finish(); yield break; }
            office.Story.Reload();                                         // the office read the saves before they were erased
            yield return Shot("office");
            Check("the phone rings for the opening call", office.Story.PhoneRinging);
            office.Story.OpenCabinet();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("cabinet_drawers");
            office.Story.OpenDrawer();
            yield return new WaitForSecondsRealtime(1.2f);
            Check("drawer shows case 1 unopened with BEGIN", office.Story.DrawerText.Contains(Case + "|UNOPENED|BEGIN"), office.Story.DrawerText);
            yield return Shot("drawer");
            office.Story.Begin(Case, FileAction.Begin);                 // the opening call comes first
            yield return new WaitForSecondsRealtime(1f);
            Check("BEGIN waits for the ringing phone", office.Story.PhoneText.StartsWith("ringing call.case1.opening"), office.Story.PhoneText);
            yield return Shot("phone_ringing");
            office.Story.PickUp();
            yield return new WaitForSecondsRealtime(0.6f);
            for (int i = 0; i < 4; i++) office.Story.NextLine();
            yield return new WaitForSecondsRealtime(0.4f);
            Check("the call plays as subtitles", office.Story.CallLine.Length > 0, office.Story.CallLine);
            // the sister's lines in her recorded voice: a clip went on to an AudioSource (not that it was heard: a muted run counts)
            Check("the opening call is said in a recorded voice", HollowLaws.Game.Audio.Voice.VoicePlayer.HasPlayed("call.case1.opening."),
                HollowLaws.Game.Audio.Voice.VoicePlayer.LastPlayed);
            yield return Shot("opening_call");
            for (int i = 0; i < 40 && office.Story.CallPlaying; i++) office.Story.NextLine();
            Check("the phone is quiet after the call", !office.Story.PhoneRinging);
            office.Story.Begin(Case, FileAction.Begin);

            // ---------------------------------------------------------------- Tomorrow
            yield return WaitFor(() => StoryStage.Instance != null && StoryStage.Instance.Match != null, 90f);
            var stage = StoryStage.Instance;
            Check("Tomorrow loads", stage != null && stage.Tomorrow, StorySession.LoadedKey);
            if (stage == null) { Finish(); yield break; }
            Log("stage scene: " + StorySession.LoadedKey);
            stage.EventRaised += OnStoryEvent;
            Log("unease: " + (stage.Match.Unease != null ? stage.Match.Unease.Def.Incidents.Count + " incidents scheduled by the sim" : "none in this case"));
            yield return new WaitForSecondsRealtime(2.5f);
            var hud = stage.GetComponent<StoryHud>();
            Check("the title card shows TOMORROW", hud != null && hud.TitleText == "TOMORROW");
            yield return WaitForStreamer();                       // the stage opens under black until its floors are in
            yield return WaitFor(() => hud.TitleShowing, 6f);
            Check("the building is in before the title", HollowLaws.Game.Harrow.HarrowStreamer.Instance == null || HollowLaws.Game.Harrow.HarrowStreamer.Instance.Ready);
            yield return Shot("tomorrow_title");
            stage.Invulnerable(true);
            var m = stage.Match;
            if (HollowLaws.Game.Perf.LaunchOptions.Has("-tomorrowsoak")) yield return Soak(stage);   // one token: am start passes the unity extra as one argument
            bool firstCard = true;
            foreach (var room in new[] { "room.2b_kitchen", "room.2b_living", "room.2b_bedroom", "room.lobby", "room.laundry", "room.2_stair", "room.3d_darkroom" })
            {
                stage.TeleportTo(room);
                yield return WaitForStreamer();
                yield return new WaitForSecondsRealtime(0.5f);
                foreach (var c in m.Scenario.Def.Clues)
                {
                    if (c.Room != room) continue;
                    stage.Command(new StoryCommand(StoryCommandKind.InspectClue, stage.LocalId, c.Id));
                    yield return new WaitForSecondsRealtime(0.4f);
                    if (firstCard && hud.CardOpen) { firstCard = false; yield return Shot("clue_card"); }
                    hud.CloseCard();
                }
                if (room == "room.2b_kitchen") yield return Shot("kitchen_tomorrow");
            }
            Check("clues read in Tomorrow", m.Progress.Clues.Count >= 6, m.Progress.Clues.Count + " clues");
            Check("understood too much", m.Understood);
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("understood");
            stage.TeleportTo("room.lobby");
            yield return WaitForStreamer();
            yield return new WaitForSecondsRealtime(0.6f);
            stage.Command(new StoryCommand(StoryCommandKind.LeaveScene, stage.LocalId));
            yield return WaitFor(() => stage.Ended, 5f);
            Check("leaving by the lobby ends Tomorrow", stage.Ended && stage.EndProgress.Stage == CaseStage.TomorrowDone);
            stage.EventRaised -= OnStoryEvent;
            var presenter = stage.GetComponent<HollowLaws.Game.Story.Unease.UneasePresenter>();
            Log($"unease: {_unease.Count} fired, {(presenter != null ? presenter.Staged + " staged (" + presenter.Log + ")" : "no presenter")}");
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("tomorrow_end");

            // ---------------------------------------------------------------- home: the evidence
            yield return WaitFor(() => Office != null && Office.Story != null && Office.Story.HomeText.StartsWith("evidence"), 60f);
            office = Office;
            yield return new WaitForSecondsRealtime(2.5f);
            Check("home shows the evidence", office != null && office.Story.HomeText.StartsWith("evidence"), office != null ? office.Story.HomeText.Replace("\n", ",") : "");
            Check("the save says Tomorrow is done", StorySaves.Load(Case)?.Stage == CaseStage.TomorrowDone);
            Check("the board pins the evidence", office.Story.Board != null && office.Story.Board.Pinned > 0, office.Story.Board != null ? office.Story.Board.Pinned + " cards" : "no board");
            yield return Shot("home_evidence");
            Check("the phone rings between the stages", office.Story.PhoneRinging);
            office.Story.PickUp();
            yield return new WaitForSecondsRealtime(0.5f);
            office.Story.NextLine();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot("between_call");
            for (int i = 0; i < 40 && office.Story.CallPlaying; i++) office.Story.NextLine();
            office.Story.OpenDrawer();
            yield return new WaitForSecondsRealtime(1f);
            Check("the drawer offers CONTINUE", office.Story.DrawerText.Contains("TOMORROW DONE|CONTINUE"), office.Story.DrawerText);
            yield return Shot("drawer_tomorrow_done");
            office.Story.Begin(Case, FileAction.Continue);

            // ---------------------------------------------------------------- Today
            yield return WaitFor(() => StoryStage.Instance != null && StoryStage.Instance != stage && StoryStage.Instance.Match != null, 90f);
            stage = StoryStage.Instance;
            m = stage != null ? stage.Match : null;
            Check("Today loads", m != null && m.Stage == Stage.Today, StorySession.LoadedKey);
            if (m == null) { Finish(); yield break; }
            hud = stage.GetComponent<StoryHud>();
            yield return new WaitForSecondsRealtime(2.5f);
            Check("the clock reads 15:00", hud.ClockText.Contains("15:0"), hud.ClockText);
            yield return WaitForStreamer();
            yield return WaitFor(() => hud.TitleShowing, 6f);
            Check("Today opens on the lobby, not the bare core", HollowLaws.Game.Harrow.HarrowStreamer.Instance == null || HollowLaws.Game.Harrow.HarrowStreamer.Instance.Ready);
            yield return Shot("today_title");
            yield return Notebook(stage, hud, m);
            // WAIT (D-24 audit): solo, one ask runs the clock on at once (it may stop early if someone sees you)
            yield return WaitFor(() => hud.WaitShown, 5f);
            Check("the WAIT button shows in Today", hud.WaitShown && hud.WaitAllowed, hud.WaitCaption + " " + (m.WhyNotWait(stage.LocalId) ?? ""));
            yield return Shot("today_wait");
            // from a quiet spot: in the lobby the porter notices you at once, and a notice rightly ends a wait
            stage.TeleportTo("room.1_corridor");
            yield return WaitForStreamer();
            yield return new WaitForSecondsRealtime(1f);
            int waitFrom = m.Minute;
            hud.RequestWait("+30");
            yield return WaitFor(() => m.Events.Exists(e => e.Kind == "wait_end"), 5f);
            var waitEnd = m.Events.FindLast(e => e.Kind == "wait_end");
            Check("WAIT runs the clock on", waitEnd != null && m.Minute > waitFrom, (waitEnd != null ? waitEnd.Detail : "no wait_end") + ", " + hud.ClockText);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("today_waited");
            // Irene comes home from school at 15:50 and stops in the lobby for the post: meet her there
            stage.RunUntil("15:52");
            var irene = m.Person("person.irene_vale");
            var lobby = m.Map.Room("room.lobby").Center;
            stage.TeleportTo("room.lobby", irene.Pos.X + 1.2f - lobby.X, irene.Pos.Y - lobby.Y);
            yield return WaitForStreamer();
            yield return new WaitForSecondsRealtime(0.5f);
            Check("Irene is in the lobby at 15:52", m.RoomIdOf(irene.Pos) == "room.lobby", m.RoomIdOf(irene.Pos) + " " + hud.ClockText);
            Face(stage, "person.irene_vale");
            yield return new WaitForSecondsRealtime(0.8f);
            var actors = stage.GetComponent<StoryActors>();
            Check("the people stand in", actors != null && actors.PeopleShown >= 4, actors != null ? actors.PeopleShown + " shown" : "");
            yield return Shot("today_irene");
            var firstLine = m.CurrentLine(irene);
            hud.OpenDialogue("person.irene_vale");
            yield return new WaitForSecondsRealtime(0.5f);
            Check("Irene has a line for you", hud.CardOpen, hud.CardText);
            Check("Irene's line is said in her recorded voice", firstLine != null && HollowLaws.Game.Audio.Voice.VoicePlayer.HasPlayed(firstLine.Id),
                (firstLine != null ? firstLine.Id : "no line") + " / last " + HollowLaws.Game.Audio.Voice.VoicePlayer.LastPlayed);
            var ireneView = actors != null ? actors.ViewOf("person.irene_vale") : null;
            Log("Irene's mouth while her line plays: " + (ireneView != null ? (ireneView.Talking ? "moving" : "still") : "no body"));
            Check("the dialogue card shows no stage directions", hud.CardOpen && !hud.CardText.Contains("(") && !hud.CardText.Contains("<i>"), hud.CardText);
            var props = stage.GetComponent<StoryProps>();
            Check("Irene carries her bag of exercise books in from school", props != null && props.IsShown("person.irene_vale", "prop.exercise_books"),
                props != null ? props.Shown + " props shown" : "no StoryProps");
            yield return Shot("dialogue");
            var line = m.CurrentLine(irene);
            if (line != null)
            {
                string choice = line.Choices[0].Id;
                foreach (var ch in line.Choices) if (ch.Trust > 0) { choice = ch.Id; break; }
                hud.CloseCard();
                stage.Command(new StoryCommand(StoryCommandKind.Talk, stage.LocalId, irene.Id, choice));
            }
            yield return WaitFor(() => m.UsedDialogue.Count > 0, 5f);
            Check("the line was said", m.UsedDialogue.Count > 0, (line != null ? line.Id : "no line") + " " + (m.LastRefusal ?? ""));
            stage.TeleportTo("room.2b_kitchen");
            yield return WaitForStreamer();
            yield return new WaitForSecondsRealtime(0.8f);
            stage.Command(new StoryCommand(StoryCommandKind.Intervene, stage.LocalId, "intervention.lock_hatch"));
            yield return new WaitForSecondsRealtime(0.6f);
            Check("the hatch is locked", m.HasFlag("hatch_locked"), m.WhyNot(stage.LocalId, "intervention.lock_hatch") ?? m.LastRefusal ?? "");
            yield return new WaitForSecondsRealtime(0.3f);
            int hatchLead = m.Leads.LeadIndex("lead.hatch");
            Check("the notebook marks the hatch lead done", hatchLead >= 0 && m.LeadState(hatchLead) == LeadStatus.Done, hatchLead >= 0 ? m.LeadState(hatchLead).ToString() : "no lead.hatch");
            yield return Shot("hatch_locked");
            // the milk: doctored about 16:35, Harker back down to look at it 17:30-17:50; swap it once he has gone
            stage.RunUntil("17:57");
            stage.TeleportTo("room.laundry");
            yield return WaitForStreamer();
            yield return new WaitForSecondsRealtime(0.8f);
            string why = m.WhyNot(stage.LocalId, "intervention.swap_milk");
            stage.Command(new StoryCommand(StoryCommandKind.Intervene, stage.LocalId, "intervention.swap_milk"));
            yield return new WaitForSecondsRealtime(0.6f);
            Check("the milk is swapped", m.HasFlag("milk_swapped"), why ?? m.LastRefusal ?? "");
            yield return Shot("milk_swapped");

            // ---------------------------------------------------------------- the Deadline
            stage.RunUntil("23:11");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return WaitForStreamer();
            yield return new WaitForSecondsRealtime(1.0f);
            Check("the Deadline begins at 23:10", m.Stage == Stage.Deadline, hud.ClockText);
            // the jump stood the Warden on its floor's landing ("placed"): the character went with it
            var placed = m.PlayerById(stage.LocalId);
            float off = placed != null ? new Vector2(stage.player.position.x - placed.Pos.X, stage.player.position.z - placed.Pos.Y).magnitude : -1f;
            Check("the jump puts the Warden on the landing", placed != null && off >= 0f && off < 1.0f,
                (placed != null ? m.RoomIdOf(placed.Pos) : "-") + $", {off:0.00} m from the sim");
            Check("the save point is written", stage.SavePointWritten && StorySaves.Load(Case)?.Resume != null);
            yield return Shot("deadline");
            stage.RunUntil("23:40");
            yield return WaitFor(() => stage.Ended, 5f);
            Check("the night ends with an outcome", m.Outcome != null, m.Outcome?.Id ?? "");
            Log("outcome " + (m.Outcome?.Id ?? "-") + (m.Outcome != null && m.Outcome.Best ? " (best)" : ""));
            int nudges = 0;
            foreach (var e in m.Events) if (e.Kind == "hint" && e.Actor == stage.LocalId) nudges++;
            Log($"stuck nudges to this Warden: {nudges} (the walkthrough stands still through its RunUntil jumps)");
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("deadline_end");

            // ---------------------------------------------------------------- home: the consequence
            yield return WaitFor(() => Office != null && Office.Story != null && Office.Story.HomeText.StartsWith("consequence"), 60f);
            office = Office;
            yield return new WaitForSecondsRealtime(2.5f);
            var save = StorySaves.Load(Case);
            Check("home shows the consequence", office != null && office.Story.HomeText.StartsWith("consequence"), office != null ? office.Story.HomeText.Replace("\n", ",") : "");
            Check("the save has the outcome on file", save != null && save.Stage == CaseStage.Finished && save.OutcomeId == m.Outcome?.Id);
            yield return Shot("home_consequence");
            Check("the phone rings with the voicemail", office.Story.PhoneRinging);
            office.Story.PickUp();
            yield return new WaitForSecondsRealtime(0.5f);
            office.Story.NextLine();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot("voicemail");
            for (int i = 0; i < 40 && office.Story.CallPlaying; i++) office.Story.NextLine();
            office.Story.OpenPaper();
            yield return new WaitForSecondsRealtime(1f);
            var paper = CaseDesk.Paper(m.Scenario.Def, HollowLaws.Game.Sim.SimContent.Load().StoryTexts.TryGetValue(Case, out var t) ? t : null, save);
            Check("the paper's headline is the outcome's", paper != null && office.Story.PaperText == paper.Headline, office.Story.PaperText);
            Check("the desk paper prop prints it", office.Story.PaperProp == null || office.Story.PaperProp.Shown.Replace("\n", " ") == paper?.Headline, office.Story.PaperProp != null ? office.Story.PaperProp.Shown : "no prop");
            yield return Shot("paper");
            office.Back();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("office_after");
            office.Story.OpenDrawer();
            yield return new WaitForSecondsRealtime(1f);
            Check("the drawer offers REPLAY FROM TODAY", office.Story.DrawerText.Contains("OUTCOME ON FILE|REPLAY FROM TODAY"), office.Story.DrawerText);
            yield return Shot("drawer_outcome");
            _json.Append("\"outcome\":\"").Append(m.Outcome?.Id).Append("\",");
            _json.Append("\"unease\":[");
            for (int i = 0; i < _unease.Count; i++) _json.Append(i > 0 ? "," : "").Append('"').Append(_unease[i].Replace("\"", "'")).Append('"');
            _json.Append("],");
            Finish();
        }

        /// <summary>Today's notebook: the NEXT line names the most urgent lead with its place and time; the NOTEBOOK button
        /// opens a card listing the open leads, most urgent first; a tap reads one.</summary>
        private IEnumerator Notebook(StoryStage stage, StoryHud hud, StoryMatch m)
        {
            yield return WaitFor(() => hud.NextText.Length > 0, 3f);
            string next = hud.NextText;
            bool named = false;
            foreach (var st in m.Leads.Steps) if (next.Contains(st.Def.Text)) named = true;
            if (!named) foreach (var iv in m.Scenario.Def.Interventions) if (next.Contains("Here: " + iv.Name)) named = true;
            bool timed = System.Text.RegularExpressions.Regex.IsMatch(next, "[0-9][0-9]:[0-9][0-9]") || next.Contains("Here: ");
            Check("NEXT names a lead with its place and time", next.StartsWith("NEXT") && named && timed, next);
            var ranked = new List<int>();
            m.RankLeads(ranked);
            Check("the notebook has open leads from Tomorrow's clues", ranked.Count >= 3, ranked.Count + " open of " + m.Leads.Leads.Count);
            var nb = hud.Notebook;
            yield return WaitFor(() => nb != null && nb.ButtonShown, 3f);
            Check("the NOTEBOOK button shows in Today", nb != null && nb.ButtonShown);
            if (nb == null) yield break;
            nb.Open();
            yield return new WaitForSecondsRealtime(0.5f);
            string first = ranked.Count > 0 ? m.Leads.Leads[ranked[0]].Title.ToUpperInvariant() : "?";
            Check("the notebook opens on the leads, most urgent first", nb.IsOpen && nb.Listed >= ranked.Count && nb.CardText.Split('|').Length > 1 && nb.CardText.Split('|')[1].Contains(first),
                nb.CardText.Replace("\n", " "));
            Check("the notebook holds the prompts back", hud.AnyCard && !new List<string>(hud.PromptLabels).Exists(l => l.Length > 0));
            yield return Shot("today_notebook");
            if (ranked.Count > 0) nb.OpenLead(ranked[0]);
            yield return new WaitForSecondsRealtime(0.5f);
            Check("a lead reads what it means, what could change, where and when", nb.Reading == (ranked.Count > 0 ? ranked[0] : -2)
                && nb.CardText.Contains("What could change") && nb.CardText.Contains("Where and when"), nb.CardText.Replace("\n", " "));
            yield return Shot("today_notebook_lead");
            nb.Close();
            yield return new WaitForSecondsRealtime(0.3f);
            Check("the notebook closes", !nb.IsOpen && !hud.AnyCard);
        }

        private static void Face(StoryStage stage, string personId)
        {
            var m = stage.Match;
            var a = m.Person(personId);
            var at = stage.ToUnity(a.Pos, 1.5f);
            var from = stage.player.position;
            var dir = at - from; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            stage.Respawn(from, Quaternion.LookRotation(dir).eulerAngles.y);
            var cam = stage.playerCamera != null ? stage.playerCamera.transform : null;
            if (cam != null && cam.parent != null) cam.localRotation = Quaternion.Euler(5f, 0f, 0f);
        }

        private void Finish()
        {
            Done = true;
            Result = _failed == 0 ? "PASS" : $"FAIL ({_failed})";
            Log($"{Result}: {_checks.Count - _failed}/{_checks.Count} checks");
            foreach (var c in _checks) Log("  " + c);
            _json.Insert(0, "{").Append("\"result\":\"").Append(Result).Append("\",\"checks\":[");
            for (int i = 0; i < _checks.Count; i++) _json.Append(i > 0 ? "," : "").Append('"').Append(_checks[i].Replace("\"", "'").Replace("\\", "/")).Append('"');
            _json.Append("]}");
            try { File.WriteAllText(Path.Combine(ShotFolder ?? Application.persistentDataPath, "tomorrow_shell.json"), _json.ToString()); }
            catch (IOException e) { Log("could not write the summary: " + e.Message); }
        }
    }
}
