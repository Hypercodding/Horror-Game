using System;
using System.Collections.Generic;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;

namespace HollowLaws.Sim.State
{
    /// <summary>
    /// What changes every tick, small enough to send 20 times a second: the entity's and every Warden's pose and life,
    /// door and counter states as bitsets, clue/mark/component progress and the binding. Positions are quantised to
    /// centimetres and facings to 1/256 of a turn (~1.4°). Non-master peers apply it to their replica match (they never
    /// step it: no lockstep); a new master overlays the latest one on its last full snapshot (overlay mode). AI internals (memory,
    /// suspicion, timers) are only in <see cref="MatchSnapshot"/>.
    /// </summary>
    public static class TickDigest
    {
        public const float PosScale = 100f;

        public static void Write(Match m, StateWriter w)
        {
            w.Int(m.Tick);
            w.Byte((byte)m.Outcome);
            var e = m.Entity;
            Pos(w, e.Pos);
            w.Byte(Angle(e.Facing));
            w.Byte((byte)e.State);
            w.Byte((byte)((e.Disguised ? 1 : 0) | (e.Bound ? 2 : 0)));
            w.VarU((ulong)(IndexOf(m, e.TargetId) + 1));

            w.VarU((ulong)m.Players.Count);
            foreach (var p in m.Players)
            {
                Pos(w, p.Pos);
                w.Byte(Angle(p.Facing));
                w.Byte((byte)p.Life);
                w.Byte((byte)((p.IsBot ? 1 : 0) | (p.Away ? 2 : 0) | (p.HiddenIn != null ? 4 : 0) | (p.Sprinting ? 8 : 0)
                              | (p.Crouching ? 16 : 0) | (p.FlashlightOn ? 32 : 0) | (p.Exhausted ? 64 : 0)));
                if (p.HiddenIn != null) w.Str(p.HiddenIn);
                w.Str(p.Holding);
                w.Byte((byte)Math.Max(0, Math.Min(255, (int)(p.Stamina / Player.MaxStamina * 255f + 0.5f))));
                w.Int(p.SaltLeft);
            }

            var map = m.Map;
            var world = m.World;
            ulong locked = 0, blocked = 0, salt = 0, water = 0, candles = 0, dark = 0, valves = 0;
            for (int i = 0; i < map.Doors.Count && i < 64; i++)
            {
                var d = map.Doors[i];
                if (world.LockedDoors.Contains(d.Id)) locked |= 1UL << i;
                if (world.BlockedForPlayers.ContainsKey(d.Id)) blocked |= 1UL << i;
                if (world.SaltLines.Contains(d.Id)) salt |= 1UL << i;
                if (world.RunningWater(d)) water |= 1UL << i;
            }
            for (int i = 0; i < map.Rooms.Count && i < 64; i++)
            {
                var r = map.Rooms[i];
                if (world.CandlesLit.Contains(r.Id)) candles |= 1UL << i;
                if (world.LightsOff.Contains(r.Id)) dark |= 1UL << i;
            }
            var vdefs = map.Def.Valves;
            for (int i = 0; i < vdefs.Count && i < 64; i++)
                if (world.ValvesOn.Contains(vdefs[i].Id)) valves |= 1UL << i;
            w.VarU(locked); w.VarU(blocked); w.VarU(salt); w.VarU(water); w.VarU(candles); w.VarU(dark); w.VarU(valves);
            w.Bool(world.BellRinging);

            w.Byte((byte)((m.AnchorFound ? 1 : 0) | (m.HiddenLawRevealed ? 2 : 0) | (m.BindingStarted ? 4 : 0)));
            w.Int(m.BindStep);
            w.Float(m.BindProgressS);
            ulong found = 0, out_ = 0;
            for (int i = 0; i < m.Clues.Count && i < 64; i++)
            {
                if (m.Clues[i].Found) found |= 1UL << i;
                if (m.Clues[i].AvailableFromStart) out_ |= 1UL << i;
            }
            w.VarU(found); w.VarU(out_);
            ulong marked = 0;
            for (int i = 0; i < m.Laws.Count && i < 64; i++)
                if (m.MarkedLaws.Contains(m.Laws[i].Def.Id)) marked |= 1UL << i;
            w.VarU(marked);
            w.VarU((ulong)m.Components.Count);
            foreach (var c in m.Components)
            {
                w.VarU((ulong)(IndexOf(m, c.CarriedBy) + 1));
                w.Bool(c.Delivered);
                w.Str(c.RoomId);
            }
            w.Byte((byte)m.Director.State);
        }

        /// <summary>Read only the tick of a digest (to drop stale ones) without applying it.</summary>
        public static int PeekTick(StateReader r) => r.Int();

        /// <summary>
        /// Apply a digest. Replica mode (a non-master phone): everything is written as published; the replica is never
        /// stepped, so counters need no timers. <paramref name="overlay"/> mode (a new master on top of its last full
        /// snapshot, which may be up to a keyframe old): the same, but counters that appeared since get their normal
        /// running time, and the entity keeps the state she was last seen in (no visible reset to an older state).
        /// </summary>
        public static void Apply(Match m, StateReader r, bool overlay = false)
        {
            int tick = r.Int();
            m.SetTickForReplica(tick);
            var outcome = (MatchOutcome)r.Byte();
            var e = m.Entity;
            e.Pos = ReadPos(r);
            e.Facing = FromAngle(r.Byte());
            var state = (EntityState)r.Byte();
            byte ef = r.Byte();
            int target = (int)r.VarU() - 1;
            string? targetId = target >= 0 && target < m.Players.Count ? m.Players[target].Id : null;

            int n = r.Count(Match.MaxPlayers * 2);
            for (int i = 0; i < n; i++)
            {
                var pos = ReadPos(r);
                float facing = FromAngle(r.Byte());
                var life = (LifeState)r.Byte();
                byte f = r.Byte();
                string? hidden = (f & 4) != 0 ? r.Str() : null;
                string? holding = r.Str();
                byte stamina = r.Byte();
                int salt = r.Int();
                if (i >= m.Players.Count) continue;           // a seat the replica does not have yet: the next keyframe adds it
                var p = m.Players[i];
                p.PrevPos = overlay ? pos : p.Pos;
                p.Pos = pos;
                p.Facing = facing;
                p.Life = life;
                p.IsBot = (f & 1) != 0; p.Away = (f & 2) != 0; p.Sprinting = (f & 8) != 0;
                p.Crouching = (f & 16) != 0; p.FlashlightOn = (f & 32) != 0; p.Exhausted = (f & 64) != 0;
                p.HiddenIn = hidden;
                p.Holding = holding;
                p.Stamina = stamina / 255f * Player.MaxStamina;
                p.SaltLeft = salt;
            }

            if (!overlay)
            {
                e.State = state;
                e.TargetId = targetId;
            }
            else MergeEntityState(m, state, targetId, tick);
            e.Disguised = (ef & 1) != 0;
            e.Bound = (ef & 2) != 0;

            ulong locked = r.VarU(), blocked = r.VarU(), salted = r.VarU(), water = r.VarU(), candles = r.VarU(), dark = r.VarU(), valves = r.VarU();
            bool bell = r.Bool();
            var map = m.Map;
            var world = m.World;
            for (int i = 0; i < map.Doors.Count && i < 64; i++)
            {
                var d = map.Doors[i];
                Set(world.LockedDoors, d.Id, (locked >> i & 1) != 0);
                Set(world.WaterDoorsForced, d.Id, (water >> i & 1) != 0 && d.Def.WaterChannel == null);
                bool salt = (salted >> i & 1) != 0;
                if (overlay) world.SetTimed("salt", d.Id, salt, m.CounterTicks("salt"));
                else Set(world.SaltLines, d.Id, salt);
                bool block = (blocked >> i & 1) != 0;
                if (block && !world.BlockedForPlayers.ContainsKey(d.Id)) world.BlockedForPlayers[d.Id] = overlay ? m.CounterTicks("beds") : 1;
                else if (!block) world.BlockedForPlayers.Remove(d.Id);
            }
            for (int i = 0; i < map.Rooms.Count && i < 64; i++)
            {
                bool lit = (candles >> i & 1) != 0;
                if (overlay) world.SetTimed("candles", map.Rooms[i].Id, lit, m.CounterTicks("candles"));
                else Set(world.CandlesLit, map.Rooms[i].Id, lit);
                Set(world.LightsOff, map.Rooms[i].Id, (dark >> i & 1) != 0);
            }
            var vdefs = map.Def.Valves;
            for (int i = 0; i < vdefs.Count && i < 64; i++)
            {
                bool on = (valves >> i & 1) != 0;
                // a valve that was on in the snapshot keeps its timer (or none, if it is on by default)
                if (overlay) world.SetTimed("valve", vdefs[i].Id, on, m.CounterTicks("valve"));
                else Set(world.ValvesOn, vdefs[i].Id, on);
            }
            if (overlay && bell && world.BellRingTicksLeft <= 0) world.BellRingTicksLeft = 1;
            if (!bell) world.BellRingTicksLeft = 0;
            world.BellRinging = bell;

            byte mf = r.Byte();
            int bindStep = r.Int();
            float bindProgress = r.Float();
            ulong found = r.VarU(), out_ = r.VarU(), marked = r.VarU();
            m.SetProgressForReplica(outcome, (mf & 1) != 0, (mf & 2) != 0, (mf & 4) != 0, bindStep, bindProgress);
            for (int i = 0; i < m.Clues.Count && i < 64; i++)
            {
                m.Clues[i].Found = (found >> i & 1) != 0;
                m.Clues[i].AvailableFromStart = (out_ >> i & 1) != 0;
            }
            for (int i = 0; i < m.Laws.Count && i < 64; i++) Set(m.MarkedLaws, m.Laws[i].Def.Id, (marked >> i & 1) != 0);
            int comps = r.Count(64);
            for (int i = 0; i < comps; i++)
            {
                int carrier = (int)r.VarU() - 1;
                bool delivered = r.Bool();
                string? room = r.Str();
                if (i >= m.Components.Count) continue;
                var c = m.Components[i];
                c.CarriedBy = carrier >= 0 && carrier < m.Players.Count ? m.Players[carrier].Id : null;
                c.Delivered = delivered;
                if (room != null) c.RoomId = room;
            }
            r.Byte();   // director pacing (presentation reads it from the snapshot; kept for the music later)
        }

        /// <summary>
        /// A new master's entity resumes the state she was last published in when her snapshot is older. Only states that
        /// need nothing the digest lacks are taken over: a chase or stalk (with the belief she had about her target: she
        /// was looking at them), an attack becomes a chase again (its wind-up starts over: never shorter than 0.6 s), and
        /// she is awake if she was. Anything else she re-decides on her next tick from her snapshot memory.
        /// </summary>
        private static void MergeEntityState(Match m, EntityState state, string? targetId, int tick)
        {
            var e = m.Entity;
            if (state == e.State && targetId == e.TargetId) return;
            var s = state;
            if (s == EntityState.Attack && (e.State != EntityState.Attack || e.CurrentAttack == null)) s = EntityState.Chase;
            bool simple = s == EntityState.Chase || s == EntityState.Stalk || s == EntityState.Patrol || s == EntityState.Idle || s == EntityState.Dormant;
            if (!simple) s = e.State == EntityState.Dormant ? EntityState.Patrol : e.State;
            if ((s == EntityState.Chase || s == EntityState.Stalk) && targetId != null)
            {
                var t = m.PlayerById(targetId);
                if (t != null)
                {
                    var mem = e.MemoryOf(t.Id);
                    mem.LastSeenPos = t.Pos;
                    mem.LastSeenTick = tick - 1;
                    e.Suspicion[t.Id] = Math.Max(e.Suspicion.TryGetValue(t.Id, out var v) ? v : 0f, 1f);
                    e.EverSpotted.Add(t.Id);
                }
                e.TargetId = targetId;
                e.TargetSinceTick = tick;
            }
            if (s != e.State)
            {
                e.State = s;
                e.StateEnteredTick = tick;
                e.Path = null;
                if (s == EntityState.Patrol || s == EntityState.Idle) e.IdleSinceTick = tick;
            }
        }

        private static void Set(HashSet<string> set, string id, bool on)
        {
            if (on) set.Add(id); else set.Remove(id);
        }

        private static int IndexOf(Match m, string? id)
        {
            if (id == null) return -1;
            for (int i = 0; i < m.Players.Count; i++) if (m.Players[i].Id == id) return i;
            return -1;
        }

        private static void Pos(StateWriter w, Vec2 p)
        {
            w.VarI((long)Math.Round(p.X * PosScale));
            w.VarI((long)Math.Round(p.Y * PosScale));
            w.Int(p.Floor);
        }

        private static Vec2 ReadPos(StateReader r)
        {
            float x = r.VarI() / PosScale, y = r.VarI() / PosScale;
            return new Vec2(x, y, r.Int());
        }

        private static byte Angle(float rad)
        {
            double turns = rad / (2 * Math.PI);
            turns -= Math.Floor(turns);
            return (byte)((int)Math.Round(turns * 256) & 0xFF);
        }

        private static float FromAngle(byte b)
        {
            float a = b / 256f * (float)(2 * Math.PI);
            return a > Math.PI ? a - (float)(2 * Math.PI) : a;
        }
    }
}
