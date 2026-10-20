using System;
using System.Collections.Generic;
using System.Globalization;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// One session of a Tomorrow's Files case (research/31 §4), deterministic at 20 Hz like <see cref="Match"/>:
    ///   Tomorrow: the scene after the murder. An inner <see cref="Match"/> runs the Echo with its Laws (the honest-monster
    ///     rules unchanged: the story never moves it or tells it where anyone is); the story adds the case clues, the
    ///     victim's echoes, and wakes the Echo when the crew "understands too much".
    ///   Today, running on into the Deadline: the building alive, two hours before. People follow schedules, notice the
    ///     Wardens and trust them or not; the authored timeline fires when its flags allow; interventions change flags;
    ///     at the end of the Deadline the outcome evaluator says what tomorrow now looks like.
    /// Inputs are player inputs, <see cref="StoryCommand"/>s and (Tomorrow) <see cref="MatchCommand"/>s; outputs are state,
    /// events and the updated <see cref="CaseProgress"/>.
    /// </summary>
    public sealed partial class StoryMatch
    {
        public Content Content { get; }
        public StoryOptions Options { get; }
        public Scenario Scenario { get; }
        public WorldMap Map { get; }
        /// <summary>The case's save, updated as the session goes (a copy of what was passed in).</summary>
        public CaseProgress Progress { get; private set; }
        public Stage Stage { get; private set; }
        /// <summary>Ticks since the session began.</summary>
        public int Tick { get; private set; }
        public bool Finished { get; private set; }
        public OutcomeResult? Outcome { get; private set; }
        public List<SimEvent> Events { get; } = new List<SimEvent>();
        public StoryBots Bots { get; }

        // ---- Tomorrow
        /// <summary>The scene's match (the Echo, its Laws, the Wardens). Null in the living session.</summary>
        public Match? Tomorrow { get; private set; }
        public bool Understood { get; private set; }
        private int _echoNext;

        // ---- Today / Deadline
        public List<StoryPlayer> Players { get; } = new List<StoryPlayer>();
        public List<PersonAgent> People { get; } = new List<PersonAgent>();
        public HashSet<string> Flags { get; } = new HashSet<string>(StringComparer.Ordinal);
        private readonly bool[] _fired;
        public HashSet<string> UsedDialogue { get; } = new HashSet<string>(StringComparer.Ordinal);
        public List<Engagement> Engagements { get; } = new List<Engagement>();
        public List<InterventionRecord> Done { get; } = new List<InterventionRecord>();

        public const float TalkRangeM = 2.5f;
        public const float MaxHumanSpeed = Match.MaxHumanSpeed;

        public StoryMatch(Content content, StoryOptions options, CaseProgress? progress = null)
        {
            Content = content;
            Options = options;
            Scenario = ScenarioLoader.Load(content, options.ScenarioId, options.MapId);
            var mapId = options.MapId ?? Scenario.Def.Map;
            Progress = progress != null ? progress.Clone() : new CaseProgress(Scenario.Id);
            if (Progress.CaseId != Scenario.Id) throw new InvalidOperationException($"progress is for {Progress.CaseId}, not {Scenario.Id}");
            Progress.Resume = null;
            _fired = new bool[Scenario.Events.Count];
            Stage = options.Stage == Stage.Tomorrow ? Stage.Tomorrow : Stage.Today;
            int total = options.Humans + options.Bots;
            if (total < 1 || total > Match.MaxPlayers) throw new ArgumentException("1..5 players");

            if (Stage == Stage.Tomorrow)
            {
                var t = Scenario.Def.Stages.Tomorrow;
                Tomorrow = new Match(content, new MatchOptions
                {
                    Seed = options.Seed, BodyId = t.Body, MapId = mapId, DirectorId = t.Director,
                    Laws = t.Laws != null ? new List<string>(t.Laws) : null, Humans = total, Bots = 0, LogTransitions = false,
                    MapState = t.MapState, Fixtures = t.Fixtures.Count > 0 ? t.Fixtures : null, VictimRoute = VictimRoute(t),
                    ClueRooms = t.LawClueRooms.Count > 0 ? ClueRoomsOn(content.Maps[mapId], t.LawClueRooms) : null,
                });
                Map = Tomorrow.Map;
                InitUnease(content);
            }
            else
            {
                Map = new WorldMap(content.Maps[mapId]);
                if (content.Obstacles.TryGetValue(mapId, out var obstacles)) Map.SetObstacles(obstacles);
                for (int i = 0; i < total; i++)
                {
                    var p = new StoryPlayer("p" + (i + 1), i) { IsBot = i >= options.Humans };
                    var c = Map.Entry.Center;
                    p.Pos = p.PrevPos = new Vec2(c.X + (i % 3 - 1) * 1.2f, c.Y + (i / 3) * 1.2f, c.Floor);
                    Players.Add(p);
                }
                for (int i = 0; i < Scenario.Def.People.Count; i++)
                {
                    var def = Scenario.Def.People[i];
                    var a = new PersonAgent(def, i);
                    if (def.StartRoom == "offsite") a.Offsite = true;
                    else a.Pos = Spot(a, def.StartRoom);
                    People.Add(a);
                }
            }
            Bots = new StoryBots(this);
            InitLeads();
            Emit("stage", "story", Stage == Stage.Tomorrow ? "tomorrow" : "today");
        }

        /// <summary>Resume a saved session (the Today -> Deadline save point, or any snapshot kept in the progress).</summary>
        public static StoryMatch Resume(Content content, CaseProgress progress)
        {
            if (progress.Resume == null) throw new InvalidOperationException("this case save has no session to resume");
            return StorySnapshot.Create(content, progress.Resume);
        }

        // ---------------- clock ----------------

        /// <summary>Story minute now (living session), e.g. 1370 = 22:50. In Tomorrow: the scene's fixed 23:52.</summary>
        public int Minute => Stage == Stage.Tomorrow ? 23 * 60 + 52 : Scenario.MinuteAt(Tick);
        public string Clock => StoryTime.Format(Minute);
        public bool Living => Stage != Stage.Tomorrow;
        /// <summary>How the stage is lit (presentation only; Unity reads it): "afternoon" in case 1's Today, "night" in the
        /// Deadline and in Tomorrow. See <see cref="StoryLight"/> and the stages' <c>light</c> in data/scenarios.</summary>
        public string Light => Scenario.LightOf(Stage);

        // ---------------- the tick ----------------

        public void Step()
        {
            if (Finished) return;
            if (Stage == Stage.Tomorrow) StepTomorrow();
            else if (WaitTargetTick >= 0) RunWait();
            else StepLiving();
        }

        public void Run(int ticks) { for (int i = 0; i < ticks && !Finished; i++) Step(); }

        /// <summary>Run to the end of the session (bots play; humans, if any, stand still).</summary>
        public void RunToEnd() { while (!Finished) Step(); }

        private void StepLiving()
        {
            foreach (var p in Players) p.PrevPos = p.Pos;
            ApplyInput();
            UpdateAway();
            ExpireWaitVotes();
            Bots.TickLiving();
            FireEvents();
            UpdateEngagements();
            TickPeople();
            UpdateLeads(emit: true);
            UpdateHints();
            Tick++;
            if (Tick == Scenario.TodayTicks && Stage == Stage.Today)
            {
                if (Scenario.HasJump) JumpToDeadline();
                Stage = Stage.Deadline;
                Emit("stage", "story", "deadline");
                if (Progress.Stage < CaseStage.TodayDone) Progress.Stage = CaseStage.TodayDone;
                Progress.Interventions.Clear();
                foreach (var d in Done) Progress.Interventions.Add(d.Id);
                Progress.Resume = StorySnapshot.Take(this);           // the save point between Today and the Deadline
            }
            if (Tick >= Scenario.LivingTicks) EndLiving();
        }

        private void EndLiving()
        {
            RecoverLeftovers();
            Outcome = OutcomeEvaluator.Evaluate(Scenario, Flags);
            Finished = true;
            Progress.Stage = CaseStage.Finished;
            Progress.Runs++;
            Progress.OutcomeId = Outcome.Id;
            Progress.Files.Add(Outcome.Id);
            Progress.Interventions.Clear();
            foreach (var d in Done) Progress.Interventions.Add(d.Id);
            Progress.Resume = null;
            Emit("outcome", "story", Outcome.Id);
        }

        // ---------------- input ----------------

        private readonly Dictionary<string, PlayerInput> _input = new Dictionary<string, PlayerInput>(StringComparer.Ordinal);

        /// <summary>Queue a human's input for the next Step (Tomorrow: passed to the scene's match).</summary>
        public void SetInput(string playerId, PlayerInput input)
        {
            if (Tomorrow != null) Tomorrow.SetInput(playerId, input);
            else _input[playerId] = input;
        }

        private void ApplyInput()
        {
            foreach (var p in Players)
            {
                if (!_input.TryGetValue(p.Id, out var i)) continue;
                if (!p.Active || Tick < p.HoldInputUntilTick) continue;      // nobody drives an away Warden (D-21)
                var step = i.Pos - p.Pos;
                float max = MaxHumanSpeed * SimTime.Dt * Math.Max(1, Math.Min(10, i.Ticks));
                float len = step.Length;
                int floor = Math.Abs(i.Pos.Floor - p.Pos.Floor) <= 1 ? i.Pos.Floor : p.Pos.Floor;
                p.Pos = len > max ? new Vec2(p.Pos.X + step.X / len * max, p.Pos.Y + step.Y / len * max, floor) : new Vec2(i.Pos.X, i.Pos.Y, floor);
                p.Facing = i.Facing;
                p.Crouching = i.Crouching && !i.Sprinting;
                p.Sprinting = i.Sprinting && !i.Crouching;
                p.VoiceLevel = Math.Max(0f, Math.Min(1f, i.VoiceLevel));
            }
            _input.Clear();
        }

        // ---------------- queries ----------------

        public StoryPlayer? PlayerById(string? id)
        {
            if (id == null) return null;
            for (int i = 0; i < Players.Count; i++) if (Players[i].Id == id) return Players[i];
            return null;
        }

        public PersonAgent Person(string id) => People[Scenario.PersonIndex(id)];
        public Room RoomOf(Vec2 p) => Map.NearestRoom(p);
        public string RoomIdOf(Vec2 p) => Map.NearestRoom(p).Id;

        /// <summary>Where a person stands in a room: its centre, nudged per person so two people never stack.</summary>
        public Vec2 Spot(PersonAgent a, string roomId)
        {
            var r = Map.Room(roomId);
            var c = r.Center;
            var p = new Vec2(c.X + (a.Index % 3 - 1) * 0.7f, c.Y + ((a.Index / 3) % 2 * 2 - 1) * 0.5f, r.Floor);
            return Map.Unblock(r.Clamp(p));
        }

        public void Emit(string kind, string? actor = null, string? detail = null) =>
            Events.Add(new SimEvent { Tick = Tick, Kind = kind, Actor = actor, Detail = detail });

        public bool HasFlag(string flag) => Flags.Contains(flag);
        public bool Fired(string eventId)
        {
            foreach (var e in Scenario.Events) if (e.Def.Id == eventId) return _fired[e.Index];
            return false;
        }

        // ---------------- fingerprint ----------------

        /// <summary>
        /// Deterministic fingerprint (FNV-1a 64) of the session: every event's tick/kind/actor, the flags, every position's
        /// float bits, and in Tomorrow the scene match's own fingerprint. Same seed + same inputs = same fingerprint.
        /// Event detail text is left out (display text), as in <see cref="Match.Fingerprint"/>.
        /// </summary>
        public string Fingerprint()
        {
            ulong h = 14695981039346656037UL;
            void Mix(string s) { foreach (char c in s) { h ^= c; h *= 1099511628211UL; } h ^= 0xFF; h *= 1099511628211UL; }
            void MixF(float f) => Mix(BitConverter.SingleToInt32Bits(f).ToString(CultureInfo.InvariantCulture));
            foreach (var e in Events) { Mix(e.Tick.ToString(CultureInfo.InvariantCulture)); Mix(e.Kind); Mix(e.Actor ?? ""); }
            var flags = new List<string>(Flags);
            flags.Sort(string.CompareOrdinal);
            foreach (var f in flags) Mix(f);
            foreach (var p in Players) { MixF(p.Pos.X); MixF(p.Pos.Y); Mix(p.Pos.Floor.ToString(CultureInfo.InvariantCulture)); }
            foreach (var a in People) { MixF(a.Pos.X); MixF(a.Pos.Y); Mix(a.Trust.ToString(CultureInfo.InvariantCulture)); }
            if (Tomorrow != null) Mix(Tomorrow.Fingerprint());
            return h.ToString("x16");
        }

        /// <summary>Walk <paramref name="dist"/> metres along a waypoint route (stairs: the waypoint on the next floor is
        /// taken at once, as the bots do, but only one storey per tick). Returns the new position; <paramref name="step"/> advances past reached points.</summary>
        internal static Vec2 Advance(WorldMap map, Vec2 pos, List<Vec2> path, ref int step, float dist, ref float facing)
        {
            while (dist > 0 && step < path.Count)
            {
                var w = path[step];
                if (w.Floor != pos.Floor) { pos = w; step++; break; }     // one storey a tick (the sim's input rule), then walk on
                var aim = map.Steer(pos, w);
                bool steering = aim.X != w.X || aim.Y != w.Y;
                var target = steering ? aim : w;
                float d = Vec2.Distance(pos, target);
                if (d <= dist)
                {
                    pos = target;
                    dist -= d;
                    if (!steering) step++;
                    else if (d < 1e-4f) break;
                    continue;
                }
                var dir = (target - pos).Normalized();
                pos = new Vec2(pos.X + dir.X * dist, pos.Y + dir.Y * dist, pos.Floor);
                facing = (float)Math.Atan2(dir.Y, dir.X);
                dist = 0;
            }
            return pos;
        }
    }
}
