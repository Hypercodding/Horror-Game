using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HollowLaws.Game.Perf;
using HollowLaws.Game.Player;
using HollowLaws.Sim.Core;
using UnityEngine;

namespace HollowLaws.Game.Harrow
{
    /// <summary>
    /// Test only (-harrowtour): walks Harrow Court on a device with no human. First it CLIMBS the stair from the basement
    /// to the roof with the real CharacterController (the player's own walking, steered at the flights' ends) and logs
    /// the height reached on each floor; then it rides the lift (today) or checks it hangs stuck (tomorrow); then it
    /// visits every level: a picture of a few rooms per level, frame times over 4 s and memory per level. Logs
    /// "[HarrowTour]" lines and writes harrow_tour_&lt;state&gt;.json and the PNGs to the app's files folder (adb pull).
    /// </summary>
    public sealed class HarrowWalkTest : MonoBehaviour
    {
        public Transform player;
        public LiftView lift;

        private WardenController _walker;
        private CharacterController _body;
        private readonly StringBuilder _json = new StringBuilder();
        private static readonly string[][] Shots =
        {
            new[] { "room.b_passage", "room.laundry", "room.boiler" },
            new[] { "room.lobby", "room.g_hall", "room.g1_living" },
            new[] { "room.1_corridor", "room.1a_living", "room.1b_kitchen" },
            new[] { "room.2_corridor", "room.2b_kitchen", "room.2a_living" },
            new[] { "room.3_corridor", "room.3d_darkroom", "room.3d_living" },
            new[] { "room.roof_walk", "room.water_tanks", "room.lift_motor_room" },
        };

        private void Start()
        {
            if (!LaunchOptions.Has("-harrowtour") || player == null) { enabled = false; return; }
            _walker = player.GetComponent<WardenController>();
            _body = player.GetComponent<CharacterController>();
            var input = FindAnyObjectByType<WardenInput>();
            if (input != null) input.enabled = false;                    // the test drives the walker, not the touch input
            StartCoroutine(Run());
        }

        private static void Log(string s) => Debug.Log("[HarrowTour] " + s);
        private static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        private IEnumerator Run()
        {
            var rt = HarrowRuntime.Instance;
            var streamer = HarrowStreamer.Instance;
            while (streamer == null || !streamer.Ready) yield return null;
            yield return new WaitForSeconds(1f);
            Log($"start state={rt.StateName} {HarrowStreamer.Memory()}");
            _json.Append("{\"state\":\"").Append(rt.StateName).Append("\",\"device\":\"").Append(SystemInfo.deviceModel)
                .Append("\",\"quality\":\"").Append(QualitySettings.names[QualitySettings.GetQualityLevel()]).Append("\",\"climb\":[");
            yield return Climb(rt, streamer);
            _json.Append("],\"lift\":");
            yield return Lift(rt, streamer);
            _json.Append(",\"levels\":[");
            for (int f = 0; f < 6; f++)
            {
                yield return Level(rt, streamer, f);
                if (f < 5) _json.Append(',');
            }
            _json.Append("]}");
            File.WriteAllText(Path.Combine(Application.persistentDataPath, $"harrow_tour_{rt.StateName}.json"), _json.ToString());
            Log("tour done");
        }

        // ---------------------------------------------------------------- the stair, on foot

        private IEnumerator Climb(HarrowRuntime rt, HarrowStreamer streamer)
        {
            var west = rt.Map.Def.Flights.First(x => x.Floor == 0 && x.Climbs == "north");
            var east = rt.Map.Def.Flights.First(x => x.Floor == 0 && x.Climbs == "south");
            float wx = (west.Box[0] + west.Box[2]) / 2f, ex = (east.Box[0] + east.Box[2]) / 2f;
            float landY = west.Box[1] - 0.6f, halfY = west.Box[3] + 0.5f;
            yield return Teleport(streamer, new Vector3(wx, 0.05f, landY), 0f, 0);
            for (int f = 0; f < 5; f++)
            {
                float b = f * rt.Storey;
                bool ok = true;
                foreach (var (x, z) in new[] { (wx, landY), (wx, halfY), (ex, halfY), (ex, landY - 0.1f) })
                {
                    bool reached = false;
                    yield return WalkTo(new Vector3(x, b, z), r => reached = r);
                    ok &= reached;
                }
                float y = player.position.y, want = (f + 1) * rt.Storey;
                bool there = Mathf.Abs(y - want) < 0.25f;
                Log($"climb floor {f} -> {f + 1}: y {F(y)} (want {F(want)}) {(there && ok ? "OK" : "FAILED")}");
                _json.Append(f > 0 ? "," : "").Append("{\"to\":").Append(f + 1).Append(",\"y\":").Append(F(y)).Append(",\"ok\":").Append(there && ok ? "true" : "false").Append('}');
            }
            _walker.SetIntent(Vector2.zero, Vector2.zero, false);
        }

        private IEnumerator WalkTo(Vector3 target, System.Action<bool> done)
        {
            float t0 = Time.time;
            while (Time.time - t0 < 15f)
            {
                var d = target - player.position; d.y = 0f;
                if (d.magnitude < 0.3f) { done(true); yield break; }
                player.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                _walker.SetIntent(Vector2.up, Vector2.zero, false);
                yield return null;
            }
            _walker.SetIntent(Vector2.zero, Vector2.zero, false);
            Log($"could not reach {target} from {player.position}");
            done(false);
        }

        private IEnumerator Teleport(HarrowStreamer streamer, Vector3 at, float yaw, int floor)
        {
            streamer.Expect(floor);
            if (_body != null) _body.enabled = false;
            player.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            yield return null;
            while (!streamer.Ready) yield return null;
            if (_body != null) _body.enabled = true;
            yield return new WaitForSeconds(0.5f);
        }

        // ---------------------------------------------------------------- the lift

        private IEnumerator Lift(HarrowRuntime rt, HarrowStreamer streamer)
        {
            var car = lift != null ? lift.Car : null;
            if (car == null) { _json.Append("null"); yield break; }
            if (car.Stuck)
            {
                Log($"lift stuck at {F(car.HeightM)} m (between floors {Mathf.FloorToInt(car.HeightM / rt.Storey)} and {Mathf.CeilToInt(car.HeightM / rt.Storey)})");
                _json.Append("{\"stuck\":true,\"height\":").Append(F(car.HeightM)).Append('}');
                yield break;
            }
            var stop0 = rt.Map.Link(lift.linkId).Stops[0];
            var inCar = rt.ToUnity(stop0.Pos, 0.05f);
            car.Call(0);
            float t0 = Time.time;
            while (!car.OpenAt(0) && Time.time - t0 < 60f) yield return null;
            yield return Teleport(streamer, inCar, 0f, stop0.Room.Floor);
            car.Call(car.StopCount - 1);
            t0 = Time.time;
            while (!car.OpenAt(car.StopCount - 1) && Time.time - t0 < 90f) yield return null;
            float want = car.HeightM;
            bool ok = car.OpenAt(car.StopCount - 1) && Mathf.Abs(player.position.y - want) < 0.3f;
            Log($"lift ride G -> top: car {F(car.HeightM)} m, rider y {F(player.position.y)} in {F(Time.time - t0)} s {(ok ? "OK" : "FAILED")}");
            _json.Append("{\"stuck\":false,\"ride_s\":").Append(F(Time.time - t0)).Append(",\"rider_y\":").Append(F(player.position.y)).Append(",\"ok\":").Append(ok ? "true" : "false").Append('}');
        }

        // ---------------------------------------------------------------- every level

        private IEnumerator Level(HarrowRuntime rt, HarrowStreamer streamer, int f)
        {
            _json.Append("{\"floor\":").Append(f).Append(",\"shots\":[");
            var frames = new List<float>(512);
            for (int i = 0; i < Shots[f].Length; i++)
            {
                var room = rt.Map.Room(Shots[f][i]);
                var c = room.Center;
                // a step in from a corner (at least 0.7 m off both walls), looking across the room
                var stand = rt.Map.Unblock(new Vec2(room.X + Mathf.Clamp(room.W * 0.2f, 0.7f, room.W / 2f), room.Y + Mathf.Clamp(room.D * 0.2f, 0.7f, room.D / 2f), room.Floor));
                var look = new Vector3(c.X - stand.X, 0f, c.Y - stand.Y);
                yield return Teleport(streamer, rt.ToUnity(stand, 0.05f), Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward).eulerAngles.y, f);
                yield return new WaitForSeconds(1f);
                string file = $"harrow_{rt.StateName}_L{f}_{room.Id.Substring(5)}.png";
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(file);
                Log("shot " + file);
                _json.Append(i > 0 ? "," : "").Append('"').Append(file).Append('"');
                yield return new WaitForSeconds(0.4f);
                if (i == 0)
                {
                    // frame times standing in the corridor, looking along it (4 s)
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < 4f) { frames.Add(Time.unscaledDeltaTime * 1000f); yield return null; }
                }
            }
            frames.Sort();
            float avg = frames.Count > 0 ? frames.Average() : 0f, p95 = frames.Count > 0 ? frames[(int)(frames.Count * 0.95f)] : 0f, max = frames.Count > 0 ? frames[frames.Count - 1] : 0f;
            string mem = HarrowStreamer.Memory();
            Log($"level {f}: frame avg {F(avg)} ms, p95 {F(p95)} ms, max {F(max)} ms over {frames.Count} frames; {mem}");
            _json.Append("],\"frame_avg_ms\":").Append(F(avg)).Append(",\"frame_p95_ms\":").Append(F(p95)).Append(",\"frame_max_ms\":").Append(F(max))
                .Append(",\"allocated_mb\":").Append(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576)
                .Append(",\"reserved_mb\":").Append(UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576)
                .Append(",\"gfx_mb\":").Append(UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576).Append('}');
        }
    }
}
