using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Laws;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.State;
using HollowLaws.Sim.Story;
using HollowLaws.Sim.World;
using Xunit;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>
    /// The Echo on the real Harrow Court (research/31 §6, P4): it travels the building's structure by the links its walker
    /// type may use, it is heard on the way, it knocks for at least 0.6 s before it comes out of a hatch, it never appears
    /// anywhere, the director never moves it, its Laws hold, the victim's echoes play in order, the imitation repeats only
    /// what was recorded, "understood too much" plays its sounds, and leaving vs staying is a real choice.
    /// </summary>
    public class EchoTests
    {
        public static StoryMatch Harrow(ulong seed = 1, int bots = 2, int humans = 0, int skill = 1, bool leave = false) =>
            new StoryMatch(TestContent.Get(), new StoryOptions
            {
                Seed = seed, Stage = Stage.Tomorrow, Humans = humans, Bots = bots, BotSkill = skill, BotsLeaveWhenUnderstood = leave,
            });

        /// <summary>Per-tick record of the Echo for the honest-rule checks.</summary>
        private sealed class Trace
        {
            public readonly List<(int Tick, Vec2 Pos, bool Shaft, EntityState State)> Ticks = new List<(int, Vec2, bool, EntityState)>();
            public bool SeenInShaft;
        }

        private static Trace RunTraced(StoryMatch m, int maxTicks = int.MaxValue)
        {
            var t = new Trace();
            var e = m.Tomorrow!.Entity;
            while (!m.Finished && m.Tick < maxTicks)
            {
                m.Step();
                t.Ticks.Add((m.Tick, e.Pos, e.InStructure, e.State));
                if (e.InStructure)
                    foreach (var p in m.Tomorrow.Players)
                        if (m.Tomorrow.SeesEntity(p, 100f) || m.Tomorrow.IsWatching(p, 100f, 180f) || m.Tomorrow.Brain.SightRate(p) > 0) t.SeenInShaft = true;
            }
            return t;
        }

        private static (string Link, string Node) Where(SimEvent e)
        {
            var parts = (e.Detail ?? "").Split(' ');
            int k = e.Kind == "echo_travel" ? 1 : 0;
            return (parts[k], parts[k + 1]);
        }

        [Fact]
        public void TheSceneRunsInHarrowCourtInItsTomorrowState()
        {
            var m = Harrow();
            var t = m.Tomorrow!;
            Assert.Equal("map.harrow_court", t.Map.Def.Id);
            Assert.True(t.StructureBody);
            Assert.NotNull(t.Links);
            Assert.True(t.Links!.Lifts[0].Stuck);                                          // the lift hangs between 1 and 2
            Assert.True(t.World.IsDark(t.Map.Room("room.2b_bedroom")));                     // lights off
            Assert.False(t.World.IsDark(t.Map.Room("room.2b_kitchen")));                    // the scene's dim rooms
            Assert.Contains(t.LairRoomId, new[] { "room.lift_pit", "room.lift_motor_room" }); // it rests in the structure
            Assert.Equal(new[] { "law.repeats_victims_route", "law.cannot_cross_ticking_clock", "law.blind_in_reflected_light" }, t.Laws.Select(l => l.Def.Id));
            Assert.True(t.Laws[2].IsHidden);
            Assert.Equal(12, t.World.Fixtures.Count);
            Assert.Contains("clock.1a_hall", t.World.ClocksTicking);                       // Mrs Rook winds hers
            Assert.All(t.Clues, c => Assert.Contains(c.RoomId, m.Scenario.Def.Stages.Tomorrow.LawClueRooms));
        }

        /// <summary>CLAUDE.md rule 4 for a body that travels the structure (three seeds, a person wandering, bots).</summary>
        [Theory]
        [InlineData(1UL)]
        [InlineData(2UL)]
        [InlineData(3UL)]
        public void TheEchoTravelsTheStructureHonestly(ulong seed)
        {
            var m = Harrow(seed, bots: 2, skill: 1);
            var tr = RunTraced(m);
            var t = m.Tomorrow!;
            var ev = t.Events;
            Assert.False(tr.SeenInShaft, "nobody sees or watches it inside a shaft");

            // floors change only inside a shaft (never the stairs), and it never jumps
            float maxWalk = t.Body.Speeds.ChaseMax * SimTime.Dt + 1e-3f;
            float maxClimb = 0f;
            foreach (var e in t.Map.AllLinkEdges) maxClimb = Math.Max(maxClimb, Vec2.Distance(new Vec2(e.From.Pos.X, e.From.Pos.Y), new Vec2(e.To.Pos.X, e.To.Pos.Y)));
            for (int i = 1; i < tr.Ticks.Count; i++)
            {
                var (tick, pos, shaft, _) = tr.Ticks[i];
                var prev = tr.Ticks[i - 1];
                if (pos.Floor != prev.Pos.Floor) Assert.True(shaft || prev.Shaft, $"floor changed outside a shaft at tick {tick}");
                float flat = (float)Math.Sqrt((pos.X - prev.Pos.X) * (pos.X - prev.Pos.X) + (pos.Y - prev.Pos.Y) * (pos.Y - prev.Pos.Y));
                if (!shaft && !prev.Shaft) Assert.True(flat <= maxWalk, $"walked {flat:0.00} m in a tick at {tick}");
                else Assert.True(flat <= maxClimb + 0.01f, $"jumped {flat:0.00} m in a shaft at {tick}");
            }

            // every shaft it used is one its walker type may use (openings for the Echo, painted-shut hatches never)
            var enters = ev.Where(e => e.Kind == "echo_enter").ToList();
            Assert.NotEmpty(enters);
            foreach (var e in ev.Where(e => e.Kind is "echo_enter" or "echo_windup" or "echo_emerge"))
            {
                var (link, node) = Where(e);
                var n = t.Map.Node(node);
                Assert.Equal(link, n.Link.Id);
                Assert.True(n.Allows(Walker.Echo) && n.Def.Openable, $"{e.Kind} by {node}");
            }

            // it comes out only after knocking at that opening for at least 0.6 s
            var emerges = ev.Where(e => e.Kind == "echo_emerge").ToList();
            Assert.NotEmpty(emerges);
            foreach (var em in emerges)
            {
                var w = ev.LastOrDefault(x => x.Kind == "echo_windup" && x.Tick <= em.Tick && Where(x).Node == Where(em).Node);
                Assert.NotNull(w);
                Assert.True(em.Tick - w!.Tick >= SimTime.Seconds(0.6f), $"came out {em.Tick - w.Tick} ticks after its knock");
                var at = t.Map.Node(Where(em).Node).Pos;
                var rec = tr.Ticks.First(x => x.Tick == em.Tick + 1);
                Assert.Equal(at.Floor, rec.Pos.Floor);                                     // out of that very hatch
            }

            // attacks: windup >= 0.6 s, never from inside a shaft
            var windups = ev.Where(x => x.Kind == "attack_windup").ToList();
            foreach (var hit in ev.Where(x => x.Kind == "attack_hit"))
            {
                var w = windups.LastOrDefault(x => x.Tick <= hit.Tick);
                Assert.NotNull(w);
                Assert.True(hit.Tick - w!.Tick >= SimTime.Seconds(0.6f));
                Assert.False(tr.Ticks.First(x => x.Tick == hit.Tick + 1).Shaft);
            }
            // it is heard on the way, and the story passes all of it on for the presentation (online too)
            Assert.Contains(ev, e => e.Kind == "echo_travel");
            Assert.Equal(ev.Count(e => e.Kind == "echo_emerge"), m.Events.Count(e => e.Kind == "echo_emerge"));
        }

        [Fact]
        public void TheDirectorNeverMovesItInAShaft()
        {
            var m = Harrow(4, bots: 2, skill: 1);
            var e = m.Tomorrow!.Entity;
            while (!e.InStructure && !m.Finished) m.Step();
            Assert.True(e.InStructure);
            var (pos, edge, tick) = (e.Pos, e.ShaftEdge, e.ShaftTick);
            for (int i = 0; i < SimTime.Seconds(60); i++) m.Tomorrow.Director.Tick();
            Assert.Equal(pos, e.Pos);
            Assert.Equal(edge, e.ShaftEdge);
            Assert.Equal(tick, e.ShaftTick);
        }

        [Fact]
        public void ASessionSavedWithTheEchoInAShaftRunsOnIdentically()
        {
            var a = Harrow(5, bots: 2, skill: 3);
            var e = a.Tomorrow!.Entity;
            while (!(e.InStructure && e.ShaftTick > 3) && !a.Finished) a.Step();
            Assert.True(e.InStructure);
            var snap = StorySnapshot.Take(a);
            var b = StorySnapshot.Create(TestContent.Get(), snap);
            Assert.Equal(snap, StorySnapshot.Take(b));
            Assert.True(b.Tomorrow!.Entity.InStructure);
            Assert.Equal(e.ShaftEdge, b.Tomorrow.Entity.ShaftEdge);
            int from = a.Tick;
            a.Run(SimTime.Seconds(90));
            b.Run(SimTime.Seconds(90));
            string[] After(StoryMatch m) => m.Events.Where(x => x.Tick >= from).Select(x => $"{x.Tick}|{x.Kind}|{x.Actor}|{x.Detail}").ToArray();
            Assert.Equal(After(a), After(b));
            Assert.Equal(StorySnapshot.Take(a), StorySnapshot.Take(b));
        }

        [Fact]
        public void TheSameSeedPlaysTheSameSceneAndAnotherSeedAnother()
        {
            var a = Harrow(6, bots: 2, skill: 3);
            var b = Harrow(6, bots: 2, skill: 3);
            var c = Harrow(7, bots: 2, skill: 3);
            a.Run(SimTime.Seconds(240)); b.Run(SimTime.Seconds(240)); c.Run(SimTime.Seconds(240));
            Assert.Equal(a.Fingerprint(), b.Fingerprint());
            Assert.NotEqual(a.Fingerprint(), c.Fingerprint());
        }

        // ---------------- the Laws in the building ----------------

        /// <summary>One Warden stands in the lobby, out of everyone's way: the Echo walks her route to the kitchen.</summary>
        [Fact]
        public void HerEchoesDrawItToTheKitchenAndItStandsThere()
        {
            var m = Harrow(1, bots: 0, humans: 1);
            var t = m.Tomorrow!;
            var lobby = t.Map.Room("room.lobby").Center;
            int inKitchen = 0;
            while (m.Tick < SimTime.Seconds(160))
            {
                m.SetInput("p1", new PlayerInput { Pos = lobby });
                m.Step();
                if (m.Tick >= SimTime.Seconds(100) && t.RoomOf(t.Entity.Pos).Id == "room.2b_kitchen" && !t.Entity.InStructure) inKitchen++;
            }
            Assert.Contains(t.Events, e => e.Kind == "ability" && (e.Detail ?? "").StartsWith("repeats_route room.2b_kitchen"));
            Assert.True(inKitchen > SimTime.Seconds(25), $"in the kitchen {inKitchen} ticks of the last 60 s");
            // then it moves on along her route: the hatch knock on the stair at 190 s
            while (m.Tick < SimTime.Seconds(200)) { m.SetInput("p1", new PlayerInput { Pos = lobby }); m.Step(); }
            Assert.Equal("room.2_stair", ((RepeatsVictimsRoute)t.Law("repeats_victims_route")!).ActiveStop(t)?.Room);
            Assert.Equal("room.2_stair", t.Entity.ForcedGoalRoom);
            while (m.Tick < SimTime.Seconds(230)) { m.SetInput("p1", new PlayerInput { Pos = lobby }); m.Step(); }
            Assert.Null(t.Entity.ForcedGoalRoom);                                                   // between her moments it is free
        }

        /// <summary>A Warden winds the kitchen clock: drawn there by her echoes, it cannot come in while it ticks.</summary>
        [Fact]
        public void AWoundKitchenClockKeepsItOut()
        {
            var m = Harrow(1, bots: 0, humans: 1);
            var t = m.Tomorrow!;
            var kitchen = t.Map.Room("room.2b_kitchen");
            var spot = new Vec2(18.6f, 9.0f, kitchen.Floor);
            var p = t.PlayerById("p1")!;
            p.Pos = p.PrevPos = spot;                                                     // placed in the kitchen (test)
            p.Invulnerable = true;
            Assert.False(m.Apply(new StoryCommand(StoryCommandKind.UseCounter, "p1", "wind_clock", "clock.lobby")));   // out of reach
            Assert.True(m.Apply(new StoryCommand(StoryCommandKind.UseCounter, "p1", "wind_clock", "clock.2b_kitchen")));
            Assert.Contains("clock.2b_kitchen", t.World.ClocksTicking);
            int ticking = SimTime.Seconds(75);
            for (int i = 0; i < ticking - 2; i++)
            {
                m.SetInput("p1", new PlayerInput { Pos = spot });
                m.Step();
                Assert.False(t.RoomOf(t.Entity.Pos) == kitchen && !t.Entity.InStructure, $"in the kitchen at {m.Tick} while the clock ticks");
            }
            Assert.Contains(t.Events, e => e.Kind == "clock_wound");
            // it stops; her echoes still call; now it comes in (through the door or the hatch)
            bool cameIn = false;
            for (int i = 0; i < SimTime.Seconds(40) && !cameIn; i++)
            {
                m.SetInput("p1", new PlayerInput { Pos = spot });
                m.Step();
                cameIn = t.RoomOf(t.Entity.Pos) == kitchen && !t.Entity.InStructure;
            }
            Assert.Contains(t.Events, e => e.Kind == "clock_stopped" && e.Detail == "clock.2b_kitchen");
            Assert.True(cameIn, "with the clock stopped it came into the kitchen");
        }

        /// <summary>In the Vales' hall mirror's light, torch on, it looks through you; a step out of it and it sees you.</summary>
        [Fact]
        public void InTheHallMirrorsLightItCannotSeeYou()
        {
            var m = Harrow(2, bots: 0, humans: 1);
            var t = m.Tomorrow!;
            var hall = t.Map.Room("room.2b_hall");
            var mirror = t.World.Fixture("mirror.2b_hall")!;
            var p = t.PlayerById("p1")!;
            p.Pos = p.PrevPos = mirror.Pos;
            p.FlashlightOn = true;
            p.Invulnerable = true;
            var e = t.Entity;
            e.State = EntityState.Patrol;
            e.Pos = new Vec2(hall.X + hall.W - 0.4f, hall.Y + 0.4f, hall.Floor);
            e.Facing = Vec2.Heading(e.Pos, p.Pos);
            Assert.True(BlindInReflectedLight.InReflectedLight(t, p));
            Assert.Equal(0f, t.Brain.SightRate(p));
            p.Pos = p.PrevPos = new Vec2(hall.X + 1.6f, hall.Y + 0.5f, hall.Floor);   // out of the mirror's light
            Assert.False(BlindInReflectedLight.InReflectedLight(t, p));
            Assert.True(t.Brain.SightRate(p) > 0f);
        }

        [Fact]
        public void TheDarkroomSafelightHidesYouOnceSwitchedOn()
        {
            var m = Harrow(2, bots: 0, humans: 1);
            var t = m.Tomorrow!;
            var dark = t.Map.Room("room.3d_darkroom");
            var p = t.PlayerById("p1")!;
            p.Pos = p.PrevPos = dark.Center;
            Assert.False(BlindInReflectedLight.InReflectedLight(t, p));
            Assert.True(t.UseCounter("p1", "safelight"));
            Assert.True(BlindInReflectedLight.InReflectedLight(t, p));
            Assert.Contains(t.Events, e => e.Kind == "safelight_on");
        }

        // ---------------- the victim's echoes, "understood too much", leaving ----------------

        [Fact]
        public void TheThirteenEchoesPlayInOrderOnTimeWithTheirPlaces()
        {
            var m = Harrow(3, bots: 0, humans: 1);
            var t = m.Tomorrow!;
            var lobby = t.Map.Room("room.lobby").Center;
            while (!m.Finished && m.Tick <= SimTime.Seconds(401)) { m.SetInput("p1", new PlayerInput { Pos = lobby }); m.Step(); }
            var defs = m.Scenario.Def.Stages.Tomorrow.Echoes;
            var played = m.Events.Where(e => e.Kind == "echo").ToList();
            Assert.Equal(13, defs.Count);
            Assert.Equal(defs.Select(d => SimTime.Seconds(d.AtS)), played.Select(e => e.Tick));
            Assert.Equal(defs.Select(d => d.Presentation), played.Select(e => e.Detail));
            Assert.Equal(defs.Select(d => d.Room), played.Select(e => e.Actor));
            foreach (var d in defs)
            {
                var room = t.Map.Room(d.Room);
                Assert.NotNull(d.Pos);
                Assert.True(d.Pos![0] >= room.X - 0.05f && d.Pos[0] <= room.X + room.W + 0.05f && d.Pos[1] >= room.Y - 0.05f && d.Pos[1] <= room.Y + room.D + 0.05f, d.Presentation);
            }
        }

        [Fact]
        public void UnderstoodTooMuchPlaysTheStreetDoorAndTheStepsAndRousesIt()
        {
            var m = Harrow(1, bots: 0, humans: 1);
            var t = m.Tomorrow!;
            var p = t.PlayerById("p1")!;
            p.Invulnerable = true;
            foreach (var c in m.Scenario.Def.Clues.Where(c => c.Key).Take(3))
            {
                p.Pos = p.PrevPos = t.Map.Room(c.Room).Center;
                Assert.True(m.InspectClue("p1", c.Id));
            }
            Assert.True(m.Understood);
            Assert.True(t.Brain.Roused);
            Assert.NotEqual(EntityState.Dormant, t.Entity.State);
            int at = m.UnderstoodTick;
            m.Run(SimTime.Seconds(35));
            var sounds = m.Scenario.Def.Stages.Tomorrow.UnderstoodSounds;
            var cues = m.Events.Where(e => e.Kind == "understood_cue").ToList();
            Assert.Equal(sounds.Select(s => s.Cue), cues.Select(e => e.Detail));
            Assert.Equal(sounds.Select(s => s.Room), cues.Select(e => e.Actor));
            Assert.Equal(sounds.Select(s => at + SimTime.Seconds(s.AtS)), cues.Select(e => e.Tick));
            Assert.Equal("room.2_stair", cues.Last().Actor);                                 // the steps stop on the case floor
        }

        [Fact]
        public void LeavingKeepsWhatYouReadButBeingTakenLosesWhatYouReadAfterItNoticedYou()
        {
            StoryMatch Read(out List<string> after)
            {
                var m = Harrow(1, bots: 0, humans: 1);
                var t = m.Tomorrow!;
                var p = t.PlayerById("p1")!;
                p.Invulnerable = true;
                foreach (var c in m.Scenario.Def.Clues.Where(c => c.Key).Take(3)) { p.Pos = p.PrevPos = t.Map.Room(c.Room).Center; m.InspectClue("p1", c.Id); }
                after = new List<string>();
                foreach (var c in m.Scenario.Def.Clues.Where(c => !m.Progress.Clues.Contains(c.Id)).Take(2))
                {
                    p.Pos = p.PrevPos = t.Map.Room(c.Room).Center;
                    Assert.True(m.InspectClue("p1", c.Id));
                    after.Add(c.Id);
                }
                Assert.Equal(after, m.UnsecuredClues);
                return m;
            }
            var left = Read(out var a1);
            var lt = left.Tomorrow!;
            lt.PlayerById("p1")!.Pos = lt.Map.Room("room.lobby").Center;
            Assert.True(left.LeaveScene("p1"));
            Assert.Equal(5, left.Progress.Clues.Count);
            Assert.All(a1, c => Assert.Contains(c, left.Progress.Clues));

            var taken = Read(out var a2);
            var tp = taken.Tomorrow!.PlayerById("p1")!;
            tp.Invulnerable = false;
            tp.WakeUpsLeft = 0;
            taken.Tomorrow.HitPlayer(tp, "down");
            taken.Run(SimTime.Seconds(40));                                                     // bleeds out alone
            Assert.True(taken.Finished);
            Assert.True(StoryFixture.Has(taken, "stage_end", "tomorrow", "taken"));
            Assert.True(StoryFixture.Has(taken, "clues_lost", "story", "2 "));
            Assert.Equal(3, taken.Progress.Clues.Count);                                      // the three before it noticed
            Assert.All(a2, c => Assert.DoesNotContain(c, taken.Progress.Clues));
        }

        // ---------------- the imitation ----------------

        private static (StoryMatch M, SimEvent Start, List<TrailSample> Recorded, List<(int Tick, Vec2 Pos)> Walked) FirstImitation(IEnumerable<ulong> seeds, int bots)
        {
            var reasons = new List<string>();
            foreach (var seed in seeds)
            {
                var m = Harrow(seed, bots: bots, skill: 1);
                var t = m.Tomorrow!;
                List<TrailSample>? recorded = null;
                SimEvent? start = null;
                var walked = new List<(int, Vec2)>();
                while (!m.Finished)
                {
                    m.Step();
                    if (t.Entity.State == EntityState.Imitate)
                    {
                        if (start == null)
                        {
                            start = t.Events.Last(e => e.Kind == "imitation_start");
                            var trail = t.FindTrail(start.Actor)!;
                            recorded = Enumerable.Range(0, trail.Count).Select(trail.At).ToList();
                        }
                        walked.Add((m.Tick, t.Entity.Pos));
                    }
                    else if (start != null)
                    {
                        // only an imitation the Echo walked to its end shows what it repeats; one it broke off (a Warden
                        // came near) says nothing about the line. The furniture's footprints change who meets whom, so
                        // the first imitation in a seed is not always a whole one.
                        var why = t.Events.LastOrDefault(e => e.Kind == "imitation_end")?.Detail ?? "";
                        if (why == "the stretch is walked") return (m, start, recorded!, walked);
                        reasons.Add(why);
                        start = null; recorded = null; walked.Clear();
                    }
                }
            }
            throw new Xunit.Sdk.XunitException("no whole imitation in these seeds; ended by: " + string.Join(" | ", reasons));
        }

        private static float DistanceToRecording(Vec2 p, List<TrailSample> rec, int from, int to)
        {
            float best = float.MaxValue;
            var w = rec.Where(s => s.Tick >= from && s.Tick <= to).ToList();
            for (int i = 0; i + 1 < w.Count; i++)
                if (w[i].Floor == p.Floor) best = Math.Min(best, WorldMap.DistanceToSegment(p, w[i].Pos, w[i + 1].Pos));
            if (w.Count == 1) best = Vec2.Distance(p, w[0].Pos);
            return best;
        }

        [Fact]
        public void TheImitationRepeatsOnlyWhatTheWornWardenReallyWalked()
        {
            var (m, start, rec, walked) = FirstImitation(Enumerable.Range(1, 24).Select(i => (ulong)i), bots: 2);   // wide: the layout decides who meets whom
            var parts = start.Detail!.Split(' ');
            int from = int.Parse(parts[0], CultureInfo.InvariantCulture), to = int.Parse(parts[1], CultureInfo.InvariantCulture);
            var im = m.Tomorrow!.Body.Imitation!;
            Assert.True(to > from);
            Assert.True(start.Tick - to >= SimTime.Seconds(im.MinAgeS), "it repeats the past, never the present");
            Assert.True(to - from <= SimTime.Seconds(im.MaxLengthS));
            Assert.Contains(rec, s => s.Tick == from);
            Assert.Contains(rec, s => s.Tick == to);
            // it first walks the last couple of metres to the recording, then stays on the recorded line
            var onLine = walked.SkipWhile(w => DistanceToRecording(w.Pos, rec, from, to) > 0.01f).ToList();
            Assert.NotEmpty(onLine);
            Assert.True(walked.Count - onLine.Count <= SimTime.Seconds(im.StartWithinM / m.Tomorrow.Body.Speeds.ChaseMax) + 2);
            foreach (var w in onLine) Assert.True(DistanceToRecording(w.Pos, rec, from, to) < 0.02f, $"off the recording at {w.Tick}");
            // the worn Warden was far from it (the copy is out of place) and nobody saw it start
            Assert.Contains(m.Tomorrow.Events, e => e.Kind == "imitation_end" && e.Actor == start.Actor);
            Assert.Contains(m.Events, e => e.Kind == "imitation_start");                       // passed on to the presentation
            Assert.Equal(1, m.Tomorrow.Entity.ImitationsDone);
        }

        [Fact]
        public void SoloItWearsYourOwnPast()
        {
            var (m, start, _, _) = FirstImitation(new ulong[] { 1, 2, 3, 4, 5, 6, 7, 8 }, bots: 1);
            Assert.Equal("p1", start.Actor);
            var parts = start.Detail!.Split(' ');
            Assert.True(start.Tick - int.Parse(parts[1], CultureInfo.InvariantCulture) >= SimTime.Seconds(m.Tomorrow!.Body.Imitation!.SoloMinAgeS));
        }

        [Fact]
        public void ItImitatesOnlyOnceACase()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var m = Harrow(seed, bots: 2, skill: 1);
                m.RunToEnd();
                Assert.True(m.Tomorrow!.Events.Count(e => e.Kind == "imitation_start") <= 1);
            }
        }

        // ---------------- bots that learn a Law ----------------

        /// <summary>
        /// "Headless Tomorrow with bots learning a Law to survive": solo bots that stay for every clue. Bots that learn
        /// the Echo's Laws (from what they see it do and the Law clues in the scene) and use them get out alive more often
        /// than bots that spend the same time learning but never act on it; and they did use them.
        /// </summary>
        [Fact]
        public void BotsThatLearnItsLawsAndUseThemSurviveMoreOften()
        {
            int leftLearn = 0, leftUse = 0, counters = 0, learnt = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var a = Harrow(seed, bots: 1, skill: 2);
                a.RunToEnd();
                if (StoryFixture.Has(a, "stage_end", "tomorrow", "left")) leftLearn++;
                var b = Harrow(seed, bots: 1, skill: 3);
                b.RunToEnd();
                if (StoryFixture.Has(b, "stage_end", "tomorrow", "left")) leftUse++;
                counters += b.Events.Count(e => e.Kind == "bot_counter");
                learnt += b.Tomorrow!.Laws.Count(l => b.Bots.Knows(l.Def.Id));
            }
            Assert.True(learnt >= 12, $"Laws learnt over 12 scenes: {learnt}");
            Assert.True(counters > 0);
            Assert.True(leftUse > leftLearn, $"left alive: using the Laws {leftUse}/12, only learning {leftLearn}/12");
        }
    }
}
