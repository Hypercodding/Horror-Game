using System.Collections;
using System.Linq;
using HollowLaws.Game.Perf;
using HollowLaws.Game.Sim;
using HollowLaws.Sim;
using UnityEngine;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// Test only (-casetest, device builds): plays a whole case so the loop can be checked on a phone without a human.
    /// Walks (teleports) to every clue and reads it through the same command a player's tap sends, marks the true Laws
    /// (the hidden one after its reveal: director.casetest reveals at 40 s), fetches the binding items, binds her at the
    /// lair and runs for the exit. The player is made invulnerable for the run. Logs "[CaseTest]" lines and saves a
    /// screenshot per stage to the app's files folder (adb pull). Never active in a normal launch.
    /// </summary>
    public sealed class CaseTestDriver : MonoBehaviour
    {
        public SimRunner runner;
        public LocalPlayerFeed player;

        private int _shot;

        private void Start()
        {
            if (LaunchOptions.Has("-tour") && runner != null) { StartCoroutine(Tour()); return; }
            if (LaunchOptions.Has("-readtest") && runner != null) { StartCoroutine(ReadTest()); return; }
            if (!LaunchOptions.Has("-casetest") || runner == null) { enabled = false; return; }
            runner.Configure("map.saltmarsh_slice", new string[0], 1, 0, 7UL, "director.casetest");
            runner.Restart(7UL);
            StartCoroutine(Run());
        }

        private void Log(string s) => Debug.Log("[CaseTest] " + s);

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string file = $"casetest_{++_shot:00}_{name}.png";
            ScreenCapture.CaptureScreenshot(file);
            Log("shot " + file);
            yield return new WaitForSeconds(0.3f);
        }

        private void Go(HollowLaws.Sim.World.Room room, float dx = 0f, float dy = 0f, float yaw = 0f)
        {
            var c = room.Center;
            var target = new HollowLaws.Sim.Core.Vec2(c.X + dx, c.Y + dy, c.Floor);
            player.Respawn(SimSpace.ToUnity(target) + Vector3.up * 0.05f, yaw);
            // the sim walks a human at most at sprint speed: put the sim's player there too (test only)
            runner.Queue(x => { var p = x.PlayerById(runner.LocalPlayerId); p.Pos = p.PrevPos = target; });
        }

/// <summary>-tour: stand in each room (by a wall, looking across it) and take a picture; she is kept off you.</summary>
        private IEnumerator Tour()
        {
            yield return new WaitForSeconds(2f);
            var m = runner.Match;
            runner.Queue(x => x.PlayerById(runner.LocalPlayerId).Invulnerable = true);
            foreach (var room in m.Map.Rooms)
            {
                if (room.Id == "room.stairwell") continue;
                Go(room, -room.W * 0.38f, -room.D * 0.38f, 45f);
                yield return new WaitForSeconds(1.5f);
                yield return Shot("tour_" + room.Id.Replace("room.", ""));
            }
            Log("tour done");
        }

/// <summary>-readtest: stand 1.8 m from the first clue, looking at it, and wait (the tap comes from adb).</summary>
        private IEnumerator ReadTest()
        {
            yield return new WaitForSeconds(2f);
            runner.Queue(x => x.PlayerById(runner.LocalPlayerId).Invulnerable = true);
            var view = FindAnyObjectByType<CaseView>();
            yield return new WaitForSeconds(0.5f);
            if (view == null || !view.TryFirstClue(out var at)) { Log("no clue"); yield break; }
            var m = runner.Match;
            var room = m.RoomOf(SimSpace.ToSim(at));
            var dir = SimSpace.ToUnity(room.Center) - at; dir.y = 0f; dir.Normalize();
            var stand = at + dir * 1.8f; stand.y = at.y - 0.25f + 0.05f;
            float yaw = Quaternion.LookRotation(-dir).eulerAngles.y;
            player.Respawn(stand, yaw);
            var target = SimSpace.ToSim(stand);
            runner.Queue(x => { var p = x.PlayerById(runner.LocalPlayerId); p.Pos = p.PrevPos = target; });
            var cam = Camera.main.transform;
            for (float t = 0; t < 1f; t += Time.deltaTime) { cam.localRotation = Quaternion.Euler(28f, 0f, 0f); yield return null; }
            Log("in front of a clue: tap READ now");
        }

        private IEnumerator Run()
        {
            yield return new WaitForSeconds(2f);
            var m = runner.Match;
            runner.Queue(x => x.PlayerById(runner.LocalPlayerId).Invulnerable = true);
            Log($"case: laws {string.Join(", ", m.Laws.Select(l => l.Def.Id + (l.IsHidden ? "(hidden)" : "")))}; lair {m.LairRoomId}; clues {m.Clues.Count}; items {m.Components.Count}");
            yield return Shot("start");

            // 1. read every clue that is out (as a player would: stand in the room, tap READ)
            for (int i = 0; i < m.Clues.Count; i++)
            {
                var c = m.Clues[i];
                if (c.NeedsWitness || !c.AvailableFromStart || c.Found) continue;
                Go(m.Map.Room(c.RoomId));
                yield return new WaitForSeconds(0.6f);
                int index = i;
                runner.Queue(x => x.Inspect(runner.LocalPlayerId, index));
                yield return new WaitForSeconds(1.2f);
                if (_shot < 4) yield return Shot("clue_" + c.Clue.Type);
                Log($"read {c.Clue.Id} in {c.RoomId}: found={c.Found}");
            }

            // 2. mark the visible Laws; wait for the hidden one's sign, read its clues, mark it
            foreach (var l in m.Laws.Where(l => !l.IsHidden)) { string id = l.Def.Id; runner.Queue(x => x.MarkLaw(id, runner.LocalPlayerId)); }
            yield return new WaitForSeconds(1f);
            Log($"marked {m.MarkedLaws.Count}/{m.Laws.Count}; waiting for the hidden Law's reveal");
            while (!m.HiddenLawRevealed) yield return null;
            for (int i = 0; i < m.Clues.Count; i++)
            {
                var c = m.Clues[i];
                if (c.NeedsWitness || c.Found) continue;
                Go(m.Map.Room(c.RoomId));
                yield return new WaitForSeconds(0.6f);
                int index = i;
                runner.Queue(x => x.Inspect(runner.LocalPlayerId, index));
                yield return new WaitForSeconds(0.8f);
            }
            foreach (var l in m.Laws) { string id = l.Def.Id; runner.Queue(x => x.MarkLaw(id, runner.LocalPlayerId)); }
            yield return new WaitForSeconds(1f);
            Log($"marked {m.MarkedLaws.Count}/{m.Laws.Count}, wrong {m.WrongMarks}");

            // 3. the binding items, then the lair
            foreach (var comp in m.Components)
            {
                Go(m.Map.Room(comp.RoomId));
                yield return new WaitForSeconds(1.2f);
                Log($"{comp.ItemId}: carried by {comp.CarriedBy ?? "nobody"}");
            }
            Go(m.Map.Room(m.LairRoomId), 0.5f, 0.5f);
            yield return new WaitForSeconds(2.5f);
            yield return Shot("lair");
            Log($"anchor {m.AnchorFound}; delivered {m.Components.Count(c => c.Delivered)}/{m.Components.Count}; binding started {m.BindingStarted}");
            float until = Time.time + 60f;
            while (!m.Entity.Bound && Time.time < until)
            {
                if (m.BindingStarted && _shot < 7 && m.BindStep >= 1) yield return Shot("binding");
                yield return null;
            }
            Log($"bound {m.Entity.Bound} (step {m.BindStep}/{Match.BindSteps})");
            yield return Shot("bound");

            // 4. out
            Go(m.Map.Escape);
            yield return new WaitForSeconds(2.5f);
            Log($"escaped {m.Escapes}; outcome {m.Outcome}");
            yield return Shot("end");
        }
    }
}
