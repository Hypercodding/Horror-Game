using System;
using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim.AI
{
    /// <summary>
    /// The entity's "honest" brain (research/11_MONSTER_SYSTEM.md): it only knows what its senses
    /// tell it. The director can nudge it (hints, aggression, retreat) but never gives it positions.
    /// </summary>
    public sealed partial class EntityBrain
    {
        private readonly Match _m;
        private Entity E => _m.Entity;

        // director inputs (never positions of players)
        public float Aggression = 1f;
        public string? HintRoom;
        public bool FinaleMode;
        /// <summary>A story cue (Tomorrow's "understood too much"): it no longer keeps its distance. A budget, not a position.</summary>
        public bool Roused;

        public const float SpottedThreshold = 1f;
        private const float SuspicionDecayPerS = 0.4f;
        private const float HearThreshold = 0.12f;

        public EntityBrain(Match m) { _m = m; }

        public void Tick()
        {
            if (E.Bound) return;
            if (E.State == EntityState.Dormant)
            {
                if (_m.Time >= _m.DirectorDef.Timeline.SafeUntilS) { ChangeTo(EntityState.Patrol, "arrival grace period over"); return; }
                // asleep in her lair, but not deaf: walk up to her and she wakes (owner 2026-10-14: "it won't attack even
                // if I pass in front of it"; a ghost that ignores you at arm's length reads as broken, not safe)
                foreach (var p in _m.Players)
                    if (p.Present && p.HiddenIn == null && Vec2.Distance(p.Pos, E.Pos) <= E.Body.Senses.CloseRadiusM)
                    {
                        ChangeTo(EntityState.Patrol, "disturbed in her sleep");
                        _m.Emit("woken", p.Id);
                        break;
                    }
                return;
            }
            Perceive();
            LeaveTheFallen();
            Think();
            Move();
        }

        /// <summary>
        /// She does not stand over a body while others are still in the building: once someone is down near her (and not
        /// out cold, alone), she slips back into the dark for a while. Owner 2026-10-14 (night shift): teammates could
        /// never reach a downed warden because she stayed on top of them; this is the window to pull them up.
        /// </summary>
        private void LeaveTheFallen()
        {
            if (E.State == EntityState.Attack || E.State == EntityState.Retreat) return;
            bool othersIn = _m.Players.Any(p => p.Active);
            if (!othersIn) return;
            if (_m.Players.Any(p => p.Life == LifeState.Downed && p.WakeAtTick < 0 && Vec2.Distance(p.Pos, E.Pos) < 4f))
                OrderRetreat(10f, "leaves the fallen to the others");
        }

        // ---------------- perception ----------------

        private void Perceive()
        {
            var senses = E.Body.Senses;
            foreach (var p in _m.Players)
            {
                var mem = E.MemoryOf(p.Id);
                mem.SeenNow = false;
                if (!p.Present) continue;
                float sus = E.Suspicion.TryGetValue(p.Id, out var s) ? s : 0f;
                float rate = SightRate(p);
                if (rate > 0)
                {
                    sus = Math.Min(1.5f, sus + rate * SimTime.Dt);
                    if (sus >= SpottedThreshold)
                    {
                        mem.SeenNow = true;
                        mem.LastSeenPos = p.Pos;
                        mem.LastSeenTick = _m.Tick;
                        if (E.EverSpotted.Add(p.Id)) _m.Emit("spotted", "entity", p.Id);
                    }
                }
                else
                {
                    sus = Math.Max(0, sus - SuspicionDecayPerS * SimTime.Dt);
                }
                E.Suspicion[p.Id] = sus;
            }

            // hearing: graded noise with path distance and door occlusion
            foreach (var n in _m.Noises)
            {
                if (n.SourcePlayer == null) continue;
                var p = _m.PlayerById(n.SourcePlayer);
                if (p == null || !p.Present) continue;
                float sightMult = 1f, hearMult = 1f;
                foreach (var l in _m.Laws) l.ModifyPerception(_m, p, ref sightMult, ref hearMult);
                float range = senses.HearingRangeM * hearMult;
                float dist = _m.Map.PathLength(E.Pos, n.Pos, d => !d.Backstage, out int doors);
                if (dist > range) continue;
                float perceived = n.Loudness * hearMult * (1f - dist / range) - doors * (senses.DoorOcclusionDb / 50f);
                if (E.InStructure) perceived *= E.Body.Structure?.HearingInShaft ?? 0.7f;
                if (perceived < HearThreshold) continue;
                var mem = E.MemoryOf(p.Id);
                mem.LastHeardPos = n.Pos;
                mem.LastHeardTick = _m.Tick;
                mem.LastHeardLoudness = Math.Max(perceived, _m.Tick - mem.LastHeardTick < 10 ? mem.LastHeardLoudness : 0f);
            }
        }

        /// <summary>Suspicion gained per second for this player (0 if not visible).</summary>
        public float SightRate(Player p)
        {
            if (!p.Present || p.HiddenIn != null) return 0f;
            if (E.InStructure) return 0f;                                  // inside a shaft it sees nothing
            if (p.Pos.Floor != E.Pos.Floor) return 0f;
            var senses = E.Body.Senses;
            float d = Vec2.Distance(E.Pos, p.Pos);
            if (!_m.Map.LineOfSight(E.Pos, p.Pos, door => !_m.World.LockedDoors.Contains(door.Id))) return 0f;

            float angle = Angles.Delta(Vec2.Heading(E.Pos, p.Pos), E.Facing);
            float baseRate;
            if (d <= senses.CloseRadiusM) baseRate = 5f;
            else if (angle <= senses.Focused.HalfAngleDeg * Angles.Deg2Rad && d <= senses.Focused.RangeM)
                baseRate = senses.Focused.Rate * (1f - 0.5f * d / senses.Focused.RangeM);
            else if (angle <= senses.Peripheral.HalfAngleDeg * Angles.Deg2Rad && d <= senses.Peripheral.RangeM)
                baseRate = senses.Peripheral.Rate * (1f - 0.5f * d / senses.Peripheral.RangeM);
            else return 0f;

            var room = _m.RoomOf(p.Pos);
            float light = _m.World.AmbientLight(room);
            if (p.FlashlightOn) light = Math.Max(light, 1f);
            float motion = p.Moved ? 1.3f : 1f;
            float sightMult = 1f, hearMult = 1f;
            foreach (var l in _m.Laws) l.ModifyPerception(_m, p, ref sightMult, ref hearMult);
            if (d <= senses.CloseRadiusM) light = Math.Max(light, 0.6f); // touch-range presence
            float gait = _m.Controller.Visibility.For(p.Crouching, p.Sprinting);
            return baseRate * light * motion * sightMult * gait;
        }

        // ---------------- targeting ----------------

        /// <summary>Utility score over perceived players only (research/11 section 4).</summary>
        public string? ChooseTarget()
        {
            string? best = null;
            float bestScore = 0f;
            float memoryTicks = E.Body.Senses.MemoryS * SimTime.TicksPerSecond;
            foreach (var p in _m.Players)
            {
                if (!p.Active || p.ProtectedUntilTick > _m.Tick) continue;
                var mem = E.MemoryOf(p.Id);
                bool seenRecently = _m.Tick - mem.LastSeenTick <= memoryTicks;
                bool heardRecently = _m.Tick - mem.LastHeardTick <= SimTime.Seconds(6);
                if (!seenRecently && !heardRecently) continue;
                var knownPos = seenRecently ? mem.LastSeenPos : mem.LastHeardPos;
                float d = Vec2.Distance(E.Pos, knownPos);
                float score = 2f * (1f - Math.Min(d, 40f) / 40f) + (mem.SeenNow ? 1f : seenRecently ? 0.5f : 0.3f);
                score += Isolation(p) * 0.6f;
                if (p.Id == E.TargetId) score += 0.5f;                       // stickiness
                if (p.Id == E.LastChasedId && _m.Tick - E.LastChaseEndTick < SimTime.Seconds(20)) score -= 0.8f; // anti-griefing
                foreach (var l in _m.Laws) score += l.TargetBonus(_m, p);
                if (score > bestScore) { bestScore = score; best = p.Id; }
            }
            return best;
        }

        private float Isolation(Player p)
        {
            float nearest = 40f;
            foreach (var o in _m.Players)
                if (o != p && o.Active) nearest = Math.Min(nearest, Vec2.Distance(o.Pos, p.Pos));
            return Math.Min(1f, nearest / 20f);
        }

        // ---------------- decisions ----------------

        private void Think()
        {
            var tick = _m.Tick;
            if (E.InStructure) return;                                     // in a shaft: it travels on (Move)
            switch (E.State)
            {
                case EntityState.Imitate:
                    TickImitation();
                    return;
                case EntityState.Attack:
                    if (tick >= E.AttackResolveTick) ResolveAttack();
                    return;
                case EntityState.Recover:
                    if (tick >= E.StateUntilTick) ChangeTo(EntityState.Search, "recovered after attack");
                    return;
                case EntityState.Retreat:
                    // stay backstage until both the time is up and it has actually got away (max 25 s)
                    bool away = E.Goal == null || Vec2.Distance(E.Pos, E.Goal.Value) < 2f;
                    if ((tick >= E.StateUntilTick && away) || tick >= E.StateUntilTick + SimTime.Seconds(15))
                        ChangeTo(EntityState.Patrol, "retreat finished");
                    return;
            }

            var target = ChooseTarget();
            var tp = _m.PlayerById(target);
            bool seen = tp != null && E.MemoryOf(tp.Id).SeenNow;

            if (tp != null && target != E.TargetId) { E.TargetId = target; E.TargetSinceTick = tick; }
            if (tp == null && E.TargetId != null && E.State == EntityState.Chase)
            {
                E.LastChasedId = E.TargetId;
                E.LastChaseEndTick = tick;
                E.TargetId = null;
                ChangeTo(EntityState.Search, "lost the target");
                return;
            }

            switch (E.State)
            {
                case EntityState.Idle:
                case EntityState.Patrol:
                case EntityState.Sense:
                case EntityState.Search:
                case EntityState.LoseTarget:
                case EntityState.Reposition:
                case EntityState.Investigate:
                case EntityState.Stalk:
                case EntityState.Ambush:
                    if (tp != null && seen)
                    {
                        float d = Vec2.Distance(E.Pos, tp.Pos);
                        // calm phases: she stalks only from afar, and only for a while; nearer, or after that, she comes
                        bool stalkedEnough = E.State == EntityState.Stalk && tick - E.StateEnteredTick > SimTime.Seconds(E.Body.Senses.StalkMaxS);
                        if (Aggression < 0.5f && !FinaleMode && !Roused && d > E.Body.Senses.StalkFromM && !stalkedEnough)
                        {
                            if (E.State != EntityState.Stalk) ChangeTo(EntityState.Stalk, "target seen but director says calm");
                        }
                        else ChangeTo(EntityState.Chase, $"saw {tp.Id}");
                        break;
                    }
                    if (tp != null && E.State != EntityState.Investigate)
                    {
                        var mem = E.MemoryOf(tp.Id);
                        if (tick - mem.LastHeardTick < SimTime.Seconds(2))
                        {
                            E.Goal = mem.LastHeardPos;
                            E.Path = null;
                            ChangeTo(EntityState.Investigate, $"heard {tp.Id}");
                            break;
                        }
                    }
                    if (E.State != EntityState.Sense && _m.Players.Any(p => (E.Suspicion.TryGetValue(p.Id, out var sv) ? sv : 0) > 0.3f && !E.MemoryOf(p.Id).SeenNow))
                    {
                        if (E.State != EntityState.Investigate) ChangeTo(EntityState.Sense, "something at the edge of sight");
                        break;
                    }
                    UpdateWander();
                    break;

                case EntityState.Chase:
                    if (tp == null) break;
                    if (tp.HiddenIn != null)
                    {
                        // they hid: she goes to where she last saw them; a hiding place she saw them enter, she opens
                        E.Goal = tp.Pos;
                        float dh = Vec2.Distance(E.Pos, tp.Pos);
                        bool knows = E.SawHide.Contains(tp.HiddenIn) || E.Unlocked.Contains("check_hides");
                        if (dh < 1.6f && knows)
                        {
                            _m.Emit("hide_checked", "entity", tp.HiddenIn);
                            E.SawHide.Remove(tp.HiddenIn);
                            tp.HiddenIn = null;
                            E.Suspicion[tp.Id] = 1f;
                        }
                        else if (dh < 1.6f || Vec2.Distance(E.Pos, E.MemoryOf(tp.Id).LastSeenPos) < 1.2f)
                        {
                            E.LastChasedId = tp.Id;
                            E.LastChaseEndTick = tick;
                            E.TargetId = null;
                            E.SearchCenter = E.Pos;
                            ChangeTo(EntityState.Search, "lost them: they hid");
                        }
                        break;
                    }
                    var known = seen ? tp.Pos : E.MemoryOf(tp.Id).LastSeenPos;
                    E.Goal = known;
                    float dist = Vec2.Distance(E.Pos, tp.Pos);
                    var attack = E.Body.Attacks.Where(a => dist <= a.RangeM && E.Ready("attack." + a.Id, tick)).OrderBy(a => a.RangeM).FirstOrDefault();
                    if (attack != null && seen && tp.HiddenIn == null) StartAttack(attack, tp);
                    break;
            }
        }

        private void UpdateWander()
        {
            if (E.HoldPosition && E.ForcedGoalRoom == null) { if (E.State != EntityState.Idle) ChangeTo(EntityState.Idle, "holding position"); return; }
            if (E.ForcedGoalRoom != null)
            {
                E.Goal = _m.Map.Unblock(_m.Map.Room(E.ForcedGoalRoom).Center);
                if (E.State != EntityState.Patrol) ChangeTo(EntityState.Patrol, "walking to goal room");
                return;
            }
            if (_m.StructureBody && E.State == EntityState.Patrol && E.TargetId == null)
            {
                if (TryStartImitation()) return;
                if (_m.Tick - E.IdleSinceTick > SimTime.Seconds(E.Body.Structure?.RestAfterS ?? 75f))
                {
                    OrderRetreat(E.Body.Structure?.RestS ?? 20f, "rests in the structure");
                    return;
                }
            }
            bool arrived = E.Goal == null || Vec2.Distance(E.Pos, E.Goal.Value) < 1f;
            if (E.State == EntityState.Sense && _m.Tick - E.StateEnteredTick > SimTime.Seconds(3))
                ChangeTo(EntityState.Patrol, "nothing there");
            if (E.State == EntityState.Investigate && arrived)
            {
                E.SearchCenter = E.Pos;
                E.SearchRadius = E.Unlocked.Contains("tight_search") ? 5f : 9f;
                ChangeTo(EntityState.Search, "reached the noise");
                return;
            }
            if (E.State == EntityState.Search)
            {
                if (_m.Tick - E.StateEnteredTick > SimTime.Seconds(E.Body.Senses.SearchS)) { ChangeTo(EntityState.LoseTarget, "search exhausted"); return; }
                if (arrived)
                {
                    E.SearchRadius = Math.Max(3f, E.SearchRadius * 0.8f);
                    E.Goal = _m.Map.Unblock(_m.Map.NearestRoom(E.SearchCenter).Clamp(new Vec2(
                        E.SearchCenter.X + _m.RngEntity.Range(-E.SearchRadius, E.SearchRadius),
                        E.SearchCenter.Y + _m.RngEntity.Range(-E.SearchRadius, E.SearchRadius), E.SearchCenter.Floor)));
                    E.Path = null;
                    TryCheckHide();
                }
                return;
            }
            if (E.State == EntityState.LoseTarget) { ChangeTo(EntityState.Patrol, "giving up"); return; }
            if (E.State == EntityState.Stalk) return;
            if (E.State == EntityState.Idle && E.HoldPosition) return;
            if (arrived)
            {
                // pick a patrol room: director hint (an area, never a position) or random
                var rooms = _m.StructureBody ? StructureRooms() : _m.Map.Rooms.Where(r => r.Def.Kind != "entry").ToList();
                Room next = HintRoom != null && _m.RngEntity.NextFloat() < 0.6f && _m.Map.TryRoom(HintRoom, out var hr)
                    ? hr : rooms[_m.RngEntity.Next(rooms.Count)];
                E.Goal = _m.Map.Unblock(next.Clamp(new Vec2(next.Center.X + _m.RngEntity.Range(-2, 2), next.Center.Y + _m.RngEntity.Range(-2, 2), next.Floor)));
                E.Path = null;
                if (E.State != EntityState.Patrol) ChangeTo(EntityState.Patrol, "wandering");
            }
        }

        private void TryCheckHide()
        {
            if (!E.Unlocked.Contains("check_hides")) return;
            var hiders = _m.Players.Where(p => p.Active && p.HiddenIn != null && Vec2.Distance(p.Pos, E.Pos) < 3f).ToList();
            foreach (var h in hiders)
            {
                _m.Emit("hide_checked", "entity", h.HiddenIn);
                h.HiddenIn = null;
                E.Suspicion[h.Id] = 1f;
            }
        }

        private void StartAttack(Data.AttackDef attack, Player target)
        {
            E.CurrentAttack = attack;
            float extra = 0f;
            foreach (var l in _m.Laws) extra += l.ExtraWindupS(_m);
            E.AttackResolveTick = _m.Tick + SimTime.Seconds(attack.WindupS + extra);
            E.CooldownUntil["attack." + attack.Id] = _m.Tick + SimTime.Seconds(attack.WindupS + extra + attack.CooldownS);
            ChangeTo(EntityState.Attack, $"{attack.Id} on {target.Id} (windup {attack.WindupS + extra:0.0}s)");
            _m.Emit("attack_windup", "entity", $"{attack.Id} {target.Id}");
            E.LastWindupTick = _m.Tick;
        }

        private void ResolveAttack()
        {
            var tp = _m.PlayerById(E.TargetId);
            var a = E.CurrentAttack!;
            if (tp != null && tp.Active && tp.HiddenIn == null && Vec2.Distance(E.Pos, tp.Pos) <= a.RangeM + 0.5f)
            {
                _m.Emit("attack_hit", "entity", $"{a.Id} {tp.Id}");
                _m.HitPlayer(tp, a.Effect, a.StunS);
                if (tp.Life == LifeState.Downed)
                {
                    E.LastChasedId = tp.Id;
                    E.LastChaseEndTick = _m.Tick;
                    E.TargetId = null;
                }
            }
            else _m.Emit("attack_miss", "entity", a.Id);
            E.StateUntilTick = _m.Tick + SimTime.Seconds(E.Body.RecoverS);
            ChangeTo(EntityState.Recover, "attack finished");
        }

        // ---------------- director commands ----------------

        public void OrderRetreat(float seconds, string reason)
        {
            if (E.State == EntityState.Attack || E.State == EntityState.Dormant || E.State == EntityState.Retreat) return;
            // backstage = the room farthest (by walking distance) from every active player
            var active = _m.Players.Where(p => p.Active).ToList();
            Room dest = _m.Map.Room(_m.LairRoomId.Length > 0 ? _m.LairRoomId : _m.Map.Hub.Id);
            if (_m.StructureBody) dest = RestRoom(active);
            else if (active.Count > 0)
            {
                float best = -1f;
                foreach (var r in _m.Map.Rooms)
                {
                    if (r.Def.Kind == "entry") continue;
                    float nearest = active.Min(p => Vec2.Distance(p.Pos, r.Center));
                    if (nearest > best) { best = nearest; dest = r; }
                }
            }
            E.Goal = dest.Center;
            E.Path = null;
            E.StateUntilTick = _m.Tick + SimTime.Seconds(seconds);
            if (E.TargetId != null) { E.LastChasedId = E.TargetId; E.LastChaseEndTick = _m.Tick; E.TargetId = null; }
            ChangeTo(EntityState.Retreat, reason);
        }

        /// <summary>
        /// A sound in the world with no Warden behind it (an incident). Her own hearing decides: if it reaches her and she
        /// is not busy hunting someone, she goes to look. The director never places her.
        /// </summary>
        public bool HearWorldSound(Vec2 pos, float loudness, string what)
        {
            if (E.Bound || E.State == EntityState.Dormant || E.State == EntityState.Attack || E.State == EntityState.Recover
                || E.State == EntityState.Chase || E.State == EntityState.Retreat || !_m.EntityCanMove()) return false;
            var senses = E.Body.Senses;
            float dist = _m.Map.PathLength(E.Pos, pos, d => !d.Backstage, out int doors);
            if (dist > senses.HearingRangeM) return false;
            float perceived = loudness * (1f - dist / senses.HearingRangeM) - doors * (senses.DoorOcclusionDb / 50f);
            if (perceived < HearThreshold) return false;
            E.Goal = pos;
            E.Path = null;
            ChangeTo(EntityState.Investigate, $"heard {what}");
            return true;
        }

        public void OnBindingStep()
        {
            // each binding step makes it furious: it comes for the anchor room
            E.Goal = _m.Map.Room(_m.LairRoomId).Center;
            E.Path = null;
            E.ChaseSpeedBonus += 0.15f;
            if (E.State != EntityState.Attack && E.State != EntityState.Recover) ChangeTo(EntityState.Investigate, "binding step: drawn to the anchor");
        }

        // ---------------- movement ----------------

        private void Move()
        {
            if (E.InStructure) { if (_m.EntityCanMove()) TravelShaft(); return; }   // in a shaft: climbing, whatever its state
            var s = E.Body.Speeds;
            float speed;
            switch (E.State)
            {
                case EntityState.Chase:
                    E.ChaseSpeedBonus = Math.Min(s.ChaseMax - s.Chase, E.ChaseSpeedBonus + s.ChaseRampPerS * SimTime.Dt);
                    speed = s.Chase + E.ChaseSpeedBonus;
                    break;
                case EntityState.Investigate:
                case EntityState.Retreat:
                case EntityState.Reposition:
                    speed = s.Investigate; break;
                case EntityState.Patrol:
                case EntityState.Search:
                    speed = s.Patrol; break;
                case EntityState.Stalk:
                    speed = s.Patrol; break;
                case EntityState.Imitate:
                    speed = s.ChaseMax; break;
                case EntityState.Attack:
                    // the lunge: keep closing on the target during the windup
                    speed = s.Chase + E.ChaseSpeedBonus;
                    if (tp0() is Player at && at.Active) E.Goal = at.Pos;
                    break;
                default:
                    speed = 0; break;
            }
            if (E.State != EntityState.Chase) E.ChaseSpeedBonus = Math.Max(0, E.ChaseSpeedBonus - 0.2f * SimTime.Dt);

            // Face current interest even when standing still.
            var tp = _m.PlayerById(E.TargetId);
            if (tp != null && E.MemoryOf(tp.Id).SeenNow && (E.State == EntityState.Attack || E.State == EntityState.Chase || E.State == EntityState.Stalk || E.State == EntityState.Sense))
                E.Facing = Vec2.Heading(E.Pos, tp.Pos);

            if (E.State == EntityState.Imitate) { MoveImitation(speed); return; }

            if (E.State == EntityState.Stalk && tp != null)
            {
                // keep ~8 m away, out of the light
                float d = Vec2.Distance(E.Pos, tp.Pos);
                E.Goal = d > 9f ? tp.Pos : d < 7f ? E.Pos + (E.Pos - tp.Pos).Normalized() * 2f : (Vec2?)null;
                if (E.Goal == null) return;
            }

            if (speed <= 0 || E.Goal == null) return;
            if (!_m.EntityCanMove()) return;

            bool backstage = E.State == EntityState.Retreat || E.State == EntityState.Reposition;
            if (_m.StructureBody) { WalkStructure(speed, backstage); return; }
            if (E.Path == null || E.Path.Count == 0 || _m.Tick % 10 == 0)
            {
                E.Path = _m.Map.FindPath(E.Pos, E.Goal.Value, d => _m.EntityDoorPassable(d, backstage));
                if (E.Path == null) { E.Goal = null; return; } // unreachable (blocked by a Law)
            }
            float step = speed * SimTime.Dt;
            while (step > 0 && E.Path.Count > 0)
            {
                var w = E.Path[0];
                if (w.Floor != E.Pos.Floor) { E.Pos = w; E.Path.RemoveAt(0); continue; } // stairs/shaft hop
                var aim = _m.Map.Steer(E.Pos, w);                     // she walks round furniture too
                if (aim.X != w.X || aim.Y != w.Y)
                {
                    var dirA = (aim - E.Pos).Normalized();
                    float stepA = Math.Min(step, Vec2.Distance(E.Pos, aim));
                    E.Facing = (float)Math.Atan2(dirA.Y, dirA.X);
                    E.Pos = new Vec2(E.Pos.X + dirA.X * stepA, E.Pos.Y + dirA.Y * stepA, E.Pos.Floor);
                    step -= stepA;
                    if (stepA < 1e-4f) break;
                    continue;
                }
                float d = Vec2.Distance(E.Pos, w);
                if (d <= step) { E.Pos = w; E.Path.RemoveAt(0); step -= d; continue; }
                var dir = (w - E.Pos).Normalized();
                E.Facing = (float)Math.Atan2(dir.Y, dir.X);
                E.Pos = new Vec2(E.Pos.X + dir.X * step, E.Pos.Y + dir.Y * step, E.Pos.Floor);
                step = 0;
            }
        }

        private Player? tp0() => _m.PlayerById(E.TargetId);

        /// <summary>
        /// A Warden left the world (Match.Leave, friends only): she stops hunting them and forgets what she knew of them,
        /// so nobody is chased toward a place where a person used to be. Her other beliefs are untouched.
        /// </summary>
        public void Forget(string playerId)
        {
            E.Suspicion.Remove(playerId);
            var mem = E.MemoryOf(playerId);
            mem.SeenNow = false;
            mem.LastSeenTick = -100000;
            mem.LastHeardTick = -100000;
            mem.LastHeardLoudness = 0f;
            if (E.TargetId != playerId) return;
            E.LastChasedId = playerId;
            E.LastChaseEndTick = _m.Tick;
            E.TargetId = null;
            E.CurrentAttack = null;
            E.Path = null;
            if (E.State == EntityState.Chase || E.State == EntityState.Attack || E.State == EntityState.Stalk || E.State == EntityState.Ambush)
            {
                E.SearchCenter = E.Pos;
                ChangeTo(EntityState.Search, "lost the target");
            }
        }

        public void ChangeTo(EntityState next, string reason)
        {
            if (E.State == next) return;
            if (E.State == EntityState.Imitate && E.ImitatingId != null)
            {
                _m.Emit("imitation_end", E.ImitatingId, reason);
                E.ImitatingId = null;
            }
            if (_m.Options.LogTransitions) _m.Emit("transition", "entity", $"{E.State}->{next}: {reason}");
            if (next == EntityState.Idle || next == EntityState.Patrol) E.IdleSinceTick = _m.Tick;
            E.State = next;
            E.StateEnteredTick = _m.Tick;
        }
    }
}
