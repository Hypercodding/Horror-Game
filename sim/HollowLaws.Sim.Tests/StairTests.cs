using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>
    /// Owner 2026-10-16: "they are steering through staircase rails on first floor, can easily go from half of stair to the
    /// room on right which a player can't". The Saltmarsh ward stair is a flight along the stairwell's west wall (x 40-41.75,
    /// foot y 2.6, landing y 8.6-10); a guard rail closes its open side and the Matron's office floor has a hole over it.
    /// Walkers (teammates and the Matron) may get on and off the flight only at its foot and its head, never through the
    /// rail, never over the hole.
    /// </summary>
    public class StairTests
    {
        // the flight on floor 0 (a walker here is on the stair), the rail line, the hole on floor 1
        private const float LaneX0 = 40f, RailX = 41.75f, FootY = 2.6f, TopY = 10f;
        private static readonly (float x0, float y0, float x1, float y1) Hole = (40f, 2.55f, 41.8f, 8f);

        private static bool InLane(Vec2 p) => p.Floor == 0 && p.X > LaneX0 - 0.01f && p.X < RailX && p.Y > FootY && p.Y < TopY;
        private static bool InHole(Vec2 p) => p.Floor == 1 && p.X > Hole.x0 && p.X < Hole.x1 && p.Y > Hole.y0 && p.Y < Hole.y1;

        /// <summary>Does the step a-b cross the rail (the line x = 41.75 from the foot to the north wall) on floor 0?</summary>
        private static bool CrossesRail(Vec2 a, Vec2 b)
        {
            if (a.Floor != 0 || b.Floor != 0 || (a.X - RailX) * (b.X - RailX) > 0f || a.X == b.X) return false;
            float t = (RailX - a.X) / (b.X - a.X);
            float y = a.Y + t * (b.Y - a.Y);
            return y > FootY && y < TopY;
        }

        private static bool CrossesHole(Vec2 a, Vec2 b)
        {
            if (a.Floor != 1 || b.Floor != 1) return false;
            for (int k = 0; k <= 8; k++)
            {
                float t = k / 8f;
                if (InHole(new Vec2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, 1))) return true;
            }
            return false;
        }

        /// <summary>Checks one walker's step and says what was wrong (null when it is a step a person could take).</summary>
        private static string? BadStep(Match m, Vec2 a, Vec2 b, bool backstageAllowed)
        {
            if (InHole(b)) return $"stands over the stair hole at {b}";
            if (CrossesRail(a, b)) return $"went through the stair rail {a} -> {b}";
            if (CrossesHole(a, b)) return $"walked over the stair hole {a} -> {b}";
            if (a.Floor != b.Floor)
            {
                // a floor changes only at a doorway between floors (a walker may reach it, go through and step on in one tick)
                foreach (var d in m.Map.Doors)
                {
                    if (!(d.Stairs || (backstageAllowed && d.Backstage))) continue;
                    if (Vec2.Distance(a, new Vec2(d.Def.Pos[0], d.Def.Pos[1], a.Floor)) < 0.6f && Vec2.Distance(b, new Vec2(d.Def.Pos[0], d.Def.Pos[1], b.Floor)) < 0.6f)
                        return null;
                }
                return $"changed floor away from the stair head: {a} -> {b}";
                return null;
            }
            // off the flight on floor 0: only down at its foot
            if (InLane(a) && !InLane(b) && b.Floor == 0 && !(b.Y <= FootY + 0.01f && b.X > LaneX0 - 0.01f && b.X < RailX))
                return $"left the stair halfway: {a} -> {b}";
            if (!InLane(a) && InLane(b) && a.Floor == 0 && !(a.Y <= FootY + 0.01f && a.X > LaneX0 - 0.01f && a.X < RailX))
                return $"got on the stair halfway: {a} -> {b}";
            return null;
        }

        [Fact]
        public void TheMapGivesTheStairOnlyTwoEnds()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 1, Humans = 0, Bots = 1, MapId = "map.saltmarsh_slice" });
            var stair = m.Map.Room("room.stairwell");
            Assert.Equal(new[] { "door.stair_upper", "door.ward_stair" }, stair.Doors.Select(d => d.Id).OrderBy(x => x));
            // the rail and the hole are solid for every walker
            Assert.True(m.Map.Blocked(new Vec2(41.75f, 6f, 0)));
            Assert.True(m.Map.Blocked(new Vec2(41f, 5f, 1)));
            Assert.False(m.Map.Blocked(new Vec2(40.5f, 6f, 0)), "the flight itself is free");
            // the landing at the head (no room's rectangle covers it) is the upper ward's, not the office's
            foreach (var at in new[] { new Vec2(41f, 8.7f, 1), new Vec2(40.5f, 9.5f, 1), new Vec2(44.8f, 9.9f, 1) })
                Assert.Equal("room.ward_upper", m.RoomOf(at).Id);
        }

        [Fact]
        public void FromTheStairHeadToTheOfficeIsThroughTheWardAndTheOfficeDoor()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 1, Humans = 0, Bots = 1, MapId = "map.saltmarsh_slice" });
            var head = new Vec2(40f, 9f, 1);
            foreach (var goal in new[] { m.Map.Room("room.matron_office").Center, new Vec2(46f, 6f, 1), new Vec2(41.2f, 6.8f, 1) })
            {
                var path = m.Map.FindPath(head, goal, _ => true)!;
                Assert.NotNull(path);
                Assert.Contains(path, w => w.Floor == 1 && w.X == 40f && w.Y == 1.2f);           // the office door
                Assert.DoesNotContain(path, w => w.Floor == 1 && w.X >= 40f && w.Y > 1.2f && w.Y < 8.5f && m.RoomOf(w).Id != "room.matron_office");
                Assert.True(path.IndexOf(path.First(w => w.Floor == 1 && w.X == 40f && w.Y == 1.2f)) > 0, "it goes through the ward first");
                Assert.False(InHole(path[path.Count - 1]), "a goal over the hole is moved off it");
                Assert.True(path.Take(path.Count - 1).All(w => w.X <= 40.5f), "nothing but the ward and the doorway before the office");
            }
        }

        [Fact]
        public void HalfwayUpTheFlightTheWayToAnywhereIsByItsEnds()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 1, Humans = 0, Bots = 1, MapId = "map.saltmarsh_slice" });
            var bot = m.Players.First(p => p.IsBot);
            var goals = new[]
            {
                m.Map.Room("room.matron_office").Center, new Vec2(46f, 6f, 1), new Vec2(43.5f, 5f, 0), new Vec2(44f, 9.5f, 0),
                m.Map.Room("room.ward_upper").Center, m.Map.Room("room.ward_lower").Center, new Vec2(42.5f, 1f, 0),
            };
            foreach (var start in new[] { new Vec2(40.5f, 5f, 0), new Vec2(40.9f, 7.9f, 0), new Vec2(41.3f, 3.2f, 0), new Vec2(40f, 9f, 1), new Vec2(40f, 9f, 0) })
                foreach (var goal in goals)
                {
                    bot.Pos = bot.PrevPos = start;
                    var prev = start;
                    for (int i = 0; i < SimTime.Seconds(40) && Vec2.Distance(bot.Pos, goal) > 0.4f; i++)
                    {
                        m.Bots.MoveToward(bot, goal, false);
                        var bad = BadStep(m, prev, bot.Pos, false);
                        Assert.True(bad == null, $"{start} to {goal}: {bad}");
                        prev = bot.Pos;
                    }
                    Assert.True(Vec2.Distance(bot.Pos, m.Map.Unblock(goal)) <= 0.45f, $"{start} to {goal}: stuck at {bot.Pos}");
                }
        }

        /// <summary>Whole matches, many seeds: every teammate and the Matron, every tick.</summary>
        [Theory]
        [InlineData(0, 4)]
        [InlineData(1, 3)]
        public void NobodyCutsThroughTheRailInAWholeMatch(int humans, int bots)
        {
            int stairUses = 0, officeVisits = 0;
            for (ulong seed = 1; seed <= 16; seed++)
            {
                var m = new Match(TestContent.Get(), new MatchOptions { Seed = seed, Humans = humans, Bots = bots, MapId = "map.saltmarsh_slice" });
                var me = m.Players.FirstOrDefault(p => !p.IsBot);
                if (me != null) me.Invulnerable = true;
                var last = m.Players.ToDictionary(p => p.Id, p => p.Pos);
                var her = m.Entity.Pos;
                // the person walks the ward, up the stair (a step at a time, like the phone's feed), into the office and back
                var route = me != null ? HumanRoute(m) : null;
                int r = 0;
                for (int t = 0; t < SimTime.Seconds(240); t++)
                {
                    if (me != null)
                    {
                        var at = route![r % route.Count];
                        var step = Vec2.Distance(me.Pos, at) < 0.1f || at.Floor != me.Pos.Floor ? at : me.Pos + (at - me.Pos).Normalized() * 0.07f;
                        if (Vec2.Distance(step, at) < 0.08f) { step = at; r++; }
                        m.SetInput(me.Id, new PlayerInput { Pos = step, Facing = me.Facing });
                    }
                    m.Step();
                    foreach (var p in m.Players)
                    {
                        if (!p.IsBot) { last[p.Id] = p.Pos; continue; }
                        if (p.HiddenIn != null || !p.Active) { last[p.Id] = p.Pos; continue; }
                        var a = last[p.Id];
                        var bad = BadStep(m, a, p.Pos, false);
                        Assert.True(bad == null, $"seed {seed} tick {m.Tick} {p.Id}: {bad}");
                        if (a.Floor != p.Pos.Floor) stairUses++;
                        if (p.Pos.Floor == 1 && m.RoomOf(p.Pos).Id == "room.matron_office" && m.RoomOf(a).Id != "room.matron_office") officeVisits++;
                        last[p.Id] = p.Pos;
                    }
                    var e = m.Entity.Pos;
                    var bade = BadStep(m, her, e, true);
                    Assert.True(bade == null, $"seed {seed} tick {m.Tick} the Matron: {bade}");
                    her = e;
                    if (m.Outcome != MatchOutcome.Running) break;
                }
            }
            Assert.True(stairUses > 0, "nobody used the stair: the test proves nothing");
            Assert.True(officeVisits > 0, "nobody went into the office: the test proves nothing");
        }

        /// <summary>A person's walk: lower ward, the stair's foot, up the flight to its head, the upper ward, the office,
        /// and back down. The floor changes at the stair head, as the phone reports it.</summary>
        private static List<Vec2> HumanRoute(Match m)
        {
            return new List<Vec2>
            {
                new Vec2(34f, 2f, 0), new Vec2(39.5f, 1.5f, 0), new Vec2(40.5f, 1.5f, 0), new Vec2(40.9f, 2.4f, 0), new Vec2(40.9f, 9f, 0),
                new Vec2(40f, 9f, 0), new Vec2(40f, 9f, 1), new Vec2(39.4f, 9f, 1), new Vec2(39.4f, 1.2f, 1), new Vec2(40.6f, 1.2f, 1),
                new Vec2(44f, 4f, 1), new Vec2(40.6f, 1.2f, 1), new Vec2(39.4f, 1.2f, 1), new Vec2(39.4f, 9f, 1), new Vec2(40f, 9f, 1),
                new Vec2(40f, 9f, 0), new Vec2(40.9f, 9f, 0), new Vec2(40.9f, 2.4f, 0), new Vec2(40.5f, 1.5f, 0), new Vec2(39.5f, 1.5f, 0),
            };
        }
    }
}
