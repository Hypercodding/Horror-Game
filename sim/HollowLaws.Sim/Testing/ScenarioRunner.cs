using System;
using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;

namespace HollowLaws.Sim.Testing
{
    public sealed class ScenarioResult
    {
        public bool Passed => Failures.Count == 0;
        public List<string> Failures { get; } = new List<string>();
        public Match Match { get; set; } = null!;
        public override string ToString() => Passed ? "pass" : string.Join("; ", Failures);
    }

    /// <summary>
    /// Runs a Law's YAML test scenario headless (research/11 section 5: tests live with the Law).
    /// Scenario players are static, invulnerable dummies; only the Law under test is active.
    /// </summary>
    public static class ScenarioRunner
    {
        public static ScenarioResult Run(Content content, LawDef law, ScenarioDef sc, ulong seed = 7)
        {
            var f0 = sc.Setup.Features;
            var fixtures = new List<FixtureDef>();
            foreach (var r in f0.ClocksTicking) fixtures.Add(new FixtureDef { Id = "clock.test_" + r.Replace("room.", ""), Kind = "clock", Room = r, Ticking = true });
            foreach (var r in f0.Mirrors) fixtures.Add(new FixtureDef { Id = "mirror.test_" + r.Replace("room.", ""), Kind = "mirror", Room = r, RadiusM = 3f });
            var route = new List<RouteStopDef>();
            for (int i = 0; i < f0.VictimRoute.Count; i++) route.Add(new RouteStopDef { AtTick = i * SimTime.Seconds(4), Room = f0.VictimRoute[i] });
            var opts = new MatchOptions
            {
                Seed = seed,
                MapId = sc.Map,
                Laws = new List<string> { law.Id },
                ScenarioMode = true,
                Bots = 0,
                Fixtures = fixtures.Count > 0 ? fixtures : null,
                VictimRoute = route.Count > 0 ? route : null,
            };
            var m = new Match(content, opts);
            var setup = sc.Setup;

            // entity
            var e = m.Entity;
            var room = m.Map.Room(setup.Entity.Room);
            e.Pos = e.StartPos = room.Center;
            e.Facing = 0f; // east
            e.HoldPosition = setup.Entity.GoalRoom == null;
            e.ForcedGoalRoom = setup.Entity.GoalRoom;
            e.State = setup.Entity.State != null ? (EntityState)Enum.Parse(typeof(EntityState), setup.Entity.State) : EntityState.Idle;
            e.IdleSinceTick = 0;

            // players (offset slightly if several share a room)
            var perRoom = new Dictionary<string, int>();
            foreach (var pd in setup.Players)
            {
                int k = perRoom.TryGetValue(pd.Room, out var n) ? n : 0;
                perRoom[pd.Room] = k + 1;
                var r = m.Map.Room(pd.Room);
                var p = new Player(pd.Id, m.Players.Count)
                {
                    Invulnerable = true,
                    FlashlightOn = pd.Flashlight,
                    Holding = pd.Holding,
                    VoiceLevel = pd.VoiceLevel,
                    SaidNameTick = pd.SaidName ? 0 : -1,
                };
                p.Pos = p.PrevPos = new Vec2(r.Center.X + k * 0.8f, r.Center.Y, r.Floor);
                if (pd.Downed) p.Life = LifeState.Downed;
                m.Players.Add(p);
            }
            if (setup.Entity.Target != null)
            {
                e.TargetId = setup.Entity.Target;
                var tp = m.PlayerById(setup.Entity.Target);
                if (tp != null)
                {
                    var mem = e.MemoryOf(tp.Id);
                    mem.LastSeenPos = tp.Pos; mem.LastSeenTick = 0; mem.SeenNow = true;
                    e.Suspicion[tp.Id] = 1.2f;
                    e.EverSpotted.Add(tp.Id);
                }
            }

            // features
            var f = setup.Features;
            foreach (var w in f.WaterOn) { if (w.StartsWith("door.")) m.World.WaterDoorsForced.Add(w); else m.World.ValvesOn.Add(w); }
            foreach (var s in f.SaltLines) m.World.SaltLines.Add(s);
            foreach (var c in f.CandlesLit) m.World.CandlesLit.Add(c);
            foreach (var l in f.LightsOff) m.World.LightsOff.Add(l);
            if (f.BellRinging) m.World.RingBell(sc.Ticks + 10);

            // run: dummies keep their facing intent each tick
            var watch = setup.Players.ToDictionary(p => p.Id, p => p.WatchingEntity);
            for (int t = 0; t < sc.Ticks; t++)
            {
                foreach (var p in m.Players)
                {
                    float toEntity = Vec2.Heading(p.Pos, e.Pos);
                    p.Facing = watch[p.Id] ? toEntity : toEntity + (float)Math.PI;
                }
                m.Step();
            }

            return Evaluate(m, sc);
        }

        private static ScenarioResult Evaluate(Match m, ScenarioDef sc)
        {
            var r = new ScenarioResult { Match = m };
            var x = sc.Expect;
            var e = m.Entity;
            var roomNow = m.RoomOf(e.Pos).Id;
            float moved = Vec2.Distance(e.Pos, e.StartPos);

            if (x.EntityMoved.HasValue && (moved > 0.5f) != x.EntityMoved.Value)
                r.Failures.Add($"entity_moved expected {x.EntityMoved} but moved {moved:0.00} m");
            if (x.EntityInRoom != null && roomNow != x.EntityInRoom)
                r.Failures.Add($"entity_in_room expected {x.EntityInRoom} but is in {roomNow}");
            if (x.EntityNotInRoom != null && roomNow == x.EntityNotInRoom)
                r.Failures.Add($"entity_not_in_room {x.EntityNotInRoom} but it is there");
            if (x.EntityState != null && e.State.ToString() != x.EntityState)
                r.Failures.Add($"entity_state expected {x.EntityState} but is {e.State}");
            if (x.EntityStateNot != null && e.State.ToString() == x.EntityStateNot)
                r.Failures.Add($"entity_state_not {x.EntityStateNot} but it is");
            if (x.TargetSpecified && e.TargetId != x.Target)
                r.Failures.Add($"target expected {x.Target ?? "none"} but is {e.TargetId ?? "none"}");
            if (x.AbilityFired != null && !m.AbilityCounts.ContainsKey(x.AbilityFired))
                r.Failures.Add($"ability_fired {x.AbilityFired} never fired");
            if (x.AbilityNotFired != null && m.AbilityCounts.ContainsKey(x.AbilityNotFired))
                r.Failures.Add($"ability_not_fired {x.AbilityNotFired} fired {m.AbilityCounts[x.AbilityNotFired]}x");
            if (x.Spotted != null && !e.EverSpotted.Contains(x.Spotted))
                r.Failures.Add($"spotted {x.Spotted} expected but never spotted");
            if (x.NotSpotted != null && e.EverSpotted.Contains(x.NotSpotted))
                r.Failures.Add($"not_spotted {x.NotSpotted} but was spotted");
            if (x.Hit != null && !m.Events.Any(ev => ev.Kind == "attack_hit" && ev.Detail != null && ev.Detail.EndsWith(" " + x.Hit)))
                r.Failures.Add($"hit {x.Hit} expected but she never hit them");
            if (x.MenaceMultAtLeast.HasValue && m.MenaceGainMult() + 1e-4f < x.MenaceMultAtLeast.Value)
                r.Failures.Add($"menace multiplier {m.MenaceGainMult():0.00} < {x.MenaceMultAtLeast}");
            return r;
        }
    }
}
