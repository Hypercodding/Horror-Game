using System;
using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;

namespace HollowLaws.Sim.AI
{
    public enum PacingState { BuildUp, SustainPeak, PeakFade, Relax, Finale }

    /// <summary>
    /// Left 4 Dead-style pacing + Alien: Isolation menace gauge.
    /// Allowed outputs only: aggression budget, an area hint (a room), unlocks, retreat orders, events.
    /// It never moves the entity or tells it where a player is.
    /// </summary>
    public sealed partial class Director
    {
        private readonly Match _m;
        public PacingState State { get; private set; } = PacingState.Relax;
        public int StateUntilTick { get; private set; }
        public float Menace { get; private set; }
        public Dictionary<string, float> Intensity { get; } = new Dictionary<string, float>();
        public float TeamIntensity => Intensity.Count == 0 ? 0 : Intensity.Values.Max();
        public int Peaks { get; private set; }
        public List<string> Deck { get; } = new List<string>();
        private string? _lastCard;
        private int _nextCardTick;
        private int _nextIncidentTick;
        /// <summary>Incident ids played this match, in order (never repeated).</summary>
        public List<string> Incidents { get; } = new List<string>();
        private int _componentsPicked;

        public Director(Match m)
        {
            _m = m;
            StateUntilTick = SimTime.Seconds(m.DirectorDef.Timeline.SafeUntilS);
            _nextCardTick = SimTime.Seconds(90);
            _nextIncidentTick = SimTime.Seconds(m.DirectorDef.Incidents.FirstAfterS);
        }

        public void Tick()
        {
            var def = _m.DirectorDef;
            var e = _m.Entity;
            float dt = SimTime.Dt;

            // --- per-player intensity (max across the team drives pacing) ---
            foreach (var p in _m.Players)
            {
                float v = Intensity.TryGetValue(p.Id, out var x) ? x : 0f;
                if (!p.Active) { Intensity[p.Id] = 0; continue; }
                bool chased = e.TargetId == p.Id && (e.State == EntityState.Chase || e.State == EntityState.Attack);
                float d = Vec2.Distance(p.Pos, e.Pos);
                if (chased) v += 0.15f * dt * 4;
                if (d < 10f && !e.Disguised) v += 0.05f * dt * 4;
                if (!chased) v -= def.Pacing.IntensityDecayPerS * dt * (State == PacingState.PeakFade ? 2.5f : 1f);
                Intensity[p.Id] = Math.Max(0, Math.Min(1.5f, v));
            }

            // --- menace gauge: near + line of sight raise it; at the cap the entity backs off ---
            bool dormant = e.State == EntityState.Dormant || e.State == EntityState.Retreat;
            bool near = !dormant && _m.Players.Any(p => p.Active && Vec2.Distance(p.Pos, e.Pos) < def.Menace.NearDistanceM);
            bool los = !dormant && _m.Players.Any(p => p.Active && _m.Brain.SightRate(p) > 0);
            float gain = (near ? def.Menace.GainNearPerS : 0) + (los ? def.Menace.GainLosPerS : 0);
            Menace = gain > 0 ? Menace + gain * _m.MenaceGainMult() * dt : Math.Max(0, Menace - def.Menace.DecayPerS * dt);
            if (_m.Time > def.Timeline.OvertimeFromS) Menace += 0.2f * dt; // overtime pressure
            if (Menace >= def.Menace.Cap && State != PacingState.Finale)
            {
                _m.Brain.OrderRetreat(10f, "menace cap reached: backstage");
                _m.Emit("director", "director", "menace cap -> retreat");
                Menace = 0;
            }

            // --- pacing state machine ---
            int t = _m.Tick;
            if (_m.BindingStarted || _m.Time >= def.Timeline.FinaleFromS && _m.AnchorFound)
            {
                if (State != PacingState.Finale) Go(PacingState.Finale, 0, "finale: adaptive pacing off");
            }
            else switch (State)
            {
                case PacingState.BuildUp:
                    if (TeamIntensity >= def.Pacing.PeakThreshold)
                    {
                        float s = _m.RngDirector.Range(def.Pacing.SustainPeakS[0], def.Pacing.SustainPeakS[1]);
                        Go(PacingState.SustainPeak, SimTime.Seconds(s), "peak reached");
                        Peaks++;
                    }
                    break;
                case PacingState.SustainPeak:
                    if (t >= StateUntilTick)
                    {
                        Go(PacingState.PeakFade, 0, "sustain over");
                        _m.Brain.OrderRetreat(6f, "peak fade: back off");
                    }
                    break;
                case PacingState.PeakFade:
                    if (TeamIntensity < 0.3f)
                        Go(PacingState.Relax, SimTime.Seconds(_m.RngDirector.Range(def.Pacing.RelaxMinS, def.Pacing.RelaxMaxS)), "team calmed");
                    break;
                case PacingState.Relax:
                    if (t >= StateUntilTick) Go(PacingState.BuildUp, 0, "relax over");
                    break;
            }

            _m.Brain.Aggression = State switch
            {
                PacingState.BuildUp => 1f,
                PacingState.SustainPeak => 1f,
                PacingState.PeakFade => 0.3f,
                PacingState.Relax => 0f,
                _ => 1f,
            };
            _m.Brain.FinaleMode = State == PacingState.Finale;

            // --- area hint: the region of the most isolated player in build-up, an empty area in relax ---
            if (t % SimTime.Seconds(5) == 0) _m.Brain.HintRoom = PickHint();

            // --- event deck (build-up only, no immediate repeats) ---
            if (State == PacingState.BuildUp && t >= _nextCardTick && def.EventDeck.Count > 0)
            {
                var options = def.EventDeck.Where(c => c != _lastCard).ToList();
                var card = options[_m.RngDirector.Next(options.Count)];
                _lastCard = card;
                Deck.Add(card);
                PlayCard(card);
                _nextCardTick = t + SimTime.Seconds(_m.RngDirector.Range(60, 100));
            }

            // --- sudden incidents: rare, no repeats, never right after a wind-up, always with a consequence ---
            if (State == PacingState.BuildUp && t >= _nextIncidentTick) TryIncident(t);

            // --- behaviour unlocks (never from deaths) ---
            foreach (var u in def.Unlocks)
            {
                if (e.Unlocked.Contains(u.Behaviour)) continue;
                if (UnlockMet(u.After))
                {
                    e.Unlocked.Add(u.Behaviour);
                    _m.Emit("unlock", "director", u.Behaviour);
                }
            }
        }

        private void TryIncident(int t)
        {
            var rules = _m.DirectorDef.Incidents;
            if (Incidents.Count >= rules.MaxPerMatch || _m.Entity.Bound) return;
            if (t - _m.Entity.LastWindupTick < SimTime.Seconds(rules.QuietAfterWindupS)) return;
            var active = _m.Players.Where(p => p.Active).ToList();
            if (active.Count == 0) return;
            // chosen without looking at where she is, so an incident is never information about her
            var who = active[_m.RngDirector.Next(active.Count)];
            var unused = rules.Deck.Where(i => !Incidents.Contains(i.Id)).OrderBy(_ => _m.RngDirector.NextUInt()).ToList();
            foreach (var inc in unused)
            {
                var room = PickIncidentRoom(inc, who);
                if (room == null) continue;
                bool heard = false;
                switch (inc.Consequence)
                {
                    case "draws_her": heard = _m.Brain.HearWorldSound(room.Center, inc.Loudness, inc.Id); break;
                    case "light_off": _m.World.LightsOff.Add(room.Id); break;
                    case "radio_burst": _m.MakeNoise(who.Pos, inc.Loudness, "radio_burst", who.Id); break;
                }
                Incidents.Add(inc.Id);
                _m.Emit("incident", "director", $"{inc.Id} {room.Id} {inc.Presentation}{(heard ? " (she heard it)" : "")}");
                _nextIncidentTick = t + SimTime.Seconds(rules.MinGapS + _m.RngDirector.Range(0, 30));
                return;
            }
        }

        private Room? PickIncidentRoom(Data.IncidentDef inc, Player who)
        {
            var here = _m.RoomOf(who.Pos);
            if (inc.Consequence == "radio_burst") return here;
            var options = here.Doors.Where(d => !d.Backstage).Select(d => d.Other(here)).Append(here)
                .Where(r => inc.NeedsFeature == null || r.Feature(inc.NeedsFeature) > 0).ToList();
            return options.Count == 0 ? null : options[_m.RngDirector.Next(options.Count)];
        }

        private void Go(PacingState s, int durationTicks, string reason)
        {
            State = s;
            StateUntilTick = _m.Tick + durationTicks;
            _m.Emit("pacing", "director", $"{s}: {reason}");
        }

        private string? PickHint()
        {
            var active = _m.Players.Where(p => p.Active).ToList();
            if (active.Count == 0) return null;
            if (State == PacingState.Relax)
            {
                // somewhere nobody is
                var occupied = new HashSet<string>(active.Select(p => _m.RoomOf(p.Pos).Id));
                var empty = _m.Map.Rooms.Where(r => !occupied.Contains(r.Id) && r.Def.Kind != "entry").ToList();
                return empty.Count > 0 ? empty[_m.RngDirector.Next(empty.Count)].Id : null;
            }
            // the most isolated player's region: a neighbouring room, not their exact spot
            var lone = active.OrderByDescending(p => active.Where(o => o != p).Select(o => Vec2.Distance(o.Pos, p.Pos)).DefaultIfEmpty(40f).Min()).First();
            var room = _m.RoomOf(lone.Pos);
            var neighbours = room.Doors.Where(d => !d.Backstage).Select(d => d.Other(room)).ToList();
            neighbours.Add(room);
            return neighbours[_m.RngDirector.Next(neighbours.Count)].Id;
        }

        private void PlayCard(string card)
        {
            _m.Emit("director_event", "director", card);
            switch (card)
            {
                case "lights_fail":
                    var lit = _m.Map.Rooms.Where(r => !_m.World.LightsOff.Contains(r.Id)).ToList();
                    if (lit.Count > 0) _m.World.LightsOff.Add(lit[_m.RngDirector.Next(lit.Count)].Id);
                    break;
                // other cards are presentation-only omens in the sim (radio jam, false ping, door slam...)
            }
        }

        private bool UnlockMet(string rule)
        {
            var parts = rule.Split(new[] { ">=" }, StringSplitOptions.None);
            if (parts.Length != 2 || !int.TryParse(parts[1].Trim(), out var n)) return false;
            switch (parts[0].Trim())
            {
                case "hide_escapes": return _m.HideEscapes >= n;
                case "components": return _componentsPicked >= n;
                case "escapes": return _m.Entity.LastChaseEndTick > 0 && ChaseEscapes >= n;
                default: return false;
            }
        }

        public int ChaseEscapes { get; set; }

        public void OnPlayerDowned(Player p)
        {
            Intensity[p.Id] = 1.2f;
            foreach (var o in _m.Players)
                if (o != p && o.Active && Vec2.Distance(o.Pos, p.Pos) < 15f)
                    Intensity[o.Id] = Math.Min(1.5f, (Intensity.TryGetValue(o.Id, out var v) ? v : 0) + 0.3f);
        }

        public void OnComponentPicked() => _componentsPicked++;

        public void OnWrongMark()
        {
            Menace = Math.Min(_m.DirectorDef.Menace.Cap * 0.9f, Menace + 3f);
            if (_m.DirectorDef.EventDeck.Count > 0) PlayCard(_m.DirectorDef.EventDeck[_m.RngDirector.Next(_m.DirectorDef.EventDeck.Count)]);
        }

        public void OnBindingStarted() => Go(PacingState.Finale, 0, "binding started");
    }
}
