using System.Collections;
using System.IO;
using System.Text;
using HollowLaws.Game.Office;
using HollowLaws.Game.Story;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using UnityEngine;

namespace HollowLaws.Game.Echo
{
    /// <summary>
    /// Test only (-echotest): Tomorrow with the Echo on a device, for the P4 video and checks (research/31 §11 P4: "the
    /// Tomorrow stage is scary and fair"). Office -> Tomorrow directly (StorySession.BeginSolo), then the Warden (kept
    /// unhurt, test only) waits in the 2B kitchen facing the dumbwaiter hatch while Irene's echoes play and the Echo comes
    /// up the structure to her; then the stair core (the hatch knock, the cable); then the hall mirror. Screenshots
    /// echo_NN_name.png and "[EchoTest]" log lines; a JSON summary (echo_test.json). Record the screen from outside
    /// (adb shell screenrecord) for the video. Presentation and test teleports only; the sim plays as it would.
    /// </summary>
    public sealed class EchoTestDriver : MonoBehaviour
    {
        public const string Case = "scenario.case1_kitchen_2b";
        private static EchoTestDriver _instance;
        private int _shot, _failed, _checks;
        private readonly StringBuilder _log = new StringBuilder();
        public static string Result { get; private set; }
        public static string ShotFolder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (!HollowLaws.Game.Perf.LaunchOptions.Has("-echotest")) return;
            Ensure();
        }

        public static void Ensure()
        {
            if (_instance != null) return;
            var go = new GameObject("EchoTestDriver");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<EchoTestDriver>();
        }

        private void Start()
        {
            Result = null;
            StartCoroutine(Run());
        }

        private static void Log(string s) => Debug.Log("[EchoTest] " + s);

        private void Check(string what, bool ok, string detail = "")
        {
            _checks++;
            if (!ok) _failed++;
            string line = (ok ? "ok   " : "FAIL ") + what + (detail.Length > 0 ? "  (" + detail + ")" : "");
            _log.Append(_log.Length > 0 ? "," : "").Append('"').Append(line.Replace("\"", "'")).Append('"');
            Log(line);
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string file = $"echo_{++_shot:00}_{name}.png";
            if (ShotFolder != null) file = Path.Combine(ShotFolder, file);
            ScreenCapture.CaptureScreenshot(file);
            Log("shot " + file);
        }

        private static IEnumerator WaitFor(System.Func<bool> until, float seconds)
        {
            float t = 0f;
            while (!until() && t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        }

        /// <summary>Stand at a sim point looking at a Unity point (test teleport, as StoryStage.TeleportTo).</summary>
        private static void StandAt(StoryStage s, Vec2 at, Vector3 lookAt)
        {
            var m = s.Match.Tomorrow;
            var pos = s.ToUnity(at, 0.05f);
            var dir = lookAt - pos;
            float yaw = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z)).eulerAngles.y;
            s.Respawn(pos, yaw);
            var p = m.PlayerById(s.LocalId);
            p.Pos = p.PrevPos = at;
            var cam = s.playerCamera != null ? s.playerCamera.transform : null;
            if (cam != null && cam.parent != null)
            {
                float pitch = -Mathf.Atan2(dir.y - 1.5f, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
                cam.localRotation = Quaternion.Euler(Mathf.Clamp(pitch, -30f, 30f), 0f, 0f);
            }
        }

        private IEnumerator Run()
        {
            Log("start");
            yield return WaitFor(() => FindAnyObjectByType<OfficeMenu>() != null, 60f);
            yield return new WaitForSecondsRealtime(3f);
            StorySaves.EraseAll(Case);
            StorySession.BeginSolo(Case, FileAction.Begin);
            yield return WaitFor(() => StoryStage.Instance != null && StoryStage.Instance.Match != null, 90f);
            var s = StoryStage.Instance;
            Check("Tomorrow loads", s != null && s.Tomorrow, StorySession.LoadedKey);
            if (s == null) { Finish(); yield break; }
            yield return WaitFor(() => s.GetComponent<EchoView>() != null, 5f);
            var view = s.GetComponent<EchoView>();
            var audio = s.GetComponent<EchoAudio>();
            var fx = s.GetComponent<EchoFixtures>();
            Check("the Echo's presentation is on the stage", view != null && audio != null && fx != null);
            yield return new WaitForSecondsRealtime(1f);
            var m = s.Match;
            var t = m.Tomorrow;
            t.PlayerById(s.LocalId).Invulnerable = true;                                       // test only: watch, don't die
            Check("hatches and fixtures built", view != null && view.Hatches >= 6 && fx != null && fx.Props == 12, $"{view?.Hatches} hatches, {fx?.Props} props");

            // ---- the kitchen: her echoes, and it comes up the shaft to her
            var hatch = t.Map.Node("hatch.dumbwaiter_2b_kitchen").Pos;
            var hatchU = s.ToUnity(hatch, 1.2f);
            StandAt(s, new Vec2(18.4f, 10.4f, hatch.Floor), hatchU);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("kitchen");
            var clock = t.World.Fixture("clock.2b_kitchen");
            StandAt(s, new Vec2(17.6f, 10.6f, hatch.Floor), s.ToUnity(clock.Pos, 1.9f));
            yield return WaitFor(() => fx.Prompt != null, 3f);
            Check("the prompt offers to wind the kitchen clock", fx.Prompt == "WIND THE CLOCK", fx.Prompt ?? "none");
            yield return Shot("clock_prompt");
            StandAt(s, new Vec2(18.4f, 10.4f, hatch.Floor), hatchU);
            int played = audio.Played;
            yield return WaitFor(() => m.Events.Exists(e => e.Kind == "echo"), 60f);
            Check("her first echo plays", m.Events.Exists(e => e.Kind == "echo"));
            yield return new WaitForSecondsRealtime(0.5f);
            Check("and is heard", audio.Played > played, audio.Last ?? "");
            yield return Shot("echo_chair");
            bool knocked = false, emerged = false, shadow = false;
            float waited = 0f;
            while (waited < 70f && !emerged)
            {
                knocked |= t.Entity.InStructure && t.Entity.EmergeAtTick >= 0;
                shadow |= view.ShadowShown;
                emerged = m.Events.Exists(e => e.Kind == "echo_emerge" && (e.Detail ?? "").Contains("2b_kitchen"));
                if (knocked && _shot < 6) yield return Shot("hatch_knocks");
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Check("it travelled the structure (heard on the way)", m.Events.Exists(e => e.Kind == "echo_travel"));
            Check("it came out of a hatch after knocking", m.Events.Exists(e => e.Kind == "echo_windup") && m.Events.Exists(e => e.Kind == "echo_emerge"));
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("echo_out");
            yield return new WaitForSecondsRealtime(6f);
            yield return Shot("echo_in_kitchen");

            // ---- the stair core: the dumbwaiter and chute hatches, the lift
            var core = t.Map.Node("hatch.dumbwaiter_core_2").Pos;
            StandAt(s, new Vec2(11.4f, 9.2f, core.Floor), s.ToUnity(core, 1.2f));
            yield return new WaitForSecondsRealtime(8f);
            yield return Shot("stair_core");

            // ---- the hall mirror (the hidden Law): stand in its light
            var mirror = t.World.Fixture("mirror.2b_hall");
            StandAt(s, mirror.Pos, s.ToUnity(new Vec2(mirror.Pos.X + 1.5f, mirror.Pos.Y, mirror.Pos.Floor), 1.4f));
            yield return new WaitForSecondsRealtime(6f);
            yield return Shot("hall_mirror");
            Log($"echo state {t.Entity.State} in {t.RoomOf(t.Entity.Pos).Id}{(t.Entity.InStructure ? " (shaft)" : "")}; sounds {audio.Played}; flicker {view.Flickering}");
            Check("sounds played through the scene", audio.Played >= 5, audio.Played.ToString());
            Finish();
        }

        private void Finish()
        {
            Result = _failed == 0 ? "PASS" : $"FAIL ({_failed})";
            Log($"{Result}: {_checks - _failed}/{_checks} checks");
            try { File.WriteAllText(Path.Combine(ShotFolder ?? Application.persistentDataPath, "echo_test.json"), "{\"result\":\"" + Result + "\",\"checks\":[" + _log + "]}"); }
            catch (IOException e) { Log("could not write the summary: " + e.Message); }
        }
    }
}
