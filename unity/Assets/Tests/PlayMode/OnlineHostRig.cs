using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Text;
using HollowLaws.Game.Sim;
using HollowLaws.Net;
using HollowLaws.Net.Fusion;
using HollowLaws.Net.Loopback;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace HollowLaws.Tests
{
    /// <summary>
    /// A Mac-side host for real-device tests (opt-in: HL_HOST_RIG=1). Creates a real Photon room, writes its code to
    /// logs/online_rig_code.txt, waits for a phone to join (launched with "-online join CODE -online-ready"), starts the
    /// match with a scripted host Warden walking the building, and logs the master's view of every Warden each second to
    /// logs/online_rig_host.txt. HL_HOST_SECONDS sets the match length (default 90).
    /// </summary>
    public class OnlineHostRig
    {
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator HostARoomForAPhone()
        {
            if (Environment.GetEnvironmentVariable("HL_HOST_RIG") != "1") Assert.Ignore("set HL_HOST_RIG=1 to host a room for a phone");
            if (!PhotonOnline.Ready) Assert.Ignore("no Photon App ID synced");
            LogAssert.ignoreFailingMessages = true;
            float seconds = float.TryParse(Environment.GetEnvironmentVariable("HL_HOST_SECONDS"), out var s) ? s : 90f;
            var logs = Path.Combine(Application.dataPath, "..", "..", "logs");
            Directory.CreateDirectory(logs);
            var codeFile = Path.Combine(logs, "online_rig_code.txt");
            File.Delete(codeFile);
            var log = new StringBuilder();

            var session = PhotonOnline.CreateSession(voice: false);
            var driver = new NetMatchDriver(session, SimContent.Load(), new NetMatchSettings
            {
                Who = new NetJoinRequest { PlayerName = "Mac host", PlayerToken = "mac-host-rig", BuildKey = NetVersion.BuildKey(Application.version) },
                NewSeed = () => 4242UL,
            }) { Telemetry = new Tel(log) };
            var warden = new FakeWarden();
            driver.CreateRoom(PhotonOnline.FixedRegion);
            var sw = Stopwatch.StartNew();
            float last = Time.realtimeSinceStartup;
            void Tick()
            {
                float now = Time.realtimeSinceStartup;
                float dt = now - last;
                last = now;
                if (driver.Phase == NetPhase.Playing && driver.Match != null && driver.LocalPlayerId != null)
                    driver.SubmitLocalInput(warden.Next(driver.Match, driver.LocalPlayerId, dt));
                driver.Update(dt);
                if (driver.TakeCorrection(out var d)) warden.Correct(d);
            }
            while (driver.Phase != NetPhase.Lobby && sw.Elapsed.TotalSeconds < 30) { Tick(); yield return null; }
            Assert.AreEqual(NetPhase.Lobby, driver.Phase, "no room");
            File.WriteAllText(codeFile, session.Room.ToString());
            Debug.Log("[Rig] room " + session.Room + " (build key " + NetVersion.BuildKey(Application.version) + ")");
            sw.Restart();
            while (!(driver.Lobby.Count >= 2 && driver.AllReady) && sw.Elapsed.TotalSeconds < 240) { Tick(); yield return null; }
            Assert.IsTrue(driver.Lobby.Count >= 2, "no phone joined");
            driver.StartMatch();
            log.AppendLine($"match started, {driver.Match.Players.Count} wardens; host is {driver.LocalPlayerId}");
            sw.Restart();
            double nextLog = 0;
            while (sw.Elapsed.TotalSeconds < seconds)
            {
                Tick();
                if (sw.Elapsed.TotalSeconds >= nextLog && driver.Match != null)
                {
                    nextLog += 1;
                    var m = driver.Match;
                    var line = new StringBuilder($"t={sw.Elapsed.TotalSeconds:0} tick={m.Tick} entity={m.Entity.State}@{m.Entity.Pos}");
                    foreach (var p in m.Players)
                        line.Append($" | {p.Id}{(p.IsBot ? "(ai)" : "")} {p.Life} {p.Pos} f={p.Facing:0.00}{(p.Away ? " AWAY" : "")}{(p.HiddenIn != null ? " hidden" : "")}");
                    log.AppendLine(line.ToString());
                }
                yield return null;
            }
            File.WriteAllText(Path.Combine(logs, "online_rig_host.txt"), log.ToString());
            driver.Leave();
            driver.Dispose();
        }

        private sealed class Tel : INetTelemetry
        {
            private readonly StringBuilder _log;
            public Tel(StringBuilder log) { _log = log; }
            public void NetEvent(string kind, string detail) { _log.AppendLine($"[net] {kind}: {detail}"); Debug.Log($"[Rig] {kind}: {detail}"); }
        }
    }
}
