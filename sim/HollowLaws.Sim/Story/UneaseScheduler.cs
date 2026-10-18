using System;
using System.Collections.Generic;
using System.Globalization;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.State;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// The building's unease in Tomorrow (data/scenarios/&lt;case&gt;_unease.yaml): once-only incidents (a lamp dies, a door
    /// slams behind you, steps above...) spaced by a tension curve and armed by story beats, emitted as story events
    /// "unease" (actor: the Warden it plays for; detail: "id presentation room x y floor ref"). Deterministic: its own
    /// seeded generator (Rng.For(seed, "unease"), so no other subsystem's sequence moves), whole ticks, data order.
    /// It runs where the story runs (solo, or the room's master), so every phone online gets the same incident.
    ///
    /// Presentation only, and honest (CLAUDE.md rule 4): nothing here moves the Echo, tells it anything, or makes a sound it
    /// can hear. It reads the Echo only to hold back: never while it is near the Warden or hunting, so an incident never
    /// masks or fakes its tells (the bulbs that flicker near it, its sounds in the shafts).
    /// No allocation per tick (index loops, arrays made once); an incident's detail string is made when it fires.
    /// </summary>
    public sealed class UneaseScheduler
    {
        /// <summary>Places, beats and holds are looked at this often (ticks): a quarter of a second.</summary>
        public const int CheckEvery = 5;
        public const int MaxIncidents = 64;

        public UneaseDef Def { get; }
        public int Count { get; private set; }
        public int LastTick { get; private set; } = NeverTick;
        /// <summary>The tick the curve next picks a random incident (it looks again every retry_s when nothing fits).</summary>
        public int NextRandomTick { get; private set; }

        private const int NeverTick = int.MinValue / 2;
        private readonly Action<string, string> _emit;
        private readonly Rng _rng;
        private readonly int[] _echoTicks;
        private ulong _fired;
        private int _nextCheck;
        private int _sinceShock;
        private readonly int[] _armedAt, _armedUntil, _armedBy;
        private int[] _room;
        private readonly UneaseSpot[] _spot;
        private readonly float[] _weight;
        private readonly int _quiet, _minGap, _retry, _aroundEcho, _afterUnderstood;
        private readonly int[] _cooldown;

        /// <param name="emit">(actor, detail) of each incident's story event.</param>
        public UneaseScheduler(UneaseDef def, Scenario scenario, ulong seed, Action<string, string> emit)
        {
            Def = def;
            _emit = emit;
            _rng = Rng.For(seed, "unease");
            int n = def.Incidents.Count;
            _armedAt = new int[n]; _armedUntil = new int[n]; _armedBy = new int[n];
            for (int i = 0; i < n; i++) _armedBy[i] = -1;
            _spot = new UneaseSpot[n];
            _weight = new float[n];
            _cooldown = new int[n];
            var c = def.Curve;
            _quiet = SimTime.Seconds(c.QuietStartS);
            _minGap = SimTime.Seconds(c.MinGapS);
            _retry = Math.Max(1, SimTime.Seconds(c.RetryS));
            _aroundEcho = SimTime.Seconds(def.Holds.AroundEchoS);
            _afterUnderstood = SimTime.Seconds(def.Holds.AfterUnderstoodS);
            for (int i = 0; i < n; i++) _cooldown[i] = Math.Max(_minGap, SimTime.Seconds(def.Incidents[i].CooldownS));
            var echoes = scenario.Def.Stages.Tomorrow.Echoes;
            _echoTicks = new int[echoes.Count];
            for (int i = 0; i < echoes.Count; i++) _echoTicks[i] = SimTime.Seconds(echoes[i].AtS);
            _room = new int[0];
            NextRandomTick = _quiet;
        }

        public bool HasFired(string id)
        {
            for (int i = 0; i < Def.Incidents.Count; i++) if (Def.Incidents[i].Id == id) return (_fired & (1UL << i)) != 0;
            return false;
        }

        public bool Armed(string id)
        {
            for (int i = 0; i < Def.Incidents.Count; i++) if (Def.Incidents[i].Id == id) return _armedBy[i] >= 0;
            return false;
        }

        // ---------------------------------------------------------------- beats

        /// <summary>A Warden read a clue (StoryMatch.InspectClue): arms the incidents whose beat names it.</summary>
        public void OnClue(int tick, Match m, string playerId, string clueId)
        {
            for (int i = 0; i < m.Players.Count; i++)
                if (m.Players[i].Id == playerId) { ArmFor("read_clue", clueId, tick, i); return; }
        }

        private void ArmFor(string when, string id, int tick, int playerIndex)
        {
            for (int i = 0; i < Def.Incidents.Count; i++)
            {
                var b = Def.Incidents[i].Beat;
                if (b == null || b.When != when || (_fired & (1UL << i)) != 0 || _armedBy[i] >= 0 || !b.Ids.Contains(id)) continue;
                _armedAt[i] = tick + SimTime.Seconds(Range(b.DelayS, 0f));
                _armedUntil[i] = _armedAt[i] + SimTime.Seconds(b.ExpireS);
                _armedBy[i] = playerIndex;
            }
        }

        /// <summary>Rooms entered since the last look (the first room a Warden is seen in is not "entered": the start).</summary>
        private void Rooms(int tick, Match m)
        {
            if (_room.Length != m.Players.Count)
            {
                _room = new int[m.Players.Count];
                for (int i = 0; i < _room.Length; i++) _room[i] = -1;
            }
            for (int i = 0; i < m.Players.Count; i++)
            {
                var p = m.Players[i];
                if (!p.Active) continue;
                var r = m.Map.RoomAt(p.Pos);
                if (r == null || r.Index == _room[i]) continue;                   // in a doorway: still where they were
                bool first = _room[i] < 0;
                _room[i] = r.Index;
                if (!first) ArmFor("enter_room", r.Id, tick, i);
            }
        }

        // ---------------------------------------------------------------- the tick

        /// <summary>One story tick of the scene (StoryMatch.StepTomorrow, after the echoes).</summary>
        /// <param name="understoodTick">The tick the crew understood too much, or -1.</param>
        public void Step(int tick, Match m, int understoodTick)
        {
            if (tick < _nextCheck) return;
            _nextCheck = tick + CheckEvery;
            Rooms(tick, m);
            if (Count >= Def.Curve.MaxTotal || tick < _quiet || Held(tick, understoodTick)) return;   // the quiet start: beats too
            if (Beats(tick, m)) return;
            Random(tick, m, understoodTick >= 0);
        }

        private bool Held(int tick, int understoodTick)
        {
            if (understoodTick >= 0 && tick < understoodTick + _afterUnderstood) return true;
            for (int i = 0; i < _echoTicks.Length; i++) if (Math.Abs(tick - _echoTicks[i]) < _aroundEcho) return true;
            return false;
        }

        /// <summary>The building holds its breath while the Echo is near this Warden on their floor, or on the hunt.</summary>
        private bool EntityHolds(Match m, Player t)
        {
            var e = m.Entity;
            switch (e.State)
            {
                case EntityState.Stalk: case EntityState.Ambush: case EntityState.Chase: case EntityState.Attack: return true;
            }
            return e.Pos.Floor == t.Pos.Floor && Vec2.Distance(e.Pos, t.Pos) < Def.Holds.EntityNearM;
        }

        private static bool Within(Match m, UneaseBeatDef b, Player t)
        {
            if (b.Within.Count == 0) return true;
            var r = m.Map.RoomAt(t.Pos);
            return r != null && b.Within.Contains(r.Id);
        }

        private bool SpacingOk(int i, int tick) => tick - LastTick >= _cooldown[i];

        private bool Beats(int tick, Match m)
        {
            for (int i = 0; i < Def.Incidents.Count; i++)
            {
                if (_armedBy[i] < 0) continue;
                if (tick > _armedUntil[i]) { _armedBy[i] = -1; continue; }   // missed: a later beat may arm it again
                if (tick < _armedAt[i] || !SpacingOk(i, tick)) continue;
                var t = _armedBy[i] < m.Players.Count ? m.Players[_armedBy[i]] : null;
                if (t == null || !t.Active || EntityHolds(m, t) || !Within(m, Def.Incidents[i].Beat!, t)) continue;
                if (!UneasePlaces.TryPlace(m, Def.View, Def.Incidents[i].Place, t, out var spot)) continue;
                Fire(i, t, spot, tick);
                return true;
            }
            return false;
        }

        private void Random(int tick, Match m, bool understood)
        {
            if (tick < NextRandomTick) return;
            var t = MostAlone(m);
            if (t == null || EntityHolds(m, t)) { NextRandomTick = tick + _retry; return; }
            float total = 0f, s = tick / (float)SimTime.TicksPerSecond;
            bool shockOk = _sinceShock >= Def.Curve.BuildBeforeShock && (!understood || Def.Curve.ShocksAfterUnderstood);
            for (int i = 0; i < Def.Incidents.Count; i++)
            {
                _weight[i] = 0f;
                var inc = Def.Incidents[i];
                var r = inc.Random;
                if (r == null || (_fired & (1UL << i)) != 0 || r.WindowS.Count < 2 || s < r.WindowS[0] || s > r.WindowS[1]) continue;
                if ((inc.Shock && !shockOk) || !SpacingOk(i, tick)) continue;
                if (!UneasePlaces.TryPlace(m, Def.View, inc.Place, t, out _spot[i])) continue;
                _weight[i] = r.Weight;
                total += r.Weight;
            }
            if (total <= 0f) { NextRandomTick = tick + _retry; return; }
            float pick = _rng.NextFloat() * total;
            int chosen = -1;
            for (int i = 0; i < Def.Incidents.Count; i++)
            {
                if (_weight[i] <= 0f) continue;
                chosen = i;
                if (pick < _weight[i]) break;
                pick -= _weight[i];
            }
            Fire(chosen, t, _spot[chosen], tick);
        }

        /// <summary>The Warden in play furthest from any other (alone is when it happens); solo, the only one.</summary>
        private static Player? MostAlone(Match m)
        {
            Player? best = null;
            float bestD = -1f;
            for (int i = 0; i < m.Players.Count; i++)
            {
                var p = m.Players[i];
                if (!p.Active) continue;
                float nearest = 1000f;
                for (int k = 0; k < m.Players.Count; k++)
                {
                    var o = m.Players[k];
                    if (k == i || !o.Active) continue;
                    float d = o.Pos.Floor != p.Pos.Floor ? 100f : Vec2.Distance(o.Pos, p.Pos);
                    if (d < nearest) nearest = d;
                }
                if (nearest > bestD) { bestD = nearest; best = p; }
            }
            return best;
        }

        private void Fire(int i, Player t, UneaseSpot spot, int tick)
        {
            var inc = Def.Incidents[i];
            _fired |= 1UL << i;
            _armedBy[i] = -1;
            Count++;
            LastTick = tick;
            var c = Def.Curve;
            if (inc.Shock) { _sinceShock = 0; NextRandomTick = tick + SimTime.Seconds(Range(c.AfterShockS ?? c.GapS, 60f)); }
            else { _sinceShock++; NextRandomTick = tick + SimTime.Seconds(Range(c.GapS, 45f)); }
            var inv = CultureInfo.InvariantCulture;
            _emit(t.Id, inc.Id + " " + inc.Presentation + " " + spot.Room.Id + " " + spot.At.X.ToString("0.00", inv) + " "
                        + spot.At.Y.ToString("0.00", inv) + " " + spot.At.Floor.ToString(inv) + " " + (spot.Ref ?? "-"));
        }

        private float Range(List<float>? r, float fallback) =>
            r != null && r.Count == 2 ? _rng.Range(r[0], r[1]) : fallback;

        // ---------------------------------------------------------------- checks, state

        /// <summary>Every problem with an unease file for this case and map (empty when good). tools/hl/unease_check.py has
        /// the same rules with file:line messages.</summary>
        public static List<string> Check(UneaseDef d, Scenario sc, MapDef map)
        {
            var err = new List<string>();
            if (d.Case != sc.Id) err.Add($"{d.Id}: for {d.Case}, not {sc.Id}");
            if (d.Incidents.Count > MaxIncidents) err.Add($"{d.Id}: more than {MaxIncidents} incidents");
            // rooms are checked on the case's own map; another map (a test fixture with the same room ids) may lack some:
            // a beat or place naming a room it lacks simply never plays there
            var rooms = new HashSet<string>(StringComparer.Ordinal);
            if (map.Id == sc.Def.Map) foreach (var r in map.Rooms) rooms.Add(r.Id);
            bool Known(string id) => map.Id != sc.Def.Map || rooms.Contains(id);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            void Pair(List<float>? r, string where)
            {
                if (r != null && (r.Count != 2 || r[0] > r[1])) err.Add($"{where}: needs [min, max]");
            }
            Pair(d.Curve.GapS, "curve.gap_s");
            Pair(d.Curve.AfterShockS, "curve.after_shock_s");
            foreach (var i in d.Incidents)
            {
                if (!ids.Add(i.Id)) err.Add("duplicate incident " + i.Id);
                if (i.Intensity != "unease" && i.Intensity != "shock") err.Add($"{i.Id}: intensity {i.Intensity}");
                if (i.Random == null && i.Beat == null) err.Add($"{i.Id}: needs random or beat");
                if (i.Random != null) Pair(i.Random.WindowS, i.Id + ".random.window_s");
                if (i.Beat != null)
                {
                    Pair(i.Beat.DelayS, i.Id + ".beat.delay_s");
                    foreach (var x in i.Beat.Ids)
                        if (i.Beat.When == "enter_room" ? !Known(x) : i.Beat.When == "read_clue" ? sc.ClueIndex(x) < 0 : true)
                            err.Add($"{i.Id}: beat {i.Beat.When} {x} unknown");
                    foreach (var x in i.Beat.Within) if (!Known(x)) err.Add($"{i.Id}: beat within {x} not in {map.Id}");
                }
                var p = i.Place;
                if (Array.IndexOf(Rules, p.Rule) < 0) err.Add($"{i.Id}: place rule {p.Rule}");
                if (p.View != "any" && p.View != "seen" && p.View != "unseen" && p.View != "behind") err.Add($"{i.Id}: view {p.View}");
                if (p.Room != null && !Known(p.Room)) err.Add($"{i.Id}: room {p.Room} not in {map.Id}");
                if (p.Rule == "room" && p.Room == null) err.Add($"{i.Id}: rule room needs a room");
                if (p.ClockStopped != null && !sc.Def.Stages.Tomorrow.Fixtures.Exists(f => f.Id == p.ClockStopped && f.Kind == "clock"))
                    err.Add($"{i.Id}: {p.ClockStopped} is not a clock of the scene");
            }
            return err;
        }

        private static readonly string[] Rules = { "here_lamp", "above", "room", "room_near", "lift_landing", "door_light", "door_behind", "self" };

        /// <summary>FNV-1a of what changes how it plays (a snapshot refuses another build of the file).</summary>
        public ulong Hash()
        {
            ulong h = 14695981039346656037UL;
            void Mix(string? s)
            {
                if (s != null) foreach (char c in s) { h ^= c; h *= 1099511628211UL; }
                h ^= 0xFF; h *= 1099511628211UL;
            }
            Mix(Def.Id);
            foreach (var i in Def.Incidents) { Mix(i.Id); Mix(i.Place.Rule); Mix(i.Intensity); Mix(i.Beat?.When); }
            return h;
        }

        internal void Write(StateWriter w)
        {
            w.U64(Hash());
            w.Int(Count); w.U64(_fired); w.Int(LastTick); w.Int(NextRandomTick); w.Int(_nextCheck); w.Int(_sinceShock);
            w.U64(_rng.State);
            w.VarU((ulong)_armedBy.Length);
            for (int i = 0; i < _armedBy.Length; i++) { w.Int(_armedAt[i]); w.Int(_armedUntil[i]); w.Int(_armedBy[i]); }
            w.VarU((ulong)_room.Length);
            foreach (var r in _room) w.Int(r);
        }

        internal void Read(StateReader r)
        {
            if (r.U64() != Hash()) throw new StateException("story snapshot is for another build of the case's unease");
            Count = r.Int(); _fired = r.U64(); LastTick = r.Int(); NextRandomTick = r.Int(); _nextCheck = r.Int(); _sinceShock = r.Int();
            _rng.State = r.U64();
            if (r.Count(MaxIncidents) != _armedBy.Length) throw new StateException("unease incident count differs");
            for (int i = 0; i < _armedBy.Length; i++) { _armedAt[i] = r.Int(); _armedUntil[i] = r.Int(); _armedBy[i] = r.Int(); }
            _room = new int[r.Count(16)];
            for (int i = 0; i < _room.Length; i++) _room[i] = r.Int();
        }
    }
}
