using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    /// <summary>
    /// How a teammate moves, filmed from the player's eyes in the real Saltmarsh scene: one Warden is walked along
    /// scripted routes the way the sim walks a teammate (the sim's own paths and steering, 1.4 m/s, sprint 4 m/s, a
    /// person's crouch at 1.5 m/s), through a doorway, stopping and turning back, crouching, up the stair, running and
    /// standing about, while the camera stands where a player would and follows them. The view (TeammateView) is exactly
    /// the game's. Frames at a fixed 30 fps go to HL_OUT/&lt;tag&gt;_&lt;shot&gt;/ (encode with ffmpeg); the foot-slide metric is
    /// logged per shot. Opt-in, needs the GPU (no -nographics):
    ///   HL_CAPTURE=1 HL_TAG=before HL_OUT=/tmp/frames Unity -batchmode -projectPath unity -runTests -testPlatform PlayMode
    ///     -testFilter HollowLaws.Tests.TeamMotionCapture
    /// HL_CAPTURE_TIER (default Mid), HL_SHOTS=doorway,turns,... to pick shots.
    /// </summary>
    public class TeamMotionCapture
    {
        private const int W = 1280, H = 720;
        private string _out, _tag;
        private SimRunner _runner;
        private Camera _cam;
        private RenderTexture _rt;
        private Texture2D _tex;
        private string _puppet;
        private readonly List<(Vec2 goal, float wait, bool sprint, bool crouch)> _legs = new List<(Vec2, float, bool, bool)>();
        private int _leg;
        private bool _close;
        private float _angle = 90f;
        private Vector3 _dolly;
        private float _waitLeft;

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator FilmTheTeammates()
        {
            if (Environment.GetEnvironmentVariable("HL_CAPTURE") != "1") Assert.Ignore("set HL_CAPTURE=1 (and run with graphics) to capture");
            LogAssert.ignoreFailingMessages = true;
            _tag = Environment.GetEnvironmentVariable("HL_TAG") ?? "after";
            _out = Environment.GetEnvironmentVariable("HL_OUT") ?? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "logs", "teammotion"));
            string tier = Environment.GetEnvironmentVariable("HL_CAPTURE_TIER") ?? "Mid";
            int q = Array.IndexOf(QualitySettings.names, tier);
            if (q >= 0) QualitySettings.SetQualityLevel(q, true);
            var only = Environment.GetEnvironmentVariable("HL_SHOTS");
            _close = Environment.GetEnvironmentVariable("HL_VIEW") == "close";
            // HL_ANGLE: where the judging camera stands round them (90 their side, 0 in front, 180 behind)
            if (float.TryParse(Environment.GetEnvironmentVariable("HL_ANGLE") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ang)) _angle = ang;
            PlayerPrefs.SetInt(HollowLaws.Game.Case.CaseBriefing.SeenKey, 1);
            int teammatesBefore = HollowLaws.Game.Maps.GameSession.Teammates;
            HollowLaws.Game.Maps.GameSession.Teammates = 3;
            try
            {
#if UNITY_EDITOR
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    "Assets/Maps/Saltmarsh/Saltmarsh.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
                yield return null;
                _runner = UnityEngine.Object.FindAnyObjectByType<SimRunner>();
                Assert.IsNotNull(_runner, "no SimRunner in Saltmarsh");
                while (_runner.Match == null) yield return null;
                foreach (var c in UnityEngine.Object.FindObjectsByType<HollowLaws.Game.Player.WardenController>(FindObjectsSortMode.None)) c.enabled = false;
                _cam = Camera.main;
                Assert.IsNotNull(_cam);
                _cam.transform.SetParent(null, true);
                _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
                _tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                if (_close)
                {
                    var lamp = new GameObject("JudgeLamp").AddComponent<Light>();
                    lamp.type = LightType.Point; lamp.range = 9f; lamp.intensity = 2.5f;
                    lamp.transform.SetParent(_cam.transform, false);
                    foreach (var r in _cam.GetComponentsInChildren<Renderer>()) r.enabled = false;       // the player's own arms
                    if (Environment.GetEnvironmentVariable("HL_STUDIO") == "1")
                    {
                        // only the Wardens on a plain floor: the motion, nothing in the way
                        var team = UnityEngine.Object.FindAnyObjectByType<TeammateView>();
                        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                            if (team == null || !r.transform.IsChildOf(team.transform)) r.enabled = false;
                        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
                        UnityEngine.Object.Destroy(floor.GetComponent<Collider>());
                        floor.transform.localScale = Vector3.one * 20f;
                        floor.transform.position = new Vector3(25f, 0.002f, 10f);
                        var grid = new Texture2D(2, 2) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
                        grid.SetPixels(new[] { new Color(0.32f, 0.32f, 0.33f), new Color(0.24f, 0.24f, 0.25f), new Color(0.24f, 0.24f, 0.25f), new Color(0.32f, 0.32f, 0.33f) });
                        grid.Apply();
                        var mr = floor.GetComponent<MeshRenderer>();
                        mr.material.mainTexture = grid;
                        mr.material.SetTexture("_BaseMap", grid);
                        mr.material.SetTextureScale("_BaseMap", new Vector2(100f, 100f));
                        var sun = new GameObject("JudgeSun").AddComponent<Light>();
                        sun.type = LightType.Directional; sun.intensity = 1.2f; sun.shadows = LightShadows.Soft;
                        sun.transform.rotation = Quaternion.Euler(50f, 30f, 0f);
                        RenderSettings.fog = false;
                    }
                }
                var m = _runner.Match;
                // one Warden walks the routes; the others stand out of the way in the morgue; nobody can be hurt
                string me = _runner.LocalPlayerId;
                var others = new List<string>();
                foreach (var p in m.Players) if (p.Id != me) others.Add(p.Id);
                _puppet = others[0];
                _runner.Queue(x =>
                {
                    foreach (var p in x.Players)
                    {
                        p.Invulnerable = true;
                        if (p.Id == me) continue;
                        p.IsBot = false;
                        if (p.Id != _puppet) { int k = others.IndexOf(p.Id); p.Pos = p.PrevPos = new Vec2(2f + 2.5f * k, 31f, 0); }
                    }
                });
                yield return Wait(1.0f);
                Time.captureFramerate = 30;

                var shots = new List<(string name, Vec2 start, Vec2 eye, float seconds, (Vec2, float, bool, bool)[] legs)>
                {
                    ("doorway", V(18f, 8f), V(29.0f, 8.4f), 13f, new[] { (V(31f, 6f), 3f, false, false) }),
                    ("turns", V(30f, 6f), V(31.5f, 9.0f), 17f, new[] { (V(35.5f, 4f), 1.0f, false, false), (V(27f, 4.5f), 1.5f, false, false),
                                                                       (V(27.5f, 8f), 3.0f, false, false) }),
                    ("crouch", V(26f, 8f), V(31f, 2.0f), 15f, new[] { (V(36f, 8f), 2.5f, false, true), (V(30f, 7f), 2f, false, false) }),
                    ("stairs", V(34f, 5f), V(44.2f, 5.0f), 15f, new[] { (new Vec2(30f, 5f, 1), 2f, false, false) }),
                    ("run", V(27f, 5f), V(16f, 11f), 9f, new[] { (V(4f, 5f), 2f, true, false) }),
                    ("idle", V(30f, 6f), V(30f, 9.2f), 10f, new[] { (V(30f, 6f), 10f, false, false) }),
                };
                foreach (var s in shots)
                {
                    if (!string.IsNullOrEmpty(only) && Array.IndexOf(only.Split(','), s.name) < 0) continue;
                    yield return Shot(s.name, s.start, s.eye, s.seconds, s.legs);
                }
            }
            finally
            {
                Time.captureFramerate = 0;
                HollowLaws.Game.Maps.GameSession.Teammates = teammatesBefore;
                if (_rt != null) _rt.Release();
                if (_tex != null) UnityEngine.Object.Destroy(_tex);
            }
        }

        private static Vec2 V(float x, float y) => new Vec2(x, y, 0);

        private IEnumerator Shot(string name, Vec2 start, Vec2 eye, float seconds, (Vec2, float, bool, bool)[] legs)
        {
            string dir = Path.Combine(_out, _tag + "_" + name);
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir, "*.jpg")) File.Delete(f);
            // put them at the start (standing), the player at the vantage point
            var player = UnityEngine.Object.FindAnyObjectByType<LocalPlayerFeed>();
            var eyeU = SimSpace.ToUnity(eye);
            if (player != null) player.Respawn(eyeU + Vector3.up * 0.05f, 0f);
            string me = _runner.LocalPlayerId;
            _runner.Queue(x =>
            {
                var p = x.PlayerById(_puppet);
                p.Pos = p.PrevPos = start;
                p.Crouching = p.Sprinting = false;
                var mp = x.PlayerById(me);
                mp.Pos = mp.PrevPos = eye;
            });
            _legs.Clear();
            _legs.AddRange(legs);
            _leg = -1;
            _waitLeft = 1.2f;                                     // stand a moment first
            float slide0 = TeammateView.SlideSum, move0 = TeammateView.MoveSum;
            float pitch = 8f, yaw = 0f;
            bool first = true;
            for (int frame = 0; frame < seconds * 30; frame++)
            {
                Drive();
                yield return null;
                // the player's eyes follow them the way a person watches someone (smoothly, a little behind)
                var at = TeammateView.TryShownPosition(_puppet, out var shown) ? shown + Vector3.up * 1.1f : SimSpace.ToUnity(start);
                var from = eyeU + Vector3.up * 1.6f;
                if (_close)
                {
                    // judging the motion: a camera 3.4 m to their side, dollying with them, a lamp on it
                    var side = Quaternion.Euler(0f, _angle, 0f) * (TeammateView.TryShownYaw(_puppet, out var yawNow) ? Quaternion.Euler(0f, yawNow, 0f) * Vector3.forward : Vector3.forward);
                    var wantFrom = at + side * 2.8f + Vector3.up * 0.25f;
                    _dolly = first ? wantFrom : Vector3.Lerp(_dolly, wantFrom, 0.2f);
                    from = _dolly;
                }
                var look = Quaternion.LookRotation(at - from).eulerAngles;
                float wantYaw = look.y, wantPitch = Mathf.DeltaAngle(0f, look.x);
                if (first) { yaw = wantYaw; pitch = wantPitch; first = false; }
                yaw = Mathf.LerpAngle(yaw, wantYaw, 0.12f);
                pitch = Mathf.Lerp(pitch, wantPitch, 0.12f);
                _cam.transform.SetPositionAndRotation(from, Quaternion.Euler(pitch, yaw, 0f));
                if (frame % 15 == 0)
                {
                    var sp = _runner.Match.PlayerById(_puppet);
                    TeammateView.TryShownYaw(_puppet, out var sy);
                    Debug.Log($"[TeamMotionCapture] {name} f{frame} sim ({sp.Pos.X:0.00},{sp.Pos.Y:0.00},{sp.Pos.Floor}) shown ({shown.x:0.00},{shown.y:0.00},{shown.z:0.00}) yaw {sy:0} {TeammateView.DebugState(_puppet)}");
                }
                _cam.targetTexture = _rt;
                _cam.Render();
                _cam.targetTexture = null;
                var old = RenderTexture.active;
                RenderTexture.active = _rt;
                _tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                _tex.Apply();
                RenderTexture.active = old;
                File.WriteAllBytes(Path.Combine(dir, $"f_{frame:0000}.jpg"), _tex.EncodeToJPG(88));
            }
            float ds = TeammateView.SlideSum - slide0, dm = TeammateView.MoveSum - move0;
            Debug.Log($"[TeamMotionCapture] {name}: {seconds * 30:0} frames, sideways slide {(dm > 0.01f ? ds / dm : 0f):0.000} m per metre walked ({dm:0.0} m)");
        }

        /// <summary>Walks the puppet like the sim walks a teammate (Bots.MoveToward: its path, its steering), as input.</summary>
        private void Drive()
        {
            float dt = Time.deltaTime;
            if (_waitLeft > 0f) { _waitLeft -= dt; if (_waitLeft <= 0f) _leg++; Hold(); return; }
            if (_leg < 0) _leg = 0;
            if (_leg >= _legs.Count) { Hold(); return; }
            var (goal, wait, sprint, crouch) = _legs[_leg];
            string id = _puppet;
            _runner.Queue(x =>
            {
                var p = x.PlayerById(id);
                float speed = sprint ? x.Controller.Speeds.Sprint : crouch ? x.Controller.Speeds.Crouch : x.Controller.Teammates.SearchSpeed;
                float step = speed * SimTime.Dt;
                var pos = p.Pos;
                float facing = p.Facing;
                var path = x.Map.FindPath(pos, goal, x.PlayerDoorPassable);
                int i = 0;
                while (path != null && step > 0 && i < path.Count)
                {
                    var w = path[i];
                    if (w.Floor != pos.Floor) { pos = w; i++; continue; }
                    var aim = x.Map.Steer(pos, w);
                    var tgt = (aim.X != w.X || aim.Y != w.Y) ? aim : w;
                    float d = Vec2.Distance(pos, tgt);
                    if (d < 1e-4f) { i++; continue; }
                    var dirV = (tgt - pos).Normalized();
                    float s = Math.Min(step, d);
                    pos = new Vec2(pos.X + dirV.X * s, pos.Y + dirV.Y * s, pos.Floor);
                    facing = (float)Math.Atan2(dirV.Y, dirV.X);
                    step -= s;
                    if (tgt.X == w.X && tgt.Y == w.Y && s >= d) i++;
                }
                x.SetInput(id, new PlayerInput { Pos = pos, Facing = facing, Sprinting = sprint, Crouching = crouch, Ticks = 1 });
            });
            var me = _runner.Match.PlayerById(_puppet);
            if (me != null && Vec2.Distance(me.Pos, goal) < 0.05f && me.Pos.Floor == goal.Floor) _waitLeft = Mathf.Max(0.01f, wait);
        }

        private void Hold()
        {
            string id = _puppet;
            bool crouch = _leg >= 0 && _leg < _legs.Count && _legs[_leg].Item4;
            _runner.Queue(x => { var p = x.PlayerById(id); x.SetInput(id, new PlayerInput { Pos = p.Pos, Facing = p.Facing, Crouching = crouch, Ticks = 1 }); });
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }
    }
}
