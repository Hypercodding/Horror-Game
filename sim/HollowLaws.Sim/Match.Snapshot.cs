using System.Collections.Generic;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.State;

namespace HollowLaws.Sim
{
    /// <summary>
    /// The match's own fields in a snapshot (see <see cref="MatchSnapshot"/> for the format and the public API).
    /// Everything that changes after setup is written; what setup decides (Laws, clue and component placement, the lair)
    /// is rebuilt from the options and checked with <see cref="SetupHash"/>.
    /// </summary>
    public sealed partial class Match
    {
        /// <summary>FNV-1a of what setup decided. A snapshot only restores into a match with the same hash.</summary>
        public ulong SetupHash { get; private set; }

        private ulong ComputeSetupHash()
        {
            ulong h = 14695981039346656037UL;
            void Mix(string? s)
            {
                if (s != null) foreach (char c in s) { h ^= c; h *= 1099511628211UL; }
                h ^= 0xFF; h *= 1099511628211UL;
            }
            Mix(Options.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Mix(Map.Def.Id); Mix(Body.Id); Mix(LairRoomId);
            foreach (var l in Laws) { Mix(l.Def.Id); Mix(l.IsHidden ? "h" : "v"); }
            foreach (var c in Clues) { Mix(c.Clue.Id); Mix(c.LawId); Mix(c.RoomId); Mix(c.Decoy ? "d" : "r"); }
            foreach (var c in Components) { Mix(c.ItemId); Mix(c.RoomId); }
            return h;
        }

        private readonly List<string> _restoreScratch = new List<string>();

        internal void WriteState(StateWriter w)
        {
            w.Int(Tick);
            w.Byte((byte)Outcome);
            w.Bool(AnchorFound);
            w.Int(WrongMarks);
            w.Int(ActiveSamples);
            w.Int(ThreatSamples);
            w.Bool(HiddenLawRevealed);
            w.Float(BindProgressS);
            w.Int(BindStep);
            w.Bool(BindingStarted);
            w.Int(Escapes);
            w.Int(HideEscapes);
            w.U64(RngSetup.State); w.U64(RngEntity.State); w.U64(RngDirector.State); w.U64(RngBots.State);

            // insertion order matters here (teammates mark the board in this order): written as enumerated
            w.VarU((ulong)BoardConfidence.Count);
            foreach (var kv in BoardConfidence) { w.Str(kv.Key); w.Float(kv.Value); }
            w.SortedSet(MarkedLaws);
            w.VarU((ulong)AbilityCounts.Count);
            foreach (var kv in AbilityCounts) { w.Str(kv.Key); w.Int(kv.Value); }
            w.SortedMap(_botNextFind);

            w.VarU((ulong)Clues.Count);
            foreach (var c in Clues) w.Byte((byte)((c.Found ? 1 : 0) | (c.AvailableFromStart ? 2 : 0)));
            w.VarU((ulong)Components.Count);
            foreach (var c in Components) { w.Str(c.ItemId); w.Str(c.RoomId); w.Str(c.CarriedBy); w.Bool(c.Delivered); }

            w.VarU((ulong)Players.Count);
            foreach (var p in Players) WritePlayer(w, p);
            WriteEntity(w, Entity);
            World.WriteState(w);
            w.VarU((ulong)Laws.Count);
            foreach (var l in Laws) { w.Str(l.Def.Id); l.WriteState(w); }
            Director.WriteState(w);
            Brain.WriteState(w);
            Bots.WriteState(w);
            WriteTrails(w);
        }

        internal void ReadState(StateReader r)
        {
            Tick = r.Int();
            Outcome = (MatchOutcome)r.Byte();
            AnchorFound = r.Bool();
            WrongMarks = r.Int();
            ActiveSamples = r.Int();
            ThreatSamples = r.Int();
            HiddenLawRevealed = r.Bool();
            BindProgressS = r.Float();
            BindStep = r.Int();
            BindingStarted = r.Bool();
            Escapes = r.Int();
            HideEscapes = r.Int();
            RngSetup.State = r.U64(); RngEntity.State = r.U64(); RngDirector.State = r.U64(); RngBots.State = r.U64();

            BoardConfidence.Clear();
            for (int n = r.Count(); n > 0; n--) BoardConfidence[r.StrNotNull()] = r.Float();
            HollowLaws.Sim.World.WorldState.ReadSet(r, MarkedLaws);
            AbilityCounts.Clear();
            for (int n = r.Count(); n > 0; n--) AbilityCounts[r.StrNotNull()] = r.Int();
            AI.Bots.ReadMap(r, _botNextFind);

            if (r.Count() != Clues.Count) throw new StateException("clue count differs");
            foreach (var c in Clues) { byte b = r.Byte(); c.Found = (b & 1) != 0; c.AvailableFromStart = (b & 2) != 0; }
            int comps = r.Count(64);
            while (Components.Count > comps) Components.RemoveAt(Components.Count - 1);
            for (int i = 0; i < comps; i++)
            {
                if (i == Components.Count) Components.Add(new PlacedComponent());
                var c = Components[i];
                c.ItemId = r.StrNotNull(); c.RoomId = r.StrNotNull(); c.CarriedBy = r.Str(); c.Delivered = r.Bool();
            }

            int players = r.Count(MaxPlayers * 2);
            for (int i = 0; i < players; i++) ReadPlayer(r, i);
            while (Players.Count > players) Players.RemoveAt(Players.Count - 1);
            ReadEntity(r, Entity);
            World.ReadState(r);
            if (r.Count() != Laws.Count) throw new StateException("law count differs");
            foreach (var l in Laws)
            {
                if (r.Str() != l.Def.Id) throw new StateException("laws differ");
                l.ReadState(r);
            }
            Director.ReadState(r);
            Brain.ReadState(r);
            Bots.ReadState(r);
            ReadTrails(r);
            _input.Clear();
            Noises.Clear();
        }

        private static void WritePlayer(StateWriter w, Player p)
        {
            w.Str(p.Id);
            w.Int(p.Index);
            w.Byte((byte)((p.IsBot ? 1 : 0) | (p.Away ? 2 : 0) | (p.FlashlightOn ? 4 : 0) | (p.Invulnerable ? 8 : 0)
                          | (p.Sprinting ? 16 : 0) | (p.Crouching ? 32 : 0) | (p.Exhausted ? 64 : 0)));
            w.Int(p.AwayUntilTick);
            w.Vec(p.Pos); w.Vec(p.PrevPos);
            w.Float(p.Facing);
            w.Str(p.Holding);
            w.Float(p.VoiceLevel);
            w.Int(p.SaidNameTick);
            w.Byte((byte)p.Life);
            w.Str(p.HiddenIn);
            w.Float(p.Stamina);
            w.VarU((ulong)p.Inventory.Count);
            foreach (var item in p.Inventory) w.Str(item);
            w.Int(p.SaltLeft);
            w.Int(p.BleedOutTicks);
            w.Int(p.Downs);
            w.Int(p.ProtectedUntilTick);
            w.Int(p.ReviveProgressTicks);
            w.Int(p.StunnedUntilTick);
            w.Int(p.WakeAtTick);
            w.Int(p.WakeUpsLeft);
            w.SortedSet(p.VisitedRooms);
        }

        private void ReadPlayer(StateReader r, int i)
        {
            string id = r.StrNotNull();
            int index = r.Int();
            // keep the same Player objects where possible: presentation holds references to them
            Player? p = i < Players.Count && Players[i].Id == id && Players[i].Index == index ? Players[i] : null;
            if (p == null)
            {
                p = new Player(id, index);
                if (i < Players.Count) Players[i] = p; else Players.Add(p);
            }
            byte f = r.Byte();
            p.IsBot = (f & 1) != 0; p.Away = (f & 2) != 0; p.FlashlightOn = (f & 4) != 0; p.Invulnerable = (f & 8) != 0;
            p.Sprinting = (f & 16) != 0; p.Crouching = (f & 32) != 0; p.Exhausted = (f & 64) != 0;
            p.AwayUntilTick = r.Int();
            p.Pos = r.Vec(); p.PrevPos = r.Vec();
            p.Facing = r.Float();
            p.Holding = r.Str();
            p.VoiceLevel = r.Float();
            p.SaidNameTick = r.Int();
            p.Life = (LifeState)r.Byte();
            p.HiddenIn = r.Str();
            p.Stamina = r.Float();
            p.Inventory.Clear();
            for (int n = r.Count(); n > 0; n--) p.Inventory.Add(r.StrNotNull());
            p.SaltLeft = r.Int();
            p.BleedOutTicks = r.Int();
            p.Downs = r.Int();
            p.ProtectedUntilTick = r.Int();
            p.ReviveProgressTicks = r.Int();
            p.StunnedUntilTick = r.Int();
            p.WakeAtTick = r.Int();
            p.WakeUpsLeft = r.Int();
            HollowLaws.Sim.World.WorldState.ReadSet(r, p.VisitedRooms);
        }

        private static void WriteEntity(StateWriter w, Entity e)
        {
            w.Vec(e.Pos); w.Vec(e.StartPos);
            w.Float(e.Facing);
            w.Byte((byte)e.State);
            w.Int(e.StateEnteredTick);
            w.Str(e.TargetId);
            w.Int(e.TargetSinceTick);
            var keys = w.SortedKeys(e.Memory);
            w.VarU((ulong)keys.Count);
            foreach (var k in keys)
            {
                var m = e.Memory[k];
                w.Str(k);
                w.Vec(m.LastSeenPos); w.Int(m.LastSeenTick);
                w.Vec(m.LastHeardPos); w.Int(m.LastHeardTick);
                w.Float(m.LastHeardLoudness);
                w.Bool(m.SeenNow);
            }
            w.SortedMap(e.Suspicion);
            w.SortedSet(e.EverSpotted);
            if (e.Path == null) w.Int(-1);
            else { w.Int(e.Path.Count); foreach (var v in e.Path) w.Vec(v); }
            w.Bool(e.Goal.HasValue);
            if (e.Goal.HasValue) w.Vec(e.Goal.Value);
            w.Str(e.ForcedGoalRoom);
            w.Bool(e.HoldPosition);
            w.Float(e.ChaseSpeedBonus);
            w.Str(e.CurrentAttack?.Id);
            w.Int(e.AttackResolveTick);
            w.Int(e.StateUntilTick);
            w.SortedMap(e.CooldownUntil);
            w.Bool(e.Disguised);
            w.Int(e.IdleSinceTick);
            w.Vec(e.SearchCenter);
            w.Float(e.SearchRadius);
            w.Str(e.LastChasedId);
            w.Int(e.LastChaseEndTick);
            w.Int(e.LastWindupTick);
            w.Bool(e.Bound);
            w.SortedSet(e.Unlocked);
            w.SortedSet(e.SawHide);
            w.VarU((ulong)e.PathEdges.Count);
            foreach (var x in e.PathEdges) w.Int(x);
            w.Int(e.ShaftEdge); w.Int(e.ShaftTick); w.Int(e.ShaftTicks); w.Int(e.EmergeAtTick); w.Int(e.NextShaftSoundTick); w.Int(e.TurnedBackTick);
            w.Str(e.ImitatingId); w.Int(e.ImitFromTick); w.Int(e.ImitToTick); w.Int(e.ImitClock); w.Int(e.ImitationsDone); w.Int(e.ImitBursts);
        }

        private void ReadEntity(StateReader r, Entity e)
        {
            e.Pos = r.Vec(); e.StartPos = r.Vec();
            e.Facing = r.Float();
            e.State = (EntityState)r.Byte();
            e.StateEnteredTick = r.Int();
            e.TargetId = r.Str();
            e.TargetSinceTick = r.Int();
            _restoreScratch.Clear();
            for (int n = r.Count(); n > 0; n--)
            {
                string id = r.StrNotNull();
                _restoreScratch.Add(id);
                var m = e.MemoryOf(id);
                m.LastSeenPos = r.Vec(); m.LastSeenTick = r.Int();
                m.LastHeardPos = r.Vec(); m.LastHeardTick = r.Int();
                m.LastHeardLoudness = r.Float();
                m.SeenNow = r.Bool();
            }
            if (e.Memory.Count > _restoreScratch.Count)
            {
                var stale = new List<string>();
                foreach (var k in e.Memory.Keys) if (!_restoreScratch.Contains(k)) stale.Add(k);
                foreach (var k in stale) e.Memory.Remove(k);
            }
            e.Suspicion.Clear();
            for (int n = r.Count(); n > 0; n--) e.Suspicion[r.StrNotNull()] = r.Float();
            HollowLaws.Sim.World.WorldState.ReadSet(r, e.EverSpotted);
            int path = r.Int();
            if (path < 0) e.Path = null;
            else
            {
                if (path > 4096) throw new StateException("path too long");
                if (e.Path == null) e.Path = new List<Vec2>(path); else e.Path.Clear();
                for (int i = 0; i < path; i++) e.Path.Add(r.Vec());
            }
            e.Goal = r.Bool() ? r.Vec() : (Vec2?)null;
            e.ForcedGoalRoom = r.Str();
            e.HoldPosition = r.Bool();
            e.ChaseSpeedBonus = r.Float();
            string? attack = r.Str();
            e.CurrentAttack = null;
            if (attack != null)
            {
                foreach (var a in e.Body.Attacks) if (a.Id == attack) e.CurrentAttack = a;
                if (e.CurrentAttack == null) throw new StateException("unknown attack " + attack);
            }
            e.AttackResolveTick = r.Int();
            e.StateUntilTick = r.Int();
            AI.Bots.ReadMap(r, e.CooldownUntil);
            e.Disguised = r.Bool();
            e.IdleSinceTick = r.Int();
            e.SearchCenter = r.Vec();
            e.SearchRadius = r.Float();
            e.LastChasedId = r.Str();
            e.LastChaseEndTick = r.Int();
            e.LastWindupTick = r.Int();
            e.Bound = r.Bool();
            HollowLaws.Sim.World.WorldState.ReadSet(r, e.Unlocked);
            HollowLaws.Sim.World.WorldState.ReadSet(r, e.SawHide);
            e.PathEdges.Clear();
            for (int n = r.Count(4096); n > 0; n--) e.PathEdges.Add(r.Int());
            e.ShaftEdge = r.Int(); e.ShaftTick = r.Int(); e.ShaftTicks = r.Int(); e.EmergeAtTick = r.Int(); e.NextShaftSoundTick = r.Int(); e.TurnedBackTick = r.Int();
            e.ImitatingId = r.Str(); e.ImitFromTick = r.Int(); e.ImitToTick = r.Int(); e.ImitClock = r.Int(); e.ImitationsDone = r.Int(); e.ImitBursts = r.Int();
        }
    }
}
