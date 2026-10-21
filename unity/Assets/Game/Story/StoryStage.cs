using System;
using System.Collections.Generic;
using HollowLaws.Game.Online;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Net;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowLaws.Game.Story
{
    /// <summary>
    /// A Tomorrow's Files stage in Harrow Court (research/31 §4, P3): the thin adapter between the scene and the story sim
    /// (CLAUDE.md rule 2). Solo it owns the <see cref="StoryMatch"/> and steps it at 20 Hz; online the room's master runs
    /// it (NetMatchDriver.Story) and this only relays the local Warden's input and actions and reads the replica.
    /// It installs itself into the stage scene loaded while <see cref="StorySession.Active"/> (P2's Harrow Court core
    /// scene, whose builder knows nothing of the story) and adds the stand-in people, the markers and the mode's HUD. At the stage's end it saves
    /// the case and goes home (StorySession.EndStage). No rules here: who may do what, when, is the sim's.
    /// </summary>
    [DefaultExecutionOrder(-45)]
    public sealed class StoryStage : MonoBehaviour
    {
        public static StoryStage Instance { get; private set; }

        public Transform player;
        public WardenController warden;
        public Camera playerCamera;
        public WardenHud hud;

        /// <summary>The story: this phone's own (solo) or the master's / its replica (online).</summary>
        public StoryMatch Match => _net != null ? _net.Story : _match;
        public NetMatchDriver Net => _net;
        public string LocalId => _net != null ? (_net.LocalPlayerId ?? "p1") : "p1";
        public bool Online => _net != null;
        public bool Tomorrow => Match != null && Match.Stage == Stage.Tomorrow;
        /// <summary>Metres between floors in this map.</summary>
        public float Storey { get; private set; } = 3f;
        /// <summary>Set when the stage ended (the end card shows; home follows).</summary>
        public bool Ended { get; private set; }
        public CaseProgress EndProgress { get; private set; }
        /// <summary>The Today -> Deadline save point was written (solo).</summary>
        public bool SavePointWritten { get; private set; }

        /// <summary>Raised once per new story event, in order.</summary>
        public event Action<SimEvent> EventRaised;

        private StoryMatch _match;
        private NetMatchDriver _net;
        private readonly Queue<StoryCommand> _commands = new Queue<StoryCommand>();
        private float _acc;
        private int _floor;
        private int _cursor;
        private List<SimEvent> _publishedFrom;
        private StoryMatch _publishedMatch;
        private float _endAt = -1f;
        private bool _wasTomorrow;
        private Stage _lastStage;
        private StoryActors _actors;
        /// <summary>The story tick of a "placed" for this Warden still to follow (online the replica may not hold the new
        /// position yet when the event lands), or -1.</summary>
        private int _placeAtTick = -1;

        // ---------------------------------------------------------------- install

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>A stage scene came in while a story stage is active: install the rig once its player exists.</summary>
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!StorySession.Active || mode != LoadSceneMode.Single || Instance != null) return;
            var w = FindAnyObjectByType<WardenController>();
            if (w == null) return;                                       // the office or a transit scene
            var go = new GameObject("StoryStage");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<StoryStage>();
        }

        private void Awake()
        {
            Instance = this;
            if (warden == null) warden = FindAnyObjectByType<WardenController>();
            if (player == null && warden != null) player = warden.transform;
            if (hud == null) hud = FindAnyObjectByType<WardenHud>();
            if (playerCamera == null) playerCamera = warden != null ? warden.GetComponentInChildren<Camera>() : Camera.main;
            // a scene built for Hollow Laws may carry its sim: the story owns this stage
            foreach (var r in FindObjectsByType<SimRunner>(FindObjectsSortMode.None)) r.enabled = false;
            foreach (var f in FindObjectsByType<LocalPlayerFeed>(FindObjectsSortMode.None)) f.enabled = false;
            Begin();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Make or join the session. Solo: from the case save (or its save point); online: the driver's.</summary>
        private void Begin()
        {
            var svc = NetService.Instance;
            if (StorySession.Online && svc != null && svc.Driver != null && svc.Driver.Story != null)
            {
                _net = svc.Driver;
            }
            else
            {
                var content = SimContent.Load();
                var save = StorySaves.Load(StorySession.CaseId);
                if (StorySession.Start.Resume && save != null && save.Resume != null)
                    _match = StoryMatch.Resume(content, save);
                else
                {
                    if (save != null) save.Resume = null;
                    _match = new StoryMatch(content, new StoryOptions
                    {
                        Seed = (ulong)DateTime.UtcNow.Ticks | 1UL, ScenarioId = StorySession.CaseId,
                        Stage = StorySession.Start.Stage == Stage.Tomorrow ? Stage.Tomorrow : Stage.Today, Humans = 1, Bots = 0,
                    }, save);
                }
            }
            var m = Match;
            Storey = m.Map.Def.StoreyHeightM > 0f ? m.Map.Def.StoreyHeightM : 3f;
            _mapDef = m.Map.Def;
            _wasTomorrow = m.Stage == Stage.Tomorrow;
            _lastStage = m.Stage;
            PlaceAtSeat();
            var actors = gameObject.AddComponent<StoryActors>();
            actors.stage = this;
            _actors = actors;
            gameObject.AddComponent<StoryMarkers>().stage = this;
            var props = gameObject.AddComponent<StoryProps>();      // what the people hold (data: props)
            props.stage = this;
            props.actors = actors;
            var shell = gameObject.AddComponent<StoryHud>();
            shell.stage = this;
            shell.actors = actors;
            Debug.Log($"[Story] stage up: {m.Scenario.Id} {m.Stage} at {m.Clock}, {(Online ? "online as " + LocalId : "solo")}, map {m.Map.Def.Id}");
        }

        // ---------------------------------------------------------------- positions

        /// <summary>The sim position of a player (Tomorrow: the scene match's Warden; Today: the story's).</summary>
        public bool PlayerPos(string id, out Vec2 pos)
        {
            pos = default;
            var m = Match;
            if (m == null) return false;
            if (m.Tomorrow != null) { var p = m.Tomorrow.PlayerById(id); if (p == null) return false; pos = p.Pos; return true; }
            var sp = m.PlayerById(id);
            if (sp == null) return false;
            pos = sp.Pos;
            return true;
        }

        private HollowLaws.Sim.Data.MapDef _mapDef;

        /// <summary>A sim point in the world: on the stair it stands on the flight or half landing (HarrowStairs), so people
        /// climb the treads instead of gliding through them (owner play test 2026-10-17).</summary>
        public Vector3 ToUnity(Vec2 p, float up = 0f) =>
            new Vector3(p.X, HollowLaws.Game.Harrow.HarrowStairs.SurfaceY(_mapDef, p, Storey) + up, p.Y);

        /// <summary>As ToUnity, for a walker that was at height `wasY` a moment ago (continuity over the half landing).</summary>
        public Vector3 ToUnityNear(Vec2 p, float wasY) =>
            new Vector3(p.X, HollowLaws.Game.Harrow.HarrowStairs.SurfaceY(_mapDef, p, Storey, wasY), p.Y);

        private void PlaceAtSeat()
        {
            if (player == null || !PlayerPos(LocalId, out var at)) return;
            Respawn(ToUnity(at, 0.05f), player.eulerAngles.y);
        }

        /// <summary>Put the local Warden somewhere (the stage's start, waking at the entry; tests).</summary>
        public void Respawn(Vector3 position, float yaw)
        {
            var cc = player.GetComponent<CharacterController>();
            bool was = cc != null && cc.enabled;                          // the streamer may be holding the player still
            if (cc != null) cc.enabled = false;
            player.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            _floor = Mathf.Max(0, Mathf.RoundToInt(position.y / Storey));
            if (cc != null) cc.enabled = was;
        }

        /// <summary>The floor changes only at the top or bottom of a flight (hysteresis), as LocalPlayerFeed.</summary>
        private Vec2 LocalSimPos()
        {
            var p = player.position;
            if (p.y >= _floor * Storey + Storey - 0.6f) _floor++;
            else if (p.y <= _floor * Storey - Storey + 0.6f) _floor--;
            _floor = Mathf.Max(0, _floor);
            return new Vec2(p.x, p.z, _floor);
        }

        // ---------------------------------------------------------------- actions

        /// <summary>A story action from this phone (applied at the next tick boundary, or sent to the master).</summary>
        public void Command(StoryCommand c)
        {
            if (Match == null || Ended) return;
            if (_net != null) { _net.SendStoryCommand(c); return; }
            c.PlayerId = LocalId;
            _commands.Enqueue(c);
        }

        /// <summary>Why this intervention is not possible for the local Warden now (null: it is).</summary>
        public string WhyNot(string interventionId) => Match != null ? Match.WhyNot(LocalId, interventionId) : "no story";

        // ---------------------------------------------------------------- the frame

        // ---------------------------------------------------------------- the fall net

        private Vector3 _safe;
        private float _safeAt;
        private bool _hasSafe;

        /// <summary>
        /// Owner QA 2026-10-21: "I suddenly get out of the house and only sky is visible": a gap let the Warden drop below
        /// the building, where the camera sees only the skybox. Remember where they last stood on something (twice a
        /// second); if they drop 3.5 m with nothing underfoot, or under the ground, put them back.
        /// </summary>
        private void FallNet()
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc == null || !cc.enabled) return;
            var p = player.position;
            if (cc.isGrounded && Time.time >= _safeAt)
            {
                _safe = p; _safeAt = Time.time + 0.5f; _hasSafe = true;
            }
            if (!_hasSafe) return;
            // stairs and the lift keep you grounded all the way, so a long drop with nothing underfoot is a fall
            if ((!cc.isGrounded && _safe.y - p.y > 3.5f) || p.y < -4f)
            {
                Debug.LogWarning($"[Story] fall net: the Warden dropped to y {p.y:0.0} from {_safe.y:0.0}; back to {_safe}");
                Respawn(_safe + Vector3.up * 0.05f, player.eulerAngles.y);
            }
        }

        private void Update()
        {
            var m = Match;
            if (m == null || player == null) return;
            FallNet();
            var pos = LocalSimPos();
            var input = new PlayerInput
            {
                Pos = pos,
                Facing = SimSpace.YawToFacing(playerCamera != null ? playerCamera.transform.eulerAngles.y : player.eulerAngles.y),
                Sprinting = warden != null && warden.IsSprinting,
                Crouching = warden != null && warden.IsCrouching,
                VoiceLevel = _net != null && NetService.Instance != null ? NetService.Instance.MicLevel01 : 0f,
            };
            // QA 2026-10-17 (C2): while this phone's floors stream in (the start, Today's time jump) the story clock waits
            bool streaming = HollowLaws.Game.Harrow.HarrowStreamer.Instance != null && !HollowLaws.Game.Harrow.HarrowStreamer.Instance.Ready;
            if (_net != null)
            {
                _net.PauseStory = streaming;
                if (!Ended) _net.SubmitLocalInput(input);
            }
            else if (streaming) _acc = 0f;
            else
            {
                _acc += Mathf.Min(Time.deltaTime, 0.25f);
                int steps = 0;
                while (_acc >= SimTime.Dt && steps < 4 && !m.Finished)
                {
                    m.SetInput(LocalId, input);
                    while (_commands.Count > 0) m.Apply(_commands.Dequeue());
                    m.Step();
                    _acc -= SimTime.Dt;
                    steps++;
                }
                if (steps == 4) _acc = 0f;
            }
            FollowTheSim();
            Publish();
            Placed();
            WatchStages();
        }

        /// <summary>
        /// The story put this Warden somewhere ("placed": the time jump stands every Warden on their floor's landing,
        /// docs/tomorrow/sim.md): teleport the character to its sim position, on every phone, once the story holds it.
        /// </summary>
        private void Placed()
        {
            if (_placeAtTick < 0) return;
            var m = Match;
            if (m.Tick < _placeAtTick || !PlayerPos(LocalId, out var at)) return;
            _placeAtTick = -1;
            if (at.Floor != _floor)
            {
                var streamer = HollowLaws.Game.Harrow.HarrowStreamer.Instance;
                if (streamer != null) streamer.Expect(at.Floor);
            }
            Respawn(ToUnity(at, 0.05f), player.eulerAngles.y);
        }

        /// <summary>The sim moved the Warden somewhere else (woken at the entry, taken): follow it. Never small moves.</summary>
        private void FollowTheSim()
        {
            if (!PlayerPos(LocalId, out var at)) return;
            var here = player.position;
            float d = new Vector2(here.x - at.X, here.z - at.Y).magnitude;
            if (at.Floor != _floor && Mathf.Abs(here.y - _floor * Storey) < 0.6f && d > 1.5f || d > 4f)
                Respawn(ToUnity(at, 0.05f), player.eulerAngles.y);
        }

        private void Publish()
        {
            var m = Match;
            var events = _net != null ? _net.StoryEvents : m.Events;
            if (events != _publishedFrom || (_net == null && m != _publishedMatch))
            {
                _publishedFrom = events;
                _publishedMatch = m;
                _cursor = _net != null ? 0 : events.Count;
            }
            if (_cursor > events.Count) _cursor = 0;
            while (_cursor < events.Count)
            {
                var e = events[_cursor++];
                if (e.Kind == "placed" && e.Actor == LocalId) _placeAtTick = e.Tick;
                EventRaised?.Invoke(e);
            }
        }

        private void WatchStages()
        {
            var m = Match;
            if (_lastStage != m.Stage)
            {
                _lastStage = m.Stage;
                // the save point between Today and the Deadline (solo: resumable from the drawer)
                if (m.Stage == Stage.Deadline && _net == null && m.Progress.Resume != null)
                {
                    StorySaves.Save(m.Progress);
                    SavePointWritten = true;
                }
            }
            if (Ended)
            {
                if (_endAt >= 0f && Time.unscaledTime >= _endAt)
                {
                    _endAt = -1f;
                    StorySession.EndStage(EndProgress, _wasTomorrow);
                }
                return;
            }
            CaseProgress end = null;
            if (_net != null) end = _net.StoryResult;
            else if (m.Finished) end = m.Progress.Clone();
            if (end == null) return;
            Ended = true;
            EndProgress = end;
            _endAt = Time.unscaledTime + (_net != null ? 3.5f : 4f);
            Debug.Log($"[Story] stage over: {end.Stage}, outcome {end.OutcomeId ?? "-"}, {end.Clues.Count} clues");
        }

        // ---------------------------------------------------------------- tests

        /// <summary>Test only (solo): put the Warden in a room, in the sim at once too.</summary>
        public void TeleportTo(string roomId, float dx = 0f, float dy = 0f)
        {
            var m = Match;
            if (m == null || _net != null) return;
            var c = m.Map.Room(roomId).Center;
            var target = new Vec2(c.X + dx, c.Y + dy, c.Floor);
            var streamer = HollowLaws.Game.Harrow.HarrowStreamer.Instance;
            if (streamer != null) streamer.Expect(target.Floor);          // the target floor streams in before the clock goes on
            Respawn(ToUnity(target, 0.05f), player.eulerAngles.y);
            if (m.Tomorrow != null) { var p = m.Tomorrow.PlayerById(LocalId); p.Pos = p.PrevPos = target; }
            else { var p = m.PlayerById(LocalId); p.Pos = p.PrevPos = target; }
        }

        /// <summary>Test only (solo): run the story on to a story time ("23:00"), the Warden standing still where the sim
        /// has it (its own position each tick: the time jump moves it to the landing, "placed" then moves the character).
        /// People moved a long way in one frame: their views snap.</summary>
        public void RunUntil(string hhmm)
        {
            var m = Match;
            if (m == null || _net != null || m.Tomorrow != null) return;
            int until = m.Scenario.TickAt(hhmm);
            while (m.Tick < until && !m.Finished)
            {
                var p = m.PlayerById(LocalId);
                m.SetInput(LocalId, new PlayerInput { Pos = p != null ? p.Pos : LocalSimPos() });
                m.Step();
            }
            _acc = 0f;
            if (_actors != null) _actors.SnapAt(m.Tick);
        }

        /// <summary>Test only (solo): keep the Echo off the Warden while the test reads the scene.</summary>
        public void Invulnerable(bool on)
        {
            var m = Match;
            if (m?.Tomorrow == null || _net != null) return;
            var p = m.Tomorrow.PlayerById(LocalId);
            if (p != null) p.Invulnerable = on;
        }
    }
}
