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
            if (LaunchOptions.Has("-hidetest") && runner != null) { StartCoroutine(HideTest()); return; }
            if (LaunchOptions.Has("-inspecttest") && runner != null) { StartCoroutine(InspectTest()); return; }
            if (LaunchOptions.Has("-stairtest") && runner != null) { StartCoroutine(StairTest()); return; }
            if (LaunchOptions.Has("-endtest") && runner != null) { StartCoroutine(EndTest()); return; }
            if (LaunchOptions.Has("-takentest") && runner != null) { StartCoroutine(TakenTest()); return; }
            if (LaunchOptions.Has("-countertest") && runner != null) { StartCoroutine(CounterTest()); return; }
            if (LaunchOptions.Has("-teamtest") && runner != null) { StartCoroutine(TeamTest()); return; }
            if (LaunchOptions.Has("-tutorialtest") && runner != null) { StartCoroutine(TutorialTest()); return; }
            if (LaunchOptions.Has("-looktest") && runner != null) { StartCoroutine(LookTest()); return; }
            if (LaunchOptions.Has("-reportshots") && runner != null) { StartCoroutine(ReportShots()); return; }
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

/// <summary>-inspecttest: hold up one clue of each kind, front and back, and take a picture of each.</summary>
        private IEnumerator InspectTest()
        {
            yield return new WaitForSeconds(2f);
            runner.Queue(x => x.PlayerById(runner.LocalPlayerId).Invulnerable = true);
            var inspect = FindAnyObjectByType<ClueInspect>();
            var m = runner.Match;
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var c in m.Clues)
            {
                if (inspect == null || c.NeedsWitness || !seen.Add(c.Clue.Type)) continue;
                inspect.Show(c, m.Map.Room(c.RoomId).Def.Name, m.Content.Laws.TryGetValue(c.LawId, out var law) ? law.TestHint : null);
                yield return new WaitForSeconds(c.Clue.Type == "recording" || c.Clue.Type == "radio" ? 4f : 1.2f);
                yield return Shot("inspect_" + c.Clue.Type);
                inspect.TurnOver();
                yield return new WaitForSeconds(0.8f);
                yield return Shot("inspect_" + c.Clue.Type + "_back");
                inspect.Close();
            }
            Log("inspect done: " + string.Join(", ", seen));
        }

/// <summary>-stairtest: walk up the ward stair through the character controller (steps, slope, landing, as a thumb
        /// would), then look ahead, right, left and back down from the top (owner: "when I go up and look right it is
        /// glitchy").</summary>
        private IEnumerator StairTest()
        {
            yield return new WaitForSeconds(2f);
            runner.Queue(x => x.PlayerById(runner.LocalPlayerId).Invulnerable = true);
            var body = player.transform;
            var cc = body.GetComponent<CharacterController>();
            float midX = (HollowLaws.Game.Presentation.SaltmarshStairs.X0 + HollowLaws.Game.Presentation.SaltmarshStairs.X1) / 2f;
            var foot = SimSpace.ToUnity(new HollowLaws.Sim.Core.Vec2(midX, 1.9f, 0));
            var head = SimSpace.ToUnity(new HollowLaws.Sim.Core.Vec2(midX, 9.4f, 1));
            player.Respawn(foot + Vector3.up * 0.05f, Quaternion.LookRotation(head - foot, Vector3.up).eulerAngles.y);
            Camera.main.transform.localRotation = Quaternion.identity;
            yield return new WaitForSeconds(1f);
            yield return Shot("stair_foot");
            float vy = 0f; bool mid = false;
            for (float t = 0f; t < 12f; t += Time.deltaTime)
            {
                var flat = head - body.position; flat.y = 0f;
                if (flat.magnitude < 0.15f) break;
                vy = cc.isGrounded ? -1f : vy - 9.81f * Time.deltaTime;
                cc.Move(flat.normalized * 1.6f * Time.deltaTime + Vector3.up * vy * Time.deltaTime);
                if (!mid && body.position.y > foot.y + 2f) { mid = true; yield return Shot("stair_mid"); }
                yield return null;
            }
            Log($"stair: reached y={body.position.y:0.00} (landing {head.y:0.00}) at {body.position}");
            yield return new WaitForSeconds(0.5f);
            var me = runner.Match.PlayerById(runner.LocalPlayerId);
            Log($"stair: sim floor {me.Pos.Floor}, room {runner.Match.RoomOf(me.Pos).Id}");
            float baseYaw = body.eulerAngles.y;
            foreach (var (name, yaw) in new[] { ("ahead", 0f), ("right", 90f), ("left", -90f), ("down", 180f) })
            {
                body.rotation = Quaternion.Euler(0f, baseYaw + yaw, 0f);
                Camera.main.transform.localRotation = Quaternion.Euler(name == "down" ? 30f : 0f, 0f, 0f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot("stair_top_" + name);
            }
            // upstairs actions (owner: READ and HIDE did nothing on the first floor): hide in the upper ward's first spot
            foreach (var room in runner.Match.Map.Rooms)
            {
                if (room.Floor != 1 || room.Def.Hides.Count == 0) continue;
                var h = room.Def.Hides[0];
                var at = new HollowLaws.Sim.Core.Vec2(h.Pos[0] + 1.1f, h.Pos[1], 1);
                player.Respawn(SimSpace.ToUnity(at) + Vector3.up * 0.05f, 0f);
                runner.Queue(x => { var p = x.PlayerById(runner.LocalPlayerId); p.Pos = p.PrevPos = at; });   // a teleport, not a walk
                yield return new WaitForSeconds(1f);
                string id = h.Id;
                runner.Queue(x => Log($"stair: upstairs hide {id}: {(x.Hide(runner.LocalPlayerId, id) ? "hidden" : "REFUSED")} (sim floor {x.PlayerById(runner.LocalPlayerId).Pos.Floor})"));
                yield return new WaitForSeconds(1f);
                yield return Shot("upstairs_hidden");
                runner.Queue(x => x.Unhide(runner.LocalPlayerId));
                break;
            }
            Log("stair done");
        }

/// <summary>-endtest: the end screen comes up (TAKEN); the taps on TRY AGAIN / OFFICE come from adb (owner: both
        /// just kept loading).</summary>
        private static bool _endShown;

        private IEnumerator EndTest()
        {
            if (_endShown) { Log("end: the next case is playing"); yield break; }   // once per run: TRY AGAIN must show a live case
            _endShown = true;
            yield return new WaitForSeconds(3f);
            var end = FindAnyObjectByType<CaseEnd>();
            if (end == null) { Log("end: no CaseEnd"); yield break; }
            end.TestShow();
            Log("end: shown, tap a button now");
        }

/// <summary>-takentest: no wake-ups left, put in front of her: the real capture, then the TAKEN screen (the taps come
        /// from adb). Only once per app run, so the next case after TRY AGAIN plays normally.</summary>
        private static bool _takenDone;

        private IEnumerator TakenTest()
        {
            if (_takenDone) yield break;
            _takenDone = true;
            yield return new WaitForSeconds(3f);
            var m = runner.Match;
            var e = m.Entity.Pos;
            var at = new HollowLaws.Sim.Core.Vec2(e.X + 1.2f, e.Y, e.Floor);
            player.Respawn(SimSpace.ToUnity(at) + Vector3.up * 0.05f, Quaternion.LookRotation(SimSpace.ToUnity(e) - SimSpace.ToUnity(at)).eulerAngles.y);
            runner.Queue(x =>
            {
                var p = x.PlayerById(runner.LocalPlayerId);
                p.WakeUpsLeft = 0; p.Invulnerable = false; p.Pos = p.PrevPos = at;
                x.Entity.TargetId = p.Id;
            });
            Log("taken: standing in front of her");
            for (float t = 0; t < 120f && !CaseEndShown(); t += 0.5f) yield return new WaitForSeconds(0.5f);
            Log("taken: end screen " + (CaseEndShown() ? "shown" : "NOT shown"));
        }

        private static bool CaseEndShown() { var end = FindAnyObjectByType<CaseEnd>(); return end != null && end.Shown; }

/// <summary>-countertest: a Warden's counters, one after another, with a picture of each (salt from the bin, a line
        /// across the ward door, the bell, the office candles, a valve and its running water). She is kept off you.</summary>
        private IEnumerator CounterTest()
        {
            yield return new WaitForSeconds(2f);
            runner.Queue(x => { x.PlayerById(runner.LocalPlayerId).Invulnerable = true; x.Entity.HoldPosition = true; });
            yield return Act(25.6f, 12.8f, 0, -90f, 20f, "bin", "salt_take", "room.linen_store");
            yield return Act(28f, 12.6f, 0, 180f, 40f, "saltline", "salt", "door.ward_linen");
            yield return Act(14.5f, 12.2f, 0, 0f, 0f, "bell", "bell", "room.rotunda");
            yield return Act(44.3f, 4.7f, 1, 180f, 25f, "candles", "candles", "room.matron_office");
            yield return Act(8.6f, 18.6f, 0, 60f, 25f, "valve", "valve", "valve.channel_north");
            yield return Look(7.6f, 17f, 0, 90f, 30f, "water");
            Log("counters done");
        }

        private IEnumerator Look(float x, float y, int floor, float yaw, float pitch, string shot)
        {
            var at = new HollowLaws.Sim.Core.Vec2(x, y, floor);
            player.Respawn(SimSpace.ToUnity(at) + Vector3.up * 0.05f, yaw);
            runner.Queue(m => { var p = m.PlayerById(runner.LocalPlayerId); p.Pos = p.PrevPos = at; });
            var cam = Camera.main.transform;
            for (float t = 0; t < 1.2f; t += Time.deltaTime) { cam.localRotation = Quaternion.Euler(pitch, 0f, 0f); yield return null; }
            yield return Shot("counter_" + shot);
        }

        private IEnumerator Act(float x, float y, int floor, float yaw, float pitch, string shot, string kind, string target)
        {
            var at = new HollowLaws.Sim.Core.Vec2(x, y, floor);
            player.Respawn(SimSpace.ToUnity(at) + Vector3.up * 0.05f, yaw);
            runner.Queue(m => { var p = m.PlayerById(runner.LocalPlayerId); p.Pos = p.PrevPos = at; });
            var cam = Camera.main.transform;
            for (float t = 0; t < 1.2f; t += Time.deltaTime) { cam.localRotation = Quaternion.Euler(pitch, 0f, 0f); yield return null; }
            yield return Shot("counter_" + shot + "_before");
            string me = runner.LocalPlayerId;
            runner.Queue(m => Log($"counter {kind} {target}: {(m.UseCounter(me, kind, target) ? "done" : "REFUSED")}"));
            for (float t = 0; t < 2.2f; t += Time.deltaTime) { cam.localRotation = Quaternion.Euler(pitch, 0f, 0f); yield return null; }
            yield return Shot("counter_" + shot + "_after");
        }

/// <summary>-teamtest (with -team): watch the night shift work; every 6 s turn to the nearest warden and take a picture.</summary>
        private static bool TryStandNear(HollowLaws.Sim.Match m, HollowLaws.Sim.Core.Vec2 target, out HollowLaws.Sim.Core.Vec2 spot)
        {
            spot = target;
            var room = m.RoomOf(target);
            if (room == null) return false;
            const float margin = 0.9f;
            for (float r = 4f; r >= 2f; r -= 0.5f)
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Mathf.PI / 6f;
                    var p = new HollowLaws.Sim.Core.Vec2(target.X + Mathf.Cos(a) * r, target.Y + Mathf.Sin(a) * r, target.Floor);
                    if (p.X < room.X + margin || p.X > room.X + room.W - margin || p.Y < room.Y + margin || p.Y > room.Y + room.D - margin) continue;
                    if (m.Map.Blocked(p)) continue;
                    spot = p;
                    return true;
                }
            return false;
        }

        private IEnumerator TeamTest()
        {
            yield return new WaitForSeconds(2f);
            runner.Queue(x => x.PlayerById(runner.LocalPlayerId).Invulnerable = true);
            for (int i = 0; i < 6; i++)
            {
                yield return new WaitForSeconds(6f);
                var m = runner.Match;
                var me = m.PlayerById(runner.LocalPlayerId);
                HollowLaws.Sim.Model.Player near = null;
                foreach (var o in m.Players) if (o.IsBot && o.Active && o.HiddenIn == null && (near == null || HollowLaws.Sim.Core.Vec2.Distance(o.Pos, me.Pos) < HollowLaws.Sim.Core.Vec2.Distance(near.Pos, me.Pos))) near = o;
                if (near != null)
                {
                    // stand a few metres from them, looking at them, always well inside their room and clear of furniture
                    // (the old "4 m straight behind" could land past a wall: the shot then showed the void, not the game)
                    if (TryStandNear(m, near.Pos, out var simAt))
                    {
                        var at = SimSpace.ToUnity(simAt);
                        player.Respawn(at + Vector3.up * 0.05f, Quaternion.LookRotation(SimSpace.ToUnity(near.Pos) - at).eulerAngles.y);
                        runner.Queue(x => { var p = x.PlayerById(runner.LocalPlayerId); p.Pos = p.PrevPos = simAt; });
                    }
                    Log($"team: {HollowLaws.Game.Presentation.TeammateView.NameOf(m, near.Id)} in {m.RoomOf(near.Pos).Id} ({near.Life})");
                }
                if (i == 3 && near != null)
                {
                    // a teammate goes down: the red marker through walls, the radio call, someone runs to them
                    string id = near.Id;
                    runner.Queue(x => { var b = x.PlayerById(id); b.Invulnerable = false; x.HitPlayer(b, "down"); });
                    yield return new WaitForSeconds(0.8f);
                    var meU = SimSpace.ToUnity(me.Pos);
                    player.Respawn(meU + Vector3.up * 0.05f, SimSpace.FacingToYaw(near.Facing) + 180f);    // turned away: the edge arrow
                    yield return new WaitForSeconds(0.6f);
                    yield return Shot("team_downed_away");
                    player.Respawn(meU + Vector3.up * 0.05f, Quaternion.LookRotation(SimSpace.ToUnity(near.Pos) - meU).eulerAngles.y);
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot("team_downed_marker");
                    // stand over them: the revive prompt and its ring (bots are held back so you are the one helping)
                    var beside = new HollowLaws.Sim.Core.Vec2(near.Pos.X + 0.9f, near.Pos.Y, near.Pos.Floor);
                    player.Respawn(SimSpace.ToUnity(beside) + Vector3.up * 0.05f, Quaternion.LookRotation(SimSpace.ToUnity(near.Pos) - SimSpace.ToUnity(beside)).eulerAngles.y);
                    runner.Queue(x => { var p = x.PlayerById(runner.LocalPlayerId); p.Pos = p.PrevPos = beside; });
                    for (float t = 0; t < 2f; t += Time.deltaTime) { Camera.main.transform.localRotation = Quaternion.Euler(35f, 0f, 0f); yield return null; }
                    yield return Shot("team_reviving");
                }
                yield return new WaitForSeconds(0.6f);
                yield return Shot("team_" + i);
            }
            Log($"team done; sideways slide {HollowLaws.Game.Presentation.TeammateView.SlideRatio:0.000} m per metre walked");
        }

/// <summary>-tutorial -tutorialtest: play the tutorial through, one step at a time, with a picture of each card.</summary>
        private IEnumerator TutorialTest()
        {
            yield return new WaitForSeconds(2.5f);
            string me = runner.LocalPlayerId;
            runner.Queue(x => x.PlayerById(me).Invulnerable = true);
            var m = runner.Match;
            var view = FindAnyObjectByType<CaseView>();
            yield return Shot("tut_01_move");
            HollowLaws.Sim.Core.Vec2 Sim(Vector3 u) => SimSpace.ToSim(u);
            IEnumerator Tp(Vector3 at, float yaw = 0f)
            {
                var s = Sim(at);
                player.Respawn(at + Vector3.up * 0.05f, yaw);
                runner.Queue(x => { var p = x.PlayerById(me); p.Pos = p.PrevPos = s; });
                yield return new WaitForSeconds(1.2f);
            }
            var e = m.Map.Entry.Center;
            yield return Tp(SimSpace.ToUnity(new HollowLaws.Sim.Core.Vec2(e.X + 4f, e.Y, e.Floor)), 90f);
            yield return Shot("tut_02_rotunda");
            yield return Tp(SimSpace.ToUnity(m.Map.Room("room.rotunda").Center));
            yield return Shot("tut_03_read");
            int clue = m.Clues.FindIndex(c => c.LawId == TutorialGuide.Law && !c.NeedsWitness && c.AvailableFromStart);
            if (clue >= 0)
            {
                yield return Tp(SimSpace.ToUnity(m.Map.Room(m.Clues[clue].RoomId).Center));
                runner.Queue(x => x.Inspect(me, clue));
                yield return new WaitForSeconds(2f);
                FindAnyObjectByType<ClueInspect>()?.Close();
            }
            yield return Shot("tut_04_mark");
            runner.Queue(x => x.MarkLaw(TutorialGuide.Law, me));
            yield return new WaitForSeconds(1.5f);
            yield return Shot("tut_05_salt");
            // the player opens the case panel: the tutorial card moves beside it, nothing covers the controls (HUD QA)
            var tutPanels = FindAnyObjectByType<HollowLaws.Game.Player.HudPanels>();
            if (tutPanels != null)
            {
                tutPanels.TogglePanel();
                yield return new WaitForSeconds(0.8f);
                Log($"tutorial panel open: {tutPanels.PanelRect}, NEXT heading shown {tutPanels.NextHeadingShown}");
                yield return Shot("tut_05b_panel_open");
                tutPanels.TogglePanel();
                yield return new WaitForSeconds(0.6f);
            }
            yield return Tp(SimSpace.ToUnity(m.Map.Room("room.linen_store").Center), -90f);
            runner.Queue(x => x.UseCounter(me, "salt_take"));
            yield return new WaitForSeconds(1.5f);
            yield return Shot("tut_06_pour");
            var door = System.Linq.Enumerable.First(m.Map.Doors, d => d.Id == "door.ward_linen");
            yield return Tp(SimSpace.ToUnity(door.PointIn(door.A)), 180f);
            runner.Queue(x => x.UseCounter(me, "salt", door.Id));
            yield return new WaitForSeconds(1.5f);
            yield return Shot("tut_07_hide");
            HollowLaws.Sim.World.Room hroom = null; HollowLaws.Sim.Data.HideDef hide = null;
            foreach (var r in m.Map.Rooms) foreach (var h in r.Def.Hides) if (hide == null && h.Type == "closet") { hide = h; hroom = r; }
            if (hide != null)
            {
                yield return Tp(SimSpace.ToUnity(new HollowLaws.Sim.Core.Vec2(hide.Pos[0], hide.Pos[1], hroom.Floor)));
                string hid = hide.Id;
                runner.Queue(x => x.Hide(me, hid));
                yield return new WaitForSeconds(2f);
                yield return Shot("tut_08_leave");
                runner.Queue(x => x.Unhide(me));
                yield return new WaitForSeconds(1.5f);
            }
            yield return Shot("tut_09_item");
            var comp = m.Components.Count > 0 ? m.Components[0] : null;
            if (comp != null)
            {
                yield return Tp(SimSpace.ToUnity(m.Map.Room(comp.RoomId).Center));
                for (float t = 0; t < 4f && comp.CarriedBy == null; t += 0.5f) yield return new WaitForSeconds(0.5f);
            }
            yield return Shot("tut_10_lair");
            yield return Tp(SimSpace.ToUnity(m.Map.Room(m.LairRoomId).Center));
            for (float t = 0; t < 60f && !m.Entity.Bound; t += 0.5f) yield return new WaitForSeconds(0.5f);
            Log($"tutorial: carried={comp?.CarriedBy} delivered={comp?.Delivered} bound={m.Entity.Bound}");
            yield return Shot("tut_11_escape");
            yield return Tp(SimSpace.ToUnity(m.Map.Escape.Center));
            yield return new WaitForSeconds(3f);
            yield return Shot("tut_12_end");
            Log("tutorial done");
        }

/// <summary>-looktest: the same view of the reception rotunda at three brightness settings and on every quality tier,
        /// then the objectives list at the start and after it has cleared away.</summary>
        private IEnumerator LookTest()
        {
            yield return new WaitForSeconds(1.5f);
            yield return Shot("look_objectives_start");
            runner.Queue(x => { x.PlayerById(runner.LocalPlayerId).Invulnerable = true; x.Entity.HoldPosition = true; });
            var m = runner.Match;
            var c = m.Map.Room("room.rotunda").Center;
            var at = new HollowLaws.Sim.Core.Vec2(c.X - 5f, c.Y + 3f, c.Floor);
            player.Respawn(SimSpace.ToUnity(at) + Vector3.up * 0.05f, 110f);
            runner.Queue(x => { var p = x.PlayerById(runner.LocalPlayerId); p.Pos = p.PrevPos = at; });
            var cam = Camera.main.transform;
            for (float t = 0; t < 1f; t += Time.deltaTime) { cam.localRotation = Quaternion.Euler(-4f, 0f, 0f); yield return null; }
            foreach (var b in new[] { -1f, 0f, 1.5f })
            {
                HollowLaws.Game.Presentation.PlayerBrightness.Apply(b);
                for (float t = 0; t < 0.6f; t += Time.deltaTime) { cam.localRotation = Quaternion.Euler(-4f, 0f, 0f); yield return null; }
                var stack = UnityEngine.Rendering.VolumeManager.instance.stack.GetComponent<UnityEngine.Rendering.Universal.ColorAdjustments>();
                Log($"brightness {b:+0.0;-0.0}: rendered exposure {stack.postExposure.value:0.00}");
                yield return Shot("look_brightness_" + b.ToString("+0.0;-0.0", System.Globalization.CultureInfo.InvariantCulture));
            }
            HollowLaws.Game.Presentation.PlayerBrightness.Apply(0f);
            for (int tier = 0; tier < QualitySettings.names.Length; tier++)
            {
                QualitySettings.SetQualityLevel(tier, true);
                HollowLaws.Game.Presentation.TierLightBudget.ReapplyAll();
                for (float t = 0; t < 1.2f; t += Time.deltaTime) { cam.localRotation = Quaternion.Euler(-4f, 0f, 0f); yield return null; }
                yield return Shot("look_tier_" + tier + "_" + QualitySettings.names[tier]);
            }
            yield return new WaitForSeconds(Mathf.Max(0f, 22f - Time.timeSinceLevelLoad));
            yield return Shot("look_objectives_later");
            Log("look done");
        }

/// <summary>
        /// -team -reportshots: staged pictures for the owner's report, each from a clear vantage point: teammates crossing the
        /// rotunda (gait, torches, name tags, spacing), a close look at a torch in the hand, a teammate going down beside a
        /// pier (laid along open floor), the revive ring half full, a lamp, a window, each room's floor.
        /// </summary>
        private IEnumerator ReportShots()
        {
            yield return new WaitForSeconds(2f);
            string me = runner.LocalPlayerId;
            runner.Queue(x => { x.PlayerById(me).Invulnerable = true; x.Entity.HoldPosition = true; });
            var m = runner.Match;
            var cam = Camera.main.transform;
            IEnumerator Stand(float x, float y, int floor, float yaw, float pitch, float hold = 1.2f)
            {
                var at = new HollowLaws.Sim.Core.Vec2(x, y, floor);
                player.Respawn(SimSpace.ToUnity(at) + Vector3.up * 0.05f, yaw);
                runner.Queue(q => { var p = q.PlayerById(me); p.Pos = p.PrevPos = at; });
                for (float t = 0; t < hold; t += Time.deltaTime) { cam.localRotation = Quaternion.Euler(pitch, 0f, 0f); yield return null; }
            }
            var bots = m.Players.Where(p => p.IsBot).ToList();
            void Put(HollowLaws.Sim.Model.Player b, float x, float y, int floor) =>
                runner.Queue(q => { var p = q.PlayerById(b.Id); p.Pos = p.PrevPos = new HollowLaws.Sim.Core.Vec2(x, y, floor); });

            // 1. the team crossing the rotunda (10..24 x 0..14): you at the south-west, looking north-east
            for (int i = 0; i < bots.Count; i++) Put(bots[i], 18f + i * 1.6f, 9.5f - i * 1.2f, 0);
            yield return Stand(11.2f, 1.2f, 0, 45f, 4f, 2.5f);
            for (int k = 0; k < 3; k++) { yield return Shot("rep_team_walk_" + k); yield return new WaitForSeconds(1.4f); }

            // 2. a torch in the hand, close: one teammate 2.2 m ahead, side on
            Put(bots[0], 15.5f, 5f, 0);
            yield return Stand(13.3f, 5f, 0, 90f, 6f, 0.6f);
            yield return Shot("rep_torch_close");

            // 3. down beside a pier (pier at 13.5, 3.5): laid along open floor, never through it
            Put(bots[1], 13.5f, 4.25f, 0);
            yield return new WaitForSeconds(0.3f);
            string downId = bots[1].Id;
            runner.Queue(q => { var b = q.PlayerById(downId); b.Invulnerable = false; q.HitPlayer(b, "down"); });
            for (int i = 0; i < bots.Count; i++) if (bots[i].Id != downId) Put(bots[i], 22f, 12f - i, 0);     // the others away, so you are the one to help
            yield return Stand(16.5f, 6.5f, 0, 225f, 22f, 1.5f);
            yield return Shot("rep_downed_by_pier");
            yield return Stand(14.6f, 4.6f, 0, 225f, 38f, 2.1f);       // beside them: the ring fills
            yield return Shot("rep_reviving");
            for (float t = 0; t < 3f && bots[1].Life == HollowLaws.Sim.Model.LifeState.Downed; t += 0.25f) yield return new WaitForSeconds(0.25f);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("rep_revived");

            // 4. a lit lamp (ward, lit): looking up at a pendant
            var ward = m.Map.Room("room.ward_lower");
            yield return Stand(ward.X + ward.W * 0.33f - 1.6f, ward.Center.Y, 0, 90f, -32f);
            yield return Shot("rep_lamp");
            // 5. a window at night (ward north wall), and one from the first floor
            yield return Stand(ward.Center.X, ward.Y + ward.D - 2.2f, 0, 0f, -6f);
            yield return Shot("rep_window_ground");
            var up = m.Map.Room("room.ward_upper");
            yield return Stand(up.Center.X, up.Y + up.D - 2.2f, 1, 0f, -6f);
            yield return Shot("rep_window_upper");
            // 6. floors: one look down per kind
            foreach (var (room, name) in new[] { ("room.ward_lower", "lino"), ("room.hydro_baths", "tiles"), ("room.boiler", "concrete"), ("room.matron_office", "wood") })
            {
                var r = m.Map.Room(room);
                yield return Stand(r.Center.X - 1.5f, r.Center.Y - 1.5f, r.Floor, 45f, 40f);
                yield return Shot("rep_floor_" + name);
            }
            Log("report shots done");
        }

/// <summary>-hidetest: stand beside the ward's bed hiding place (the taps come from adb).</summary>
        private IEnumerator HideTest()
        {
            yield return new WaitForSeconds(2f);
            runner.Queue(x => x.PlayerById(runner.LocalPlayerId).Invulnerable = true);
            var m = runner.Match;
            foreach (var room in m.Map.Rooms)
                foreach (var h in room.Def.Hides)
                {
                    if (h.Type != (LaunchOptions.Has("-wardrobe") ? "closet" : "bed")) continue;
                    var at = new HollowLaws.Sim.Core.Vec2(h.Pos[0] + 1.1f, h.Pos[1] + 0.3f, room.Floor);
                    player.Respawn(SimSpace.ToUnity(at) + Vector3.up * 0.05f, -90f);
                    runner.Queue(x => { var p = x.PlayerById(runner.LocalPlayerId); p.Pos = p.PrevPos = at; });
                    yield return new WaitForSeconds(1f);
                    Log("beside a hiding place: " + h.Id);
                    yield break;
                }
        }

        private IEnumerator Run()
        {
            yield return new WaitForSeconds(2f);
            var m = runner.Match;
            runner.Queue(x => x.PlayerById(runner.LocalPlayerId).Invulnerable = true);
            Log($"case: laws {string.Join(", ", m.Laws.Select(l => l.Def.Id + (l.IsHidden ? "(hidden)" : "")))}; lair {m.LairRoomId}; clues {m.Clues.Count}; items {m.Components.Count}");
            yield return Shot("start");

            // 1. read every clue that is out (as a player would: stand in the room, tap READ)
            bool panelShots = false;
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
                var inspect = FindAnyObjectByType<ClueInspect>();
                if (inspect != null) inspect.Close();
                Log($"read {c.Clue.Id} in {c.RoomId}: found={c.Found}");
                if (!panelShots)
                {
                    panelShots = true;
                    // the case panel comes up by itself when an objective moves on, then clears off (HUD QA 2026-10-16)
                    var panels = FindAnyObjectByType<HollowLaws.Game.Player.HudPanels>();
                    yield return new WaitForSeconds(0.8f);
                    yield return Shot("panel_auto_open");
                    yield return new WaitForSeconds(HollowLaws.Game.Player.HudPanels.AutoShowS + 2f);
                    Log($"panel after {HollowLaws.Game.Player.HudPanels.AutoShowS + 2.8f:0.0} s: alpha {(panels != null ? panels.PanelAlpha : -1f):0.00}");
                    yield return Shot("panel_auto_closed");
                }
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
                var open = FindAnyObjectByType<ClueInspect>();
                if (open != null) open.Close();                                  // PUT AWAY, as a player would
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
