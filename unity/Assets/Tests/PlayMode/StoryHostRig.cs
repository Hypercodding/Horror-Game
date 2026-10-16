using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Text;
using HollowLaws.Game.Sim;
using HollowLaws.Net;
using HollowLaws.Net.Fusion;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace HollowLaws.Tests
{
    /// <summary>
    /// A Mac-side host for the Tomorrow's Files online check (opt-in: HL_STORY_HOST_RIG=1; research/31 P3 "online with 2
    /// players"). Creates a real Photon room, picks TOMORROW'S FILES · CASE 1 · TOMORROW in the lobby, writes the code to
    /// logs/story_rig_code.txt, waits for a phone ("-online join CODE -online-ready"), starts the stage, stands in the lobby
    /// for HL_STORY_SECONDS (default 40) logging the master's view each second, then leaves the scene for the crew (the
    /// stage ends, both phones get the host's case save and go home), waits for the room to return to its lobby on the
    /// next stage (Today), starts Today and runs it HL_STORY_TODAY_SECONDS (default 30). Log: logs/story_rig_host.txt.
    /// </summary>
    public class StoryHostRig
    {
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator HostAStoryRoomForAPhone()
        {
            if (Environment.GetEnvironmentVariable("HL_STORY_HOST_RIG") != "1") Assert.Ignore("set HL_STORY_HOST_RIG=1 to host a story room for a phone");
            if (!PhotonOnline.Ready) Assert.Ignore("no Photon App ID synced");
            LogAssert.ignoreFailingMessages = true;
            float tomorrowSeconds = float.TryParse(Environment.GetEnvironmentVariable("HL_STORY_SECONDS"), out var s) ? s : 40f;
            float todaySeconds = float.TryParse(Environment.GetEnvironmentVariable("HL_STORY_TODAY_SECONDS"), out var s2) ? s2 : 30f;
            var logs = Path.Combine(Application.dataPath, "..", "..", "logs");
            Directory.CreateDirectory(logs);
            var codeFile = Path.Combine(logs, "story_rig_code.txt");
            File.Delete(codeFile);
            var log = new StringBuilder();
            const string Case = "scenario.case1_kitchen_2b";

            var session = PhotonOnline.CreateSession(voice: false);
            var driver = new NetMatchDriver(session, SimContent.Load(), new NetMatchSettings
            {
                Who = new NetJoinRequest { PlayerName = "Mac host", PlayerToken = "mac-story-rig", BuildKey = NetVersion.BuildKey(Application.version) },
                NewSeed = () => 777UL,
            }) { Telemetry = new Tel(log) };
            CaseProgress hostSave = null;
            driver.StoryProgressOf = id => hostSave;
            driver.StoryEnded += p => { hostSave = p.Clone(); log.AppendLine($"stage end: {p.Stage}, {p.Clues.Count} clues, outcome {p.OutcomeId ?? "-"}"); };
            driver.CreateRoom(PhotonOnline.FixedRegion);
            var sw = Stopwatch.StartNew();
            float last = Time.realtimeSinceStartup;
            Vec2 stand = default;
            void Tick()
            {
                float now = Time.realtimeSinceStartup;
                float dt = now - last;
                last = now;
                if (driver.Phase == NetPhase.Playing && driver.Story != null)
                    driver.SubmitLocalInput(new PlayerInput { Pos = stand, Facing = 1.57f });
                driver.Update(dt);
            }
            while (driver.Phase != NetPhase.Lobby && sw.Elapsed.TotalSeconds < 30) { Tick(); yield return null; }
            Assert.AreEqual(NetPhase.Lobby, driver.Phase, "no room");
            driver.SetMode(RoomMode.Story(Case, 1, Stage.Tomorrow));
            File.WriteAllText(codeFile, session.Room.ToString());
            Debug.Log("[Rig] story room " + session.Room + " mode " + driver.Mode.Label);
            sw.Restart();
            while (!(driver.Lobby.Count >= 2 && driver.AllReady) && sw.Elapsed.TotalSeconds < 300) { Tick(); yield return null; }
            Assert.IsTrue(driver.Lobby.Count >= 2, "no phone joined");
            sw.Restart();
            while (sw.Elapsed.TotalSeconds < 4) { Tick(); yield return null; }      // the phone's lobby shows the mode a moment

            // ---- Tomorrow
            driver.StartMatch();
            Assert.IsNotNull(driver.Story);
            stand = driver.Story.Map.Room("room.lobby").Center;
            log.AppendLine($"Tomorrow started: {driver.Slots.Count} wardens; host is {driver.LocalPlayerId}");
            yield return Run(driver, Tick, tomorrowSeconds, log);
            driver.SendStoryCommand(new StoryCommand(StoryCommandKind.LeaveScene, "p1"));
            sw.Restart();
            while (!driver.Story.Finished && sw.Elapsed.TotalSeconds < 120)
            {
                // the crew must all be in the lobby: ask again each second (the phone may be walking back)
                if (sw.Elapsed.TotalSeconds % 1.0 < 0.02) driver.SendStoryCommand(new StoryCommand(StoryCommandKind.LeaveScene, "p1"));
                Tick();
                yield return null;
            }
            log.AppendLine($"Tomorrow finished: {driver.Story.Finished} after {sw.Elapsed.TotalSeconds:0} s more");
            sw.Restart();
            while (driver.Phase != NetPhase.Lobby && sw.Elapsed.TotalSeconds < 15) { Tick(); yield return null; }
            log.AppendLine($"back in the lobby: {driver.Phase}, next {driver.Mode.Label}");
            Assert.AreEqual(Stage.Today, driver.Mode.Stage);

            // ---- Today (the phone taps READY again after its office shows the evidence: -online-ready does it)
            sw.Restart();
            while (!(driver.Lobby.Count >= 2 && driver.AllReady) && sw.Elapsed.TotalSeconds < 180) { Tick(); yield return null; }
            log.AppendLine($"lobby ready again: {driver.Lobby.Count} in, all ready {driver.AllReady}");
            if (driver.AllReady && driver.Lobby.Count >= 2)
            {
                driver.StartMatch();
                stand = driver.Story.Map.Room("room.lobby").Center;
                log.AppendLine($"Today started at {driver.Story.Clock}, {driver.Story.Progress.Clues.Count} clues known");
                yield return Run(driver, Tick, todaySeconds, log);
            }
            File.WriteAllText(Path.Combine(logs, "story_rig_host.txt"), log.ToString());
            driver.Leave();
            driver.Dispose();
        }

        private static IEnumerator Run(NetMatchDriver driver, Action tick, float seconds, StringBuilder log)
        {
            var sw = Stopwatch.StartNew();
            double nextLog = 0;
            int events = 0;
            while (sw.Elapsed.TotalSeconds < seconds)
            {
                tick();
                var m = driver.Story;
                if (sw.Elapsed.TotalSeconds >= nextLog && m != null)
                {
                    nextLog += 1;
                    var line = new StringBuilder($"t={sw.Elapsed.TotalSeconds:0} {m.Stage} {m.Clock} tick={m.Tick} frame={driver.LastStoryFrameBytes}B");
                    if (m.Tomorrow != null)
                    {
                        line.Append($" echo={m.Tomorrow.Entity.State}@{m.Tomorrow.Entity.Pos} clues={m.Progress.Clues.Count}");
                        foreach (var p in m.Tomorrow.Players) line.Append($" | {p.Id} {p.Life} {p.Pos} room={m.Tomorrow.RoomOf(p.Pos).Id}");
                    }
                    else
                    {
                        foreach (var p in m.Players) line.Append($" | {p.Id} {p.Pos} room={m.RoomIdOf(p.Pos)}");
                        line.Append($" | flags={m.Flags.Count} done={m.Done.Count}");
                    }
                    for (; events < driver.StoryEvents.Count; events++)
                    {
                        var e = driver.StoryEvents[events];
                        line.Append($"\n    ev {e.Tick} {e.Kind} {e.Actor} {e.Detail}");
                    }
                    log.AppendLine(line.ToString());
                }
                yield return null;
            }
        }

        private sealed class Tel : INetTelemetry
        {
            private readonly StringBuilder _log;
            public Tel(StringBuilder log) { _log = log; }
            public void NetEvent(string kind, string detail) { _log.AppendLine($"[net] {kind}: {detail}"); Debug.Log($"[Rig] {kind}: {detail}"); }
        }
    }
}
