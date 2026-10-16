using System;
using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.AI;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Laws;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim
{
    public sealed class MatchOptions
    {
        public ulong Seed = 1;
        public string BodyId = "body.matron";
        public string MapId = "map.saltmarsh_slice";
        public string DirectorId = "director.default";
        public string ControllerId = "controller.default";
        /// <summary>Force a specific Law set (ids). The last Law becomes the hidden one if it can be hidden.</summary>
        public List<string>? Laws;
        public int Bots = 4;
        /// <summary>Human players (p1..pN, driven by SetInput); bots take the ids after them.</summary>
        public int Humans;
        /// <summary>Scenario mode: no director, no objectives, players are static and invulnerable.</summary>
        public bool ScenarioMode;
        public bool LogTransitions = true;
        /// <summary>The map's state to play in (Harrow Court: state.tomorrow = dark, the lift stuck); null: as built.</summary>
        public string? MapState;
        /// <summary>World objects the Echo's Laws read (clocks, mirrors, a safelight): a case's dressing of the scene.</summary>
        public List<FixtureDef>? Fixtures;
        /// <summary>The victim's last movements (a case's echoes) as rooms at scene ticks: what law.repeats_victims_route follows.</summary>
        public List<RouteStopDef>? VictimRoute;
        /// <summary>Only these rooms' clue sockets hold Law clues (a story scene: where the crew will look); null: any.</summary>
        public List<string>? ClueRooms;
    }

    public enum MatchOutcome { Running, Bound, Wiped, TimedOut }

    /// <summary>A placed clue on the map.</summary>
    public sealed class PlacedClue
    {
        public ClueDef Clue = null!;
        public string LawId = "";
        public bool Decoy;
        public string RoomId = "";
        public bool Found;
        public bool AvailableFromStart = true;
        /// <summary>Behaviour clues are not searched for: a player must see the Law act (Match.Witness).</summary>
        public bool NeedsWitness => !Decoy && Clue.Type == "behaviour";
    }

    public sealed class PlacedComponent
    {
        public string ItemId = "";
        public string RoomId = "";
        public string? CarriedBy;
        public bool Delivered;
    }

    /// <summary>
    /// One match of Hollow Laws: the whole deterministic simulation.
    /// Inputs come from bots (headless) or from the Unity adapter (commands); outputs are state + events.
    /// </summary>
    public sealed partial class Match
    {
        public Content Content { get; }
        public MatchOptions Options { get; }
        public WorldMap Map { get; }
        public WorldState World { get; }
        public BodyDef Body { get; }
        public DirectorDef DirectorDef { get; }
        public ControllerDef Controller { get; }
        public Entity Entity { get; }
        public List<Player> Players { get; } = new List<Player>();
        public List<LawModule> Laws { get; } = new List<LawModule>();
        public EntityBrain Brain { get; }
        public Director Director { get; }
        public Bots Bots { get; }
        /// <summary>True when a person plays (bots then assist instead of solving the case for them).</summary>
        public bool HasHuman => Players.Exists(p => !p.IsBot);
        private readonly Dictionary<string, int> _botNextFind = new Dictionary<string, int>();
        public int Tick { get; private set; }
        public float Time => Tick * SimTime.Dt;
        public List<SimEvent> Events { get; } = new List<SimEvent>();
        public List<Noise> Noises { get; } = new List<Noise>();
        public MatchOutcome Outcome { get; private set; } = MatchOutcome.Running;

        // RNG per subsystem
        public Rng RngSetup { get; }
        public Rng RngEntity { get; }
        public Rng RngDirector { get; }
        public Rng RngBots { get; }

        // Objectives
        public string LairRoomId { get; private set; } = "";
        public bool AnchorFound { get; set; }
        public List<PlacedClue> Clues { get; } = new List<PlacedClue>();
        public List<PlacedComponent> Components { get; } = new List<PlacedComponent>();
        public Dictionary<string, float> BoardConfidence { get; } = new Dictionary<string, float>();
        public HashSet<string> MarkedLaws { get; } = new HashSet<string>();
        public int WrongMarks { get; private set; }
        /// <summary>Seconds (sampled once a second) while she was active, and how many of those she could threaten someone.</summary>
        public int ActiveSamples { get; private set; }
        public int ThreatSamples { get; private set; }
        /// <summary>Share of her active time in which she could reach an exposed Warden (design rule: counters are windows, not walls).</summary>
        public float ThreatUptime => ActiveSamples == 0 ? 0f : ThreatSamples / (float)ActiveSamples;
        /// <summary>Walkable distance within which she counts as a threat.</summary>
        public const float ThreatRadiusM = 25f;
        public bool HiddenLawRevealed { get; private set; }
        public float BindProgressS { get; set; }
        public int BindStep { get; private set; }
        public bool BindingStarted { get; private set; }
        public int Escapes { get; set; }
        public int HideEscapes { get; set; }
        public Dictionary<string, int> AbilityCounts { get; } = new Dictionary<string, int>();

        public const float BindStepS = 8f;
        public const int BindSteps = 3;

        public Match(Content content, MatchOptions options)
        {
            Content = content;
            Options = options;
            RngSetup = Rng.For(options.Seed, "setup");
            RngEntity = Rng.For(options.Seed, "entity");
            RngDirector = Rng.For(options.Seed, "director");
            RngBots = Rng.For(options.Seed, "bots");
            Map = new WorldMap(content.Maps[options.MapId]);
            if (content.Obstacles.TryGetValue(options.MapId, out var obstacles)) Map.SetObstacles(obstacles);
            World = new WorldState(Map);
            World.Expired = (kind, id) => Emit(kind, "world", id);
            SetupEcho();
            Body = content.Bodies[options.BodyId];
            DirectorDef = content.Directors.TryGetValue(options.DirectorId, out var dd) ? dd : new DirectorDef();
            Controller = content.Controllers.TryGetValue(options.ControllerId, out var cd) ? cd : new ControllerDef();
            Entity = new Entity(Body);
            Brain = new EntityBrain(this);
            Director = new Director(this);
            Bots = new Bots(this);

            ChooseLaws();
            if (!options.ScenarioMode)
            {
                SetupObjectives();
                for (int i = 0; i < options.Humans + options.Bots; i++)
                {
                    var p = new Player("p" + (i + 1), i) { IsBot = i >= options.Humans, WakeUpsLeft = DirectorDef.SoloWakeUps };
                    p.Pos = p.PrevPos = Jitter(Map.Entry.Center, i);
                    Players.Add(p);
                }
                var lair = Map.Room(LairRoomId);
                Entity.Pos = Entity.StartPos = lair.Center;
                Entity.State = EntityState.Dormant;
            }
            foreach (var l in Laws) l.Init(this);
            SetupHash = ComputeSetupHash();
        }

        // ---------------- setup ----------------

        private void ChooseLaws()
        {
            List<LawDef> chosen;
            if (Options.Laws != null)
            {
                chosen = Options.Laws.Select(id => Content.Laws[id]).ToList();
            }
            else
            {
                var pool = Body.LawPool.Where(Content.Laws.ContainsKey).Select(id => Content.Laws[id]).ToList();
                chosen = new List<LawDef>();
                for (int attempt = 0; attempt < 500 && chosen.Count == 0; attempt++)
                {
                    var pick = pool.OrderBy(_ => RngSetup.NextUInt()).Take(3).ToList();
                    if (IsPlayableSet(pick)) chosen = pick;
                }
                if (chosen.Count == 0) throw new InvalidOperationException("No playable Law set in pool");
            }

            // Hidden Law: the last one that can be hidden (forced sets put it last).
            int hiddenIdx = -1;
            for (int i = chosen.Count - 1; i >= 0; i--)
                if (chosen[i].CanBeHidden) { hiddenIdx = i; break; }
            if (Options.ScenarioMode) hiddenIdx = -1;
            for (int i = 0; i < chosen.Count; i++)
            {
                var mod = LawRegistry.Create(chosen[i]);
                mod.IsHidden = i == hiddenIdx && chosen.Count == 3;
                Laws.Add(mod);
            }
        }

        public static bool IsPlayableSet(IList<LawDef> set)
        {
            var ids = new HashSet<string>(set.Select(l => l.Id));
            foreach (var l in set)
                foreach (var c in l.Conflicts)
                    if (ids.Contains(c.Law)) return false;
            // need one hideable Law with the other two visible-capable
            return set.Any(h => h.CanBeHidden && set.Where(o => o != h).All(o => o.CanBeVisible));
        }

        private void SetupObjectives()
        {
            var lairs = Map.Rooms.Where(r => r.Def.LairCandidate).ToList();
            LairRoomId = lairs.Count > 0 ? lairs[RngSetup.Next(lairs.Count)].Id : Map.Hub.Id;

            // Clue sockets: one entry per socket.
            var clueSlots = Map.Rooms.Where(r => Options.ClueRooms == null || Options.ClueRooms.Contains(r.Id))
                .SelectMany(r => Enumerable.Repeat(r.Id, r.Def.ClueSockets)).OrderBy(_ => RngSetup.NextUInt()).ToList();
            int slot = 0;
            foreach (var law in Laws)
            {
                var clues = law.Def.Clues.ToList();
                for (int i = 0; i < clues.Count && slot < clueSlots.Count; i++)
                {
                    // Hidden Law: only its weakest clue is out at the start; the rest appear at the reveal.
                    bool early = !law.IsHidden || i == clues.Count - 1;
                    Clues.Add(new PlacedClue { Clue = clues[i], LawId = law.Def.Id, RoomId = clueSlots[slot++], AvailableFromStart = early });
                }
            }
            // Decoys: clues from Laws not in play, so deduction can go wrong.
            var inPlay = new HashSet<string>(Laws.Select(l => l.Def.Id));
            var decoyLaws = Body.LawPool.Where(id => !inPlay.Contains(id) && Content.Laws.ContainsKey(id)).OrderBy(_ => RngSetup.NextUInt()).Take(2);
            foreach (var id in decoyLaws)
            {
                if (slot >= clueSlots.Count) break;
                var def = Content.Laws[id];
                var weakest = def.Clues.OrderBy(c => c.Strength).First();
                Clues.Add(new PlacedClue { Clue = weakest, LawId = id, Decoy = true, RoomId = clueSlots[slot++] });
            }

            var compSlots = Map.Rooms.SelectMany(r => Enumerable.Repeat(r.Id, r.Def.ComponentSockets)).OrderBy(_ => RngSetup.NextUInt()).ToList();
            int cs = 0;
            if (compSlots.Count == 0) return;                // a map with no component sockets (a story scene): no binding items
            foreach (var law in Laws)
                foreach (var item in law.Def.BindingComponents.Take(1))
                    Components.Add(new PlacedComponent { ItemId = item, RoomId = compSlots[cs++ % compSlots.Count] });
        }

        private Vec2 Jitter(Vec2 c, int i) => new Vec2(c.X + (i % 3 - 1) * 1.2f, c.Y + (i / 3) * 1.2f, c.Floor);

        // ---------------- queries used by AI and Laws ----------------

        public Player? PlayerById(string? id)
        {
            if (id == null) return null;
            for (int i = 0; i < Players.Count; i++) if (Players[i].Id == id) return Players[i];   // no closure: views call this every frame
            return null;
        }
        public LawModule? Law(string module) => Laws.FirstOrDefault(l => l.Def.Module == module);
        public bool HasLaw(string module) => Laws.Any(l => l.Def.Module == module);
        public Room RoomOf(Vec2 p) => Map.NearestRoom(p);

        /// <summary>
        /// One sample of "could she threaten someone right now": an exposed Warden in her room, or (if she is free to move)
        /// one she can walk to within ThreatRadiusM by doors she may pass.
        /// </summary>
        private void SampleThreat()
        {
            if (Entity.Bound || Entity.State == EntityState.Dormant) return;
            ActiveSamples++;
            var here = RoomOf(Entity.Pos);
            bool canMove = EntityCanMove();
            foreach (var p in Players)
            {
                if (!p.Active || p.HiddenIn != null) continue;
                if (RoomOf(p.Pos) == here || (canMove && Map.PathLength(Entity.Pos, p.Pos, d => EntityDoorPassable(d, true), out _) <= ThreatRadiusM))
                {
                    ThreatSamples++;
                    return;
                }
            }
        }

        public bool EntityDoorPassable(Door door, bool allowBackstage)
        {
            if (door.Backstage && !(allowBackstage && Body.CanUseBackstage)) return false;
            if (World.LockedDoors.Contains(door.Id)) return false;
            foreach (var l in Laws) if (!l.DoorPassable(this, door)) return false;
            return true;
        }

        public bool PlayerDoorPassable(Door door) => World.DoorOpenForPlayers(door);

        /// <summary>
        /// The rule for anything that fills a doorway (moved beds, furniture): allowed only if nobody stands in it and
        /// every room the Wardens can walk to now stays reachable from the entry, so no one is ever shut in or cut off.
        /// </summary>
        public bool CanBlockForPlayers(Door door)
        {
            if (door.Backstage || !World.DoorOpenForPlayers(door)) return false;
            foreach (var p in Players)
            {
                if (!p.Present) continue;
                if ((p.Pos.Floor == door.A.Floor || p.Pos.Floor == door.B.Floor) && Vec2.Distance(p.Pos, door.PointIn(door.A)) < 1.6f) return false;
            }
            int now = Map.ReachableRooms(Map.Entry, World.DoorOpenForPlayers);
            int after = Map.ReachableRooms(Map.Entry, d => d != door && World.DoorOpenForPlayers(d));
            return after == now;
        }

        public bool EntityCanMove()
        {
            foreach (var l in Laws) if (!l.AllowMove(this)) return false;
            return true;
        }

        /// <summary>True if this player is looking at the entity with clear line of sight (server-evaluated).</summary>
        public bool IsWatching(Player p, float maxDist = 30f, float maxAngleDeg = 35f)
        {
            if (!p.Active || p.HiddenIn != null || Entity.InStructure) return false;   // nobody watches it inside a shaft
            float d = Vec2.Distance(p.Pos, Entity.Pos);
            if (d > maxDist) return false;
            if (!Map.LineOfSight(p.Pos, Entity.Pos, World.DoorOpenForPlayers)) return false;
            float heading = Vec2.Heading(p.Pos, Entity.Pos);
            return d < 1.0f || Angles.Delta(heading, p.Facing) <= maxAngleDeg * Angles.Deg2Rad;
        }

        /// <summary>True if the player carries this item (a picked-up component, or a scenario inventory item).</summary>
        public bool IsCarrying(Player p, string itemId)
        {
            if (p.Inventory.Contains(itemId)) return true;
            foreach (var c in Components)
                if (c.CarriedBy == p.Id && c.ItemId == itemId) return true;
            return false;
        }

        /// <summary>No other active Warden within 8 m (for lone_only clues).</summary>
        public bool IsAlone(Player p)
        {
            foreach (var o in Players)
                if (o != p && o.Active && Vec2.Distance(o.Pos, p.Pos) < 8f) return false;
            return true;
        }

        /// <summary>True while this Law still has a behaviour clue that someone could witness.</summary>
        public bool WantsWitness(LawModule law)
        {
            foreach (var c in Clues)
                if (!c.Found && c.NeedsWitness && c.AvailableFromStart && c.LawId == law.Def.Id) return true;
            return false;
        }

        /// <summary>This player can see the entity: same floor, within range, clear line of sight, not disguised.</summary>
        public bool SeesEntity(Player p, float maxDist)
        {
            if (!p.Active || p.HiddenIn != null || Entity.Disguised || Entity.InStructure || p.Pos.Floor != Entity.Pos.Floor) return false;
            return Vec2.Distance(p.Pos, Entity.Pos) <= maxDist && Map.LineOfSight(p.Pos, Entity.Pos, World.DoorOpenForPlayers);
        }

        /// <summary>A player saw a Law act: they get its behaviour clue, if one is still unfound (lone_only respected).</summary>
        public void Witness(LawModule law, Player p)
        {
            foreach (var c in Clues)
            {
                if (c.Found || !c.NeedsWitness || !c.AvailableFromStart || c.LawId != law.Def.Id) continue;
                if (c.Clue.LoneOnly && !IsAlone(p)) continue;
                CreditClue(c, p, " (witnessed)");
            }
        }

        private void CreditClue(PlacedClue c, Player p, string note)
        {
            c.Found = true;
            BoardConfidence[c.LawId] = (BoardConfidence.TryGetValue(c.LawId, out var v) ? v : 0f) + c.Clue.Strength;
            Emit("clue_found", p.Id, $"{c.Clue.Id} -> {c.LawId}{note}");
        }

        public bool AnyoneWatching(float maxDist = 30f, float maxAngleDeg = 35f) =>
            Players.Any(p => IsWatching(p, maxDist, maxAngleDeg));

        public bool RoomObserved(Room room) =>
            Players.Any(p => p.Active && p.HiddenIn == null && (RoomOf(p.Pos) == room ||
                Map.LineOfSight(p.Pos, room.Center, World.DoorOpenForPlayers)));

        public float MenaceGainMult()
        {
            float m = 1f;
            foreach (var l in Laws) m *= l.MenaceGainMult(this);
            return m;
        }

        public void Emit(string kind, string? actor = null, string? detail = null)
        {
            Events.Add(new SimEvent { Tick = Tick, Kind = kind, Actor = actor, Detail = detail });
        }

        public void FireAbility(string ability, string? detail = null)
        {
            AbilityCounts[ability] = AbilityCounts.TryGetValue(ability, out var n) ? n + 1 : 1;
            Emit("ability", "entity", ability + (detail != null ? " " + detail : ""));
        }

        public void MakeNoise(Vec2 pos, float loudness, string category, string? source)
        {
            Noises.Add(new Noise { Pos = pos, Loudness = loudness, Category = category, SourcePlayer = source, Tick = Tick });
        }

        // ---------------- the tick ----------------

        public void Step()
        {
            if (Outcome != MatchOutcome.Running) return;
            Noises.Clear();
            foreach (var p in Players)
            {
                p.PrevPos = p.Pos;
                if (p.Present) p.VisitedRooms.Add(RoomOf(p.Pos).Id);
            }
            World.Tick();
            Links?.Tick();
            UpdateAway();

            ApplyHumanInput();
            if (!Options.ScenarioMode) Bots.Tick();
            GeneratePlayerNoise();
            RecordTrails();
            if (!Options.ScenarioMode) Director.Tick();
            foreach (var l in Laws) l.Tick(this);
            Brain.Tick();
            if (!Options.ScenarioMode)
            {
                UpdateDowned();
                UpdateObjectives();
                if (Tick % SimTime.Seconds(1) == 0) SampleThreat();
                CheckOutcome();
            }
            Tick++;
        }

        /// <summary>Fastest a human may move per second; anything faster is clamped (the sim is authoritative).</summary>
        public const float MaxHumanSpeed = 5f;
        private readonly Dictionary<string, PlayerInput> _input = new Dictionary<string, PlayerInput>();

        /// <summary>Queue a human player's input for the next Step. Only a voice LEVEL reaches the sim, never audio.</summary>
        public void SetInput(string playerId, PlayerInput input) => _input[playerId] = input;

        private void ApplyHumanInput()
        {
            foreach (var kv in _input)
            {
                var p = PlayerById(kv.Key);
                if (p == null || p.IsBot || p.Away || !p.Active) continue;   // away: out of play
                var i = kv.Value;
                p.Facing = i.Facing;
                // staggered by a hit, or hiding: the body stays where it is (the view may still turn)
                if (Tick < p.StunnedUntilTick || p.HiddenIn != null) continue;
                // speed is checked on the ground plan only: the floor is not distance (owner 2026-10-14: upstairs, READ and
                // HIDE did nothing because the 4 m floor step counted as movement, so the sim never let anyone reach floor 1)
                var step = i.Pos - p.Pos;
                float max = MaxHumanSpeed * SimTime.Dt * Math.Max(1, Math.Min(10, i.Ticks));
                float len = step.Length;
                int floor = Math.Abs(i.Pos.Floor - p.Pos.Floor) <= 1 ? i.Pos.Floor : p.Pos.Floor;   // one storey at a time (a stair)
                p.Pos = len > max ? new Vec2(p.Pos.X + step.X / len * max, p.Pos.Y + step.Y / len * max, floor) : new Vec2(i.Pos.X, i.Pos.Y, floor);
                p.Facing = i.Facing;
                p.Crouching = i.Crouching && !i.Sprinting;
                p.Sprinting = Rules.Stamina.Step(ref p.Stamina, ref p.Exhausted, i.Sprinting && !i.Crouching, SimTime.Dt, Controller.Stamina);
                p.VoiceLevel = Math.Max(0f, Math.Min(1f, i.VoiceLevel));
                if (i.SaidName) p.SaidNameTick = Tick;
            }
            _input.Clear();
        }

        /// <summary>
        /// Deterministic fingerprint of the match so far (FNV-1a 64): every event's tick/kind/actor plus the exact float bits
        /// of every position. The same seed must give the same fingerprint on .NET, Mono and IL2CPP (multiplayer depends on it).
        /// Event detail text is left out on purpose: it is display text and may format numbers by locale.
        /// </summary>
        public string Fingerprint() => Hash(includePositionBits: true);

        /// <summary>
        /// Fingerprint of what happened (event tick/kind/actor and every player's life state), without float bits.
        /// Must be identical across runtimes: .NET, Unity's Mono and IL2CPP keep float intermediates at different
        /// precisions, so positions may differ in the last bits but the match must not (checked in Unity's EditMode tests).
        /// </summary>
        public string EventFingerprint() => Hash(includePositionBits: false);

        private string Hash(bool includePositionBits)
        {
            ulong h = 14695981039346656037UL;
            void Mix(string s) { foreach (char c in s) { h ^= c; h *= 1099511628211UL; } h ^= 0xFF; h *= 1099511628211UL; }
            void MixF(float f) => Mix(BitConverter.SingleToInt32Bits(f).ToString(System.Globalization.CultureInfo.InvariantCulture));
            foreach (var e in Events) { Mix(e.Tick.ToString(System.Globalization.CultureInfo.InvariantCulture)); Mix(e.Kind); Mix(e.Actor ?? ""); }
            if (includePositionBits) { MixF(Entity.Pos.X); MixF(Entity.Pos.Y); }
            foreach (var p in Players)
            {
                if (includePositionBits) { MixF(p.Pos.X); MixF(p.Pos.Y); }
                Mix(p.Life.ToString());
            }
            return h.ToString("x16");
        }

        public void Run(int ticks) { for (int i = 0; i < ticks && Outcome == MatchOutcome.Running; i++) Step(); }

        private void GeneratePlayerNoise()
        {
            foreach (var p in Players)
            {
                if (!p.Active) continue;
                if (p.VoiceLevel > 0.05f && Tick % 5 == 0) MakeNoise(p.Pos, p.VoiceLevel, "voice", p.Id);
                if (p.SaidNameTick == Tick) MakeNoise(p.Pos, Math.Max(0.5f, p.VoiceLevel), "voice_keyword", p.Id);
                if (p.Moved && Tick % 4 == 0)
                    MakeNoise(p.Pos, Controller.Noise.For(p.Crouching, p.Sprinting), p.Sprinting ? "footstep_run" : p.Crouching ? "footstep_crouch" : "footstep_walk", p.Id);
            }
        }

        // ---------------- damage, downed, revive, echo ----------------

        public void HitPlayer(Player p, string effect, float stunS = 0f)
        {
            if (p.Invulnerable || !p.Active) return;
            if (stunS > 0f) p.StunnedUntilTick = Tick + SimTime.Seconds(stunS);
            if (effect == "injure" && p.Life == LifeState.Healthy)
            {
                p.Life = LifeState.Injured;
                Emit("injured", p.Id);
                return;
            }
            p.Life = LifeState.Downed;
            p.Downs++;
            p.BleedOutTicks = SimTime.Seconds(Math.Max(10f, 30f - 10f * (p.Downs - 1)));
            p.HiddenIn = null;
            // drop carried components where they fell
            foreach (var c in Components.Where(c => c.CarriedBy == p.Id)) { c.CarriedBy = null; c.RoomId = RoomOf(p.Pos).Id; }
            Emit("downed", p.Id, $"downs={p.Downs}");
            // alone, a capture is not the end yet: you wake at the entry (Granny-style), until the wake-ups run out
            bool alone = !Players.Any(o => o != p && o.Active);
            if (alone && p.WakeUpsLeft > 0) p.WakeAtTick = Tick + SimTime.Seconds(6);
            Director.OnPlayerDowned(p);
        }

        private void UpdateDowned()
        {
            foreach (var p in Players)
            {
                if (p.Life != LifeState.Downed || p.Away) continue;   // away: frozen, out of play
                if (p.WakeAtTick >= 0 && Tick >= p.WakeAtTick)
                {
                    p.WakeAtTick = -1;
                    p.WakeUpsLeft--;
                    p.Life = LifeState.Injured;
                    p.Pos = p.PrevPos = Jitter(Map.Entry.Center, 0);
                    p.ProtectedUntilTick = Tick + SimTime.Seconds(15);
                    p.Stamina = Player.MaxStamina;
                    p.Exhausted = false;
                    Emit("woke_up", p.Id, $"{p.WakeUpsLeft} left");
                    continue;
                }
                if (p.WakeAtTick >= 0) continue;                 // out cold, not bleeding out
                var helper = Players.FirstOrDefault(o => o != p && o.Active && Vec2.Distance(o.Pos, p.Pos) < 1.5f);
                if (helper != null)
                {
                    if (++p.ReviveProgressTicks >= SimTime.Seconds(4))
                    {
                        p.Life = LifeState.Injured;
                        p.ReviveProgressTicks = 0;
                        p.ProtectedUntilTick = Tick + SimTime.Seconds(25);
                        Emit("revived", p.Id, "by " + helper.Id);
                    }
                    continue;
                }
                p.ReviveProgressTicks = 0;
                if (--p.BleedOutTicks <= 0)
                {
                    p.Life = LifeState.Echo;
                    Emit("echo", p.Id, "bled out; now an echo");
                }
            }
        }

        // ---------------- objectives ----------------

        private void UpdateObjectives()
        {
            // hidden Law reveal (~minute 10): omen + its remaining clues appear
            if (!HiddenLawRevealed && Time >= DirectorDef.Timeline.HiddenLawRevealS)
            {
                HiddenLawRevealed = true;
                var hidden = Laws.FirstOrDefault(l => l.IsHidden);
                foreach (var c in Clues) c.AvailableFromStart = true;
                Emit("hidden_law_reveal", "director", hidden?.Def.LateTell ?? "omen");
            }

            foreach (var p in Players.Where(p => p.Active))
            {
                var room = RoomOf(p.Pos);
                if (!AnchorFound && room.Id == LairRoomId)
                {
                    AnchorFound = true;
                    Emit("anchor_found", p.Id, room.Id);
                }
                // clues: bots search by lingering in a room; humans find a clue by reading it (Inspect)
                foreach (var c in Clues)
                {
                    if (!p.IsBot) break;                // people read clues (Inspect); AI teammates search by lingering
                    if (c.Found || c.NeedsWitness || !c.AvailableFromStart || c.RoomId != room.Id) continue;
                    if (c.Clue.LoneOnly && !IsAlone(p)) continue;
                    // searching takes time: 6 s for a strong clue up to 12 s for a faint one
                    // thresholds in whole ticks: float seconds compare differently on .NET and Mono at the boundary
                    // with a human in the team, teammates are slow and patient (owner 2026-10-14: "they found clues and
                    // bindings while I was still reading notes"): four times the search, one find per two minutes each
                    bool assisting = HasHuman;
                    float searchS = (6f + 6f * (1f - c.Clue.Strength)) * (assisting ? 4f : 1f);
                    if (Bots.TicksInRoom(p) < SimTime.Seconds(searchS)) continue;
                    if (assisting && _botNextFind.TryGetValue(p.Id, out var nextFind) && Tick < nextFind) continue;
                    CreditClue(c, p, c.Decoy ? " (decoy)" : "");
                    if (assisting) _botNextFind[p.Id] = Tick + SimTime.Seconds(120);
                }
                // components: pick up
                foreach (var comp in Components)
                {
                    if (comp.CarriedBy == null && !comp.Delivered && comp.RoomId == room.Id && Bots.WantsComponent(p, comp))
                    {
                        comp.CarriedBy = p.Id;
                        Emit("component_picked", p.Id, comp.ItemId);
                        Director.OnComponentPicked();
                    }
                }
            }

            // binding: all components in the anchor room + a channeler present
            var anchor = Map.Room(LairRoomId);
            var channelers = Players.Where(p => p.Active && RoomOf(p.Pos) == anchor).ToList();
            foreach (var comp in Components.Where(c => c.CarriedBy != null && !c.Delivered))
            {
                var carrier = PlayerById(comp.CarriedBy)!;
                if (carrier.Active && RoomOf(carrier.Pos) == anchor) { comp.Delivered = true; comp.CarriedBy = null; comp.RoomId = anchor.Id; Emit("component_delivered", carrier.Id, comp.ItemId); }
            }
            bool allDelivered = Components.Count > 0 && Components.All(c => c.Delivered);
            // all three Laws must be known: the hidden one can only be confirmed after its reveal (~10 min)
            bool marksDone = Laws.All(l => MarkedLaws.Contains(l.Def.Id));
            if (allDelivered && marksDone && AnchorFound && channelers.Count > 0 && !Entity.Bound)
            {
                if (!BindingStarted) { BindingStarted = true; Emit("binding_started", channelers[0].Id); Director.OnBindingStarted(); }
                BindProgressS += SimTime.Dt * Math.Min(2, channelers.Count) * 0.75f;
                int step = (int)(BindProgressS / BindStepS);
                if (step > BindStep && step <= BindSteps)
                {
                    BindStep = step;
                    Emit("binding_step", channelers[0].Id, $"{BindStep}/{BindSteps}");
                    Brain.OnBindingStep();
                }
                if (BindStep >= BindSteps)
                {
                    Entity.Bound = true;
                    Emit("bound", "team", Map.Room(LairRoomId).Def.Name);
                }
            }

            // escape after binding
            if (Entity.Bound)
            {
                foreach (var p in Players.Where(p => p.Active && RoomOf(p.Pos) == Map.Escape))
                {
                    p.Life = LifeState.Escaped;
                    Escapes++;
                    Emit("escaped", p.Id);
                }
            }
        }

        /// <summary>
        /// A player reads a clue they found (the human way to search: walk up to the note and read it; bots search by
        /// lingering in the room). Only from inside the clue's room, only clues that are out, never behaviour clues
        /// (those must be witnessed), and lone-only clues only when alone. Returns true when the clue was credited.
        /// </summary>
        public bool Inspect(string playerId, int clueIndex)
        {
            var p = PlayerById(playerId);
            if (p == null || !p.Active || clueIndex < 0 || clueIndex >= Clues.Count) return false;
            var c = Clues[clueIndex];
            if (c.Found || c.NeedsWitness || !c.AvailableFromStart) return false;
            // in the clue's room, or within a metre of it (a doorway, a wall): a player looking at the note must be able to read it
            var room = Map.Room(c.RoomId);
            bool near = p.Pos.Floor == room.Floor && p.Pos.X > room.X - 1f && p.Pos.X < room.X + room.W + 1f && p.Pos.Y > room.Y - 1f && p.Pos.Y < room.Y + room.D + 1f;
            if (RoomOf(p.Pos).Id != c.RoomId && !near) return false;
            if (c.Clue.LoneOnly && !IsAlone(p)) return false;
            CreditClue(c, p, c.Decoy ? " (decoy)" : "");
            return true;
        }

        /// <summary>
        /// A player hides (under a bed, in a wardrobe, a tub...): within 1.8 m of the hiding place on the same floor. Hidden,
        /// she cannot see or reach them; but if she sees them go in, she remembers the place and will open it.
        /// </summary>
        public bool Hide(string playerId, string hideId)
        {
            var p = PlayerById(playerId);
            if (p == null || !p.Active || p.HiddenIn != null) return false;
            foreach (var room in Map.Rooms)
                foreach (var h in room.Def.Hides)
                {
                    if (h.Id != hideId) continue;
                    var at = new Vec2(h.Pos[0], h.Pos[1], room.Floor);
                    if (p.Pos.Floor != room.Floor || Vec2.Distance(p.Pos, at) > 1.8f) return false;
                    p.HiddenIn = hideId;
                    p.Pos = p.PrevPos = at;
                    if (Entity.MemoryOf(p.Id).SeenNow) Entity.SawHide.Add(hideId);
                    Emit("hid", p.Id, hideId);
                    return true;
                }
            return false;
        }

        /// <summary>Come out of hiding. Slipping away from her this way counts toward her learning to check hiding places.</summary>
        public bool Unhide(string playerId)
        {
            var p = PlayerById(playerId);
            if (p == null || p.HiddenIn == null) return false;
            if (Entity.TargetId == null && Entity.LastChasedId == p.Id) HideEscapes++;
            Emit("unhid", p.Id, p.HiddenIn);
            p.HiddenIn = null;
            return true;
        }

        /// <summary>
        /// A Warden's own counters (owner 2026-10-14: "salt on a door, but there is no salt and I can't spread it"). Anyone
        /// can try any of them, whatever the Laws are: that is how a hunch is tested. Each wears off; the bell is loud.
        ///   salt_take  at a room's salt bin: a pouch, enough for three lines
        ///   salt       at a doorway with a salt line socket, carrying salt (target = the door)
        ///   candles    in a room with candle sconces
        ///   bell       in a room with the call bell, or anywhere carrying the bell clapper
        ///   valve      in the room that holds that valve (target = the valve)
        /// </summary>
        public bool UseCounter(string playerId, string kind, string? target = null)
        {
            var p = PlayerById(playerId);
            if (p == null || !p.Active || p.HiddenIn != null || Tick < p.StunnedUntilTick) return false;
            var room = RoomOf(p.Pos);
            switch (kind)
            {
                case "salt_take":
                    if (room.Feature("salt_bin") == 0 || p.SaltLeft > 0) return false;
                    p.SaltLeft = (int)ItemParam("item.salt_pouch", 3);
                    Emit("salt_taken", p.Id, room.Id);
                    return true;
                case "salt":
                    if (p.SaltLeft <= 0 && !IsCarrying(p, "item.salt_pouch")) return false;
                    var door = Map.Doors.FirstOrDefault(d => d.Id == target);
                    if (door == null || !door.Def.SaltSocket || World.Salted(door)) return false;
                    if ((door.A.Floor != p.Pos.Floor) || Vec2.Distance(door.PointIn(door.A), p.Pos) > 2f) return false;
                    World.LaySalt(door.Id, SimTime.Seconds(LawParam("law.cannot_cross_salt", "line_duration_s", 90)));
                    if (p.SaltLeft > 0) p.SaltLeft--;
                    Emit("salt_line", p.Id, door.Id);
                    return true;
                case "candles":
                    if (room.Feature("candle_sconce") == 0) return false;
                    if (!World.LightCandles(room.Id, SimTime.Seconds(LawParam("law.blind_to_candlelight", "candle_burn_s", 60)))) return false;
                    Emit("candle_lit", p.Id, room.Id);
                    return true;
                case "bell":
                    if (World.BellRinging || (room.Feature("bell") == 0 && !IsCarrying(p, "item.bell_clapper"))) return false;
                    World.RingBell(SimTime.Seconds(2));
                    MakeNoise(p.Pos, 0.9f, "bell", p.Id);
                    Emit("bell_rung", p.Id, room.Id);
                    return true;
                case "valve":
                    if (!Map.Def.Valves.Any(v => v.Id == target && v.Room == room.Id)) return false;
                    if (!World.OpenValve(target!, SimTime.Seconds(LawParam("law.cannot_cross_running_water", "channel_duration_s", 60)))) return false;
                    Emit("valve_opened", p.Id, target);
                    return true;
            }
            return UseFixture(p, room, kind, target);
        }

        private float LawParam(string lawId, string key, float fallback) =>
            Content.Laws.TryGetValue(lawId, out var l) ? l.P(key, fallback) : fallback;

        private float ItemParam(string itemId, float fallback) =>
            Content.Items.TryGetValue(itemId, out var i) && i.Uses > 0 ? i.Uses : fallback;

        /// <summary>The tutorial's cue: she wakes now (only if still asleep). Never moves her or tells her where anyone is.</summary>
        public void WakeEntity(string reason)
        {
            if (Entity.State != EntityState.Dormant) return;
            Brain.ChangeTo(EntityState.Patrol, reason);
            Emit("woken", null, reason);
        }

        /// <summary>Team marks a Law on the case board. Wrong marks cost menace and draw a card.</summary>
        public bool MarkLaw(string lawId, string byPlayer)
        {
            if (MarkedLaws.Contains(lawId)) return true;
            bool correct = Laws.Any(l => l.Def.Id == lawId && !l.IsHidden) ||
                           (HiddenLawRevealed && Laws.Any(l => l.Def.Id == lawId));
            if (correct)
            {
                MarkedLaws.Add(lawId);
                Emit("law_marked", byPlayer, lawId);
                return true;
            }
            WrongMarks++;
            BoardConfidence[lawId] = -1f; // ruled out
            Emit("wrong_mark", byPlayer, lawId);
            Director.OnWrongMark();
            return false;
        }

        private void CheckOutcome()
        {
            // someone away may come back within the hold: the match waits for them (or for the hold to run out)
            if (Entity.Bound && Players.All(p => !p.Away && (p.Life == LifeState.Escaped || p.Life == LifeState.Echo || p.Life == LifeState.Downed || p.Life == LifeState.Left)))
            {
                Outcome = Escapes > 0 ? MatchOutcome.Bound : MatchOutcome.Wiped;
                Emit("match_end", "team", Outcome.ToString());
                return;
            }
            if (Players.Count > 0 && Players.All(p => !p.Active && !p.Away && p.Life != LifeState.Escaped && p.WakeAtTick < 0))   // someone about to wake is still in it
            {
                Outcome = Escapes > 0 ? MatchOutcome.Bound : MatchOutcome.Wiped;
                Emit("match_end", "team", Outcome.ToString());
                return;
            }
            if (Time >= DirectorDef.Timeline.OvertimeFromS + 120f)
            {
                Outcome = Entity.Bound && Escapes > 0 ? MatchOutcome.Bound : MatchOutcome.TimedOut;
                Emit("match_end", "team", Outcome.ToString());
            }
        }
    }
}
