using System;
using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>
    /// Tomorrow's unease (data/scenarios/case1_kitchen_2b_unease.yaml, Story/UneaseScheduler): seeded and in whole ticks,
    /// spaced by its tension curve, each incident once, armed by story beats, held while the Echo is near or a scripted
    /// moment plays, placed by its rules, kept in snapshots, and never touching the Echo (CLAUDE.md rule 4).
    /// </summary>
    public class UneaseTests
    {
        private const string Case = "scenario.case1_kitchen_2b";

        private static StoryMatch Harrow(ulong seed = 1, int bots = 2, int humans = 0, Content? content = null) =>
            new StoryMatch(content ?? TestContent.Get(), new StoryOptions
            {
                Seed = seed, Stage = Stage.Tomorrow, Humans = humans, Bots = bots, BotSkill = 1,
            });

        private static List<SimEvent> Unease(StoryMatch m) => m.Events.Where(e => e.Kind == "unease").ToList();
        private static string IdOf(SimEvent e) => e.Detail!.Split(' ')[0];

        private static StoryMatch RunBots(ulong seed)
        {
            var m = Harrow(seed);
            foreach (var p in m.Tomorrow!.Players) p.Invulnerable = true;
            m.RunToEnd();
            return m;
        }

        // ---------------------------------------------------------------- the real file

        [Fact]
        public void TheCaseHasItsUneaseAndTheSceneSchedulesIt()
        {
            var c = TestContent.Get();
            Assert.True(c.Unease.ContainsKey(Case));
            Assert.False(c.Scenarios.ContainsKey("scenario_unease.case1_kitchen_2b"));     // not read as a case
            var m = Harrow();
            Assert.NotNull(m.Unease);
            Assert.Empty(UneaseScheduler.Check(c.Unease[Case], m.Scenario, m.Map.Def));
            Assert.Null(StoryFixture.Living().Unease);                                    // Today has none
        }

        [Fact]
        public void TheSameSeedGivesTheSameIncidentsAndOthersDiffer()
        {
            var a = Unease(RunBots(11)).Select(e => (e.Tick, e.Actor, e.Detail)).ToList();
            var b = Unease(RunBots(11)).Select(e => (e.Tick, e.Actor, e.Detail)).ToList();
            Assert.Equal(a, b);
            var others = new[] { 12UL, 13UL, 14UL }.Select(s => Unease(RunBots(s)).Select(e => (e.Tick, e.Detail)).ToList()).ToList();
            Assert.Contains(others, o => !o.SequenceEqual(a.Select(x => (x.Tick, x.Detail))));
        }

        [Fact]
        public void RealRunsKeepTheCurveTheHoldsAndPlayEachIncidentOnce()
        {
            var def = TestContent.Get().Unease[Case];
            int minGap = SimTime.Seconds(def.Curve.MinGapS), around = SimTime.Seconds(def.Holds.AroundEchoS);
            int fired = 0;
            for (ulong seed = 21; seed < 27; seed++)
            {
                var m = RunBots(seed);
                var u = Unease(m);
                fired += u.Count;
                Assert.True(u.Count <= def.Curve.MaxTotal);
                Assert.Equal(u.Count, u.Select(IdOf).Distinct().Count());                 // never twice
                for (int i = 1; i < u.Count; i++) Assert.True(u[i].Tick - u[i - 1].Tick >= minGap, $"seed {seed}: {u[i - 1].Detail} then {u[i].Detail}");
                var echoes = m.Scenario.Def.Stages.Tomorrow.Echoes.Select(e => SimTime.Seconds(e.AtS)).ToList();
                foreach (var e in u)
                {
                    Assert.DoesNotContain(echoes, t => Math.Abs(e.Tick - t) < around);
                    if (m.UnderstoodTick >= 0)
                        Assert.False(e.Tick >= m.UnderstoodTick && e.Tick < m.UnderstoodTick + SimTime.Seconds(def.Holds.AfterUnderstoodS), "during understood: " + e.Detail);
                    var inc = def.Incidents.First(x => x.Id == IdOf(e));
                    if (inc.Beat == null) Assert.True(e.Tick >= SimTime.Seconds(def.Curve.QuietStartS), "before the quiet start: " + e.Detail);
                    Assert.Equal(7, e.Detail!.Split(' ').Length);
                    Assert.NotNull(m.Tomorrow!.PlayerById(e.Actor));
                }
            }
            Assert.True(fired > 0, "no incident in six bot runs");
        }

        [Fact]
        public void TheEchoIsUntouchedByTheUnease()
        {
            var without = ContentLoader.Load();
            without.Unease.Clear();
            var a = Harrow(31);
            var b = Harrow(31, content: without);
            foreach (var p in a.Tomorrow!.Players.Concat(b.Tomorrow!.Players)) p.Invulnerable = true;
            a.RunToEnd();
            b.RunToEnd();
            Assert.Null(b.Unease);
            Assert.Equal(b.Tomorrow.Fingerprint(), a.Tomorrow.Fingerprint());              // the Echo, its Laws, the Wardens: the same
            Assert.Equal(b.Events.Where(e => e.Kind != "unease").Select(e => (e.Tick, e.Kind, e.Actor)),
                         a.Events.Where(e => e.Kind != "unease").Select(e => (e.Tick, e.Kind, e.Actor)));
        }

        [Fact]
        public void ASnapshotKeepsTheSchedule()
        {
            var a = Harrow(41);
            foreach (var p in a.Tomorrow!.Players) p.Invulnerable = true;
            a.Run(SimTime.Seconds(150));
            var snap = StorySnapshot.Take(a);
            int from = a.Tick;
            var b = StorySnapshot.Create(TestContent.Get(), snap);
            a.RunToEnd();
            b.RunToEnd();
            Assert.Equal(Unease(a).Where(e => e.Tick >= from).Select(e => (e.Tick, e.Actor, e.Detail)),
                         Unease(b).Select(e => (e.Tick, e.Actor, e.Detail)));
            Assert.Equal(a.Unease!.Count, b.Unease!.Count);
        }

        // ---------------------------------------------------------------- the curve (a test file, every place always fits)

        private static UneaseDef CurveDef(params (string id, string intensity)[] incidents) => new UneaseDef
        {
            Id = "scenario_unease.case1_kitchen_2b", Case = Case,
            Curve = new UneaseCurveDef
            {
                QuietStartS = 30, GapS = new List<float> { 20, 30 }, AfterShockS = new List<float> { 50, 60 },
                BuildBeforeShock = 2, MinGapS = 10, RetryS = 1, MaxTotal = incidents.Length,
            },
            Holds = new UneaseHoldsDef { EntityNearM = 0, AroundEchoS = 0, AfterUnderstoodS = 0 },
            Incidents = incidents.Select(x => new UneaseIncidentDef
            {
                Id = x.id, Presentation = "unease.breath_close", Intensity = x.intensity,
                Random = new UneaseRandomDef { WindowS = new List<float> { 0, 640 } }, Place = new UneasePlaceDef { Rule = "self" },
            }).ToList(),
        };

        /// <summary>Run a scheduler over a still scene (one Warden in the lobby, the Echo where it starts) for the stage's length.</summary>
        private static List<(int Tick, string Id)> Schedule(UneaseDef def, ulong seed, Action<StoryMatch, int>? each = null, int understoodTick = -1)
        {
            var m = Harrow(bots: 0, humans: 1);
            var got = new List<(int, string)>();
            int now = 0;
            var s = new UneaseScheduler(def, m.Scenario, seed, (actor, detail) => got.Add((now, detail.Split(' ')[0])));
            for (now = 0; now < m.Scenario.TomorrowTicks; now++)
            {
                each?.Invoke(m, now);
                s.Step(now, m.Tomorrow!, understoodTick);
            }
            return got;
        }

        [Fact]
        public void TheCurveBuildsUpBeforeAShockAndRecoversAfter()
        {
            var def = CurveDef(("unease.u1", "unease"), ("unease.s1", "shock"), ("unease.u2", "unease"), ("unease.u3", "unease"),
                               ("unease.s2", "shock"), ("unease.u4", "unease"));
            for (ulong seed = 1; seed <= 8; seed++)
            {
                var got = Schedule(def, seed);
                // all four quiet ones, and a shock; the second shock only if two quiet ones were left to build up to it
                Assert.True(got.Count >= 5 && got.Count(g => g.Id.StartsWith("unease.u")) == 4, $"seed {seed}: " + string.Join(", ", got));
                Assert.Equal(got.Count, got.Select(g => g.Id).Distinct().Count());
                Assert.True(got[0].Tick >= SimTime.Seconds(30));
                int since = 0;
                for (int i = 0; i < got.Count; i++)
                {
                    bool shock = got[i].Id.StartsWith("unease.s");
                    if (shock) { Assert.True(since >= 2, $"seed {seed}: a shock after {since} quieter ones"); since = 0; }
                    else since++;
                    if (i == 0) continue;
                    int gap = got[i].Tick - got[i - 1].Tick;
                    bool afterShock = got[i - 1].Id.StartsWith("unease.s");
                    int lo = SimTime.Seconds(afterShock ? 50 : 20), hi = SimTime.Seconds(afterShock ? 60 : 30) + UneaseScheduler.CheckEvery;
                    Assert.InRange(gap, lo, hi);
                }
            }
            Assert.NotEqual(Schedule(def, 1), Schedule(def, 2));
        }

        [Fact]
        public void NothingPlaysWhileTheBuildingHoldsItsBreath()
        {
            var def = CurveDef(("unease.u1", "unease"), ("unease.u2", "unease"));
            def.Holds.AfterUnderstoodS = 300;
            var got = Schedule(def, 3, understoodTick: SimTime.Seconds(10));
            Assert.All(got, g => Assert.True(g.Tick >= SimTime.Seconds(310)));
            def.Holds = new UneaseHoldsDef { EntityNearM = 1000, AroundEchoS = 0, AfterUnderstoodS = 0 };   // the Echo is "near" anywhere on its floor
            var near = Schedule(def, 3, (m, t) => { var p = m.Tomorrow!.Players[0]; p.Pos = p.PrevPos = m.Tomorrow.Entity.Pos; });
            Assert.Empty(near);
        }

        [Fact]
        public void ABeatArmsItsIncidentForTheWardenWhoTriggeredIt()
        {
            var def = CurveDef();
            def.Incidents.Add(new UneaseIncidentDef
            {
                Id = "unease.b1", Presentation = "unease.door_slams", Intensity = "shock",
                Beat = new UneaseBeatDef { When = "enter_room", Ids = new List<string> { "room.2b_kitchen" }, DelayS = new List<float> { 2, 3 }, ExpireS = 5 },
                Place = new UneasePlaceDef { Rule = "self" },
            });
            def.Curve.MaxTotal = 1;
            int entered = SimTime.Seconds(100);
            var got = Schedule(def, 5, (m, t) =>
            {
                var p = m.Tomorrow!.Players[0];
                p.Pos = p.PrevPos = t < entered ? m.Map.Room("room.lobby").Center : m.Map.Room("room.2b_kitchen").Center;
            });
            Assert.Single(got);
            Assert.InRange(got[0].Tick, entered + SimTime.Seconds(2), entered + SimTime.Seconds(3) + 2 * UneaseScheduler.CheckEvery);
        }

        [Fact]
        public void ABeatThatCannotBePlacedExpiresAndCanArmAgain()
        {
            var def = CurveDef();
            def.Incidents.Add(new UneaseIncidentDef
            {
                Id = "unease.b1", Presentation = "unease.clock_one_tick", Intensity = "unease",
                Beat = new UneaseBeatDef { When = "enter_room", Ids = new List<string> { "room.2b_kitchen" }, DelayS = new List<float> { 1, 1 }, ExpireS = 4 },
                Place = new UneasePlaceDef { Rule = "room", Room = "room.2b_kitchen" },
            });
            def.Curve.MaxTotal = 1;
            // into the kitchen at 100 s, straight out to the hall (the incident needs the kitchen), back in at 200 s and stay
            var got = Schedule(def, 6, (m, t) =>
            {
                var p = m.Tomorrow!.Players[0];
                string room = t < SimTime.Seconds(100) ? "room.lobby" : t < SimTime.Seconds(100.5f) ? "room.2b_kitchen"
                            : t < SimTime.Seconds(200) ? "room.2b_hall" : "room.2b_kitchen";
                p.Pos = p.PrevPos = m.Map.Room(room).Center;
            });
            Assert.Single(got);
            Assert.InRange(got[0].Tick, SimTime.Seconds(201), SimTime.Seconds(201) + 2 * UneaseScheduler.CheckEvery);
        }

        [Fact]
        public void AKeyClueArmsTheBreathBehindYou()
        {
            var m = Harrow(bots: 0, humans: 1);
            m.Tomorrow!.Players[0].Invulnerable = true;
            var dark = m.Map.Room("room.3d_darkroom").Center;
            var p = m.Tomorrow.Players[0];
            m.Run(SimTime.Seconds(160));                          // past Irene's echoes in 2B
            p.Pos = p.PrevPos = dark;
            m.SetInput("p1", new PlayerInput { Pos = dark });
            m.Step();
            int read = m.Tick;
            Assert.True(m.InspectClue("p1", "clue.chemical_stain"));
            Assert.True(m.Unease!.Armed("unease.breath_close") || m.Unease.HasFired("unease.breath_close"));
            for (int i = 0; i < SimTime.Seconds(20) && !m.Finished; i++) { m.SetInput("p1", new PlayerInput { Pos = dark }); m.Step(); }
            var breath = Unease(m).FirstOrDefault(e => IdOf(e) == "unease.breath_close");
            if (breath == null)
            {
                // only the honest holds may stop it: the Echo near this Warden, or on the hunt
                var e = m.Tomorrow.Entity;
                Assert.True(e.Pos.Floor == p.Pos.Floor && Vec2.Distance(e.Pos, p.Pos) < 12f || e.State >= EntityState.Stalk, "the breath never came");
                return;
            }
            Assert.Equal("p1", breath.Actor);
            Assert.InRange(breath.Tick, read + SimTime.Seconds(1.5f), read + SimTime.Seconds(3f + 15f));
        }

        // ---------------------------------------------------------------- places on the real building

        private static Player Stand(StoryMatch m, string roomId, Vec2? lookAt = null, float dx = 0f, float dy = 0f)
        {
            var p = m.Tomorrow!.Players[0];
            var c = m.Map.Room(roomId).Center;
            p.Pos = p.PrevPos = new Vec2(c.X + dx, c.Y + dy, c.Floor);
            if (lookAt.HasValue) p.Facing = Vec2.Heading(p.Pos, lookAt.Value);
            return p;
        }

        private static Vec2 DoorAt(StoryMatch m, string doorId)
        {
            var d = m.Map.Door(doorId);
            return new Vec2(d.Def.Pos[0], d.Def.Pos[1], d.A.Floor);
        }

        private static readonly UneaseViewDef View = new UneaseViewDef();

        [Fact]
        public void TheShadowNeedsALitDoorInFrontOfYouAndNobodyBehindIt()
        {
            var m = Harrow(bots: 0, humans: 2);
            var rule = new UneasePlaceDef { Rule = "door_light", MinM = 0.5f, MaxM = 7, View = "seen" };
            var door = DoorAt(m, "door.2b_hall_kitchen");
            var p = Stand(m, "room.2b_hall", door);
            m.Tomorrow!.Players[1].Pos = m.Map.Room("room.lobby").Center;
            Assert.Contains("room.2b_kitchen", m.Tomorrow.World.DimRooms);
            Assert.True(UneasePlaces.TryPlace(m.Tomorrow, View, rule, p, out var spot));
            Assert.Equal("door.2b_hall_kitchen", spot.Ref);
            Assert.Equal("room.2b_kitchen", spot.Room.Id);
            p.Facing += (float)Math.PI;                                                      // turned away
            Assert.False(UneasePlaces.TryPlace(m.Tomorrow, View, rule, p, out _));
            p.Facing -= (float)Math.PI;
            m.Tomorrow.Players[1].Pos = m.Map.Room("room.2b_kitchen").Center;              // someone in the kitchen would see nobody
            Assert.False(UneasePlaces.TryPlace(m.Tomorrow, View, rule, p, out _));
        }

        [Fact]
        public void TheDoorSlamsBehindYouNeverInFront()
        {
            var m = Harrow(bots: 0, humans: 1);
            var rule = new UneasePlaceDef { Rule = "door_behind", MinM = 0.5f, MaxM = 9, View = "behind" };
            var front = DoorAt(m, "door.3d_front");
            var p = Stand(m, "room.3d_hall", front);
            p.Facing += (float)Math.PI;                                                      // walked in: the front door is behind
            Assert.True(UneasePlaces.TryPlace(m.Tomorrow!, View, rule, p, out var spot));
            var at = DoorAt(m, spot.Ref!);
            Assert.True(Angles.Delta(Vec2.Heading(p.Pos, at), p.Facing) / Angles.Deg2Rad >= View.BehindDeg);
            p.Facing = Vec2.Heading(p.Pos, front);
            if (UneasePlaces.TryPlace(m.Tomorrow!, View, rule, p, out var other)) Assert.NotEqual("door.3d_front", other.Ref);
        }

        [Fact]
        public void StepsAboveTheLiftBellARadioAndTheStoppedClock()
        {
            var m = Harrow(bots: 0, humans: 1);
            var t = m.Tomorrow!;
            var p = Stand(m, "room.2b_kitchen");
            Assert.True(UneasePlaces.TryPlace(t, View, new UneasePlaceDef { Rule = "above" }, p, out var above));
            Assert.Equal(p.Pos.Floor + 1, above.Room.Floor);

            var clock = new UneasePlaceDef { Rule = "room", Room = "room.2b_kitchen", ClockStopped = "clock.2b_kitchen" };
            Assert.True(UneasePlaces.TryPlace(t, View, clock, p, out var c));
            Assert.Equal("clock.2b_kitchen", c.Ref);
            Assert.True(t.World.WindClock("clock.2b_kitchen", 100));                           // a wound clock is the Law's
            Assert.False(UneasePlaces.TryPlace(t, View, clock, p, out _));

            p = Stand(m, "room.2_corridor");
            Assert.True(UneasePlaces.TryPlace(t, View, new UneasePlaceDef { Rule = "lift_landing", MinM = 0, MaxM = 14 }, p, out var lift));
            Assert.Equal("stop.lift_2", lift.Ref);

            var radio = new UneasePlaceDef { Rule = "room_near", Kinds = new List<string> { "room" }, MinM = 4, MaxM = 14, View = "unseen" };
            if (UneasePlaces.TryPlace(t, View, radio, p, out var r))
            {
                Assert.Equal(p.Pos.Floor, r.Room.Floor);
                Assert.Equal("room", r.Room.Def.Kind);
                Assert.True(UneasePlaces.ViewOk(View, "unseen", p, r.At));
            }
            Assert.False(UneasePlaces.TryPlace(t, View, new UneasePlaceDef { Rule = "here_lamp", Kinds = new List<string> { "corridor" } }, Stand(m, "room.3_corridor"), out _));
            Assert.True(UneasePlaces.TryPlace(t, View, new UneasePlaceDef { Rule = "here_lamp", Kinds = new List<string> { "corridor" } }, Stand(m, "room.2_corridor"), out _));
        }
    }
}
