using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>Owner 2026-10-14: she must be hard to shake once she sees you, there must be places to hide, a hit should
    /// stop you for a moment, and being taken alone should not end the case at once (Granny-style wake-ups).</summary>
    public class HideAndWakeTests
    {
        private static Match Solo(ulong seed = 5) =>
            new Match(TestContent.Get(), new MatchOptions { Seed = seed, Humans = 1, Bots = 0, MapId = "map.saltmarsh_slice" });

        private static (string id, Vec2 at) FirstHide(Match m)
        {
            foreach (var r in m.Map.Rooms)
                foreach (var h in r.Def.Hides) return (h.Id, new Vec2(h.Pos[0], h.Pos[1], r.Floor));
            throw new System.Exception("no hides");
        }

        [Fact]
        public void HidingNeedsTheSpotAndHidesYourBody()
        {
            var m = Solo();
            var p = m.Players[0];
            var (id, at) = FirstHide(m);
            Assert.False(m.Hide(p.Id, id));                               // too far away
            p.Pos = new Vec2(at.X + 1f, at.Y, at.Floor);
            Assert.True(m.Hide(p.Id, id));
            Assert.Equal(id, p.HiddenIn);
            Assert.Equal(0f, m.Brain.SightRate(p));                       // hidden: she cannot see you
            m.SetInput(p.Id, new PlayerInput { Pos = new Vec2(at.X + 3f, at.Y, at.Floor) });
            m.Step();
            Assert.Equal(at.X, p.Pos.X, 3);                              // input does not move a hidden body
            Assert.True(m.Unhide(p.Id));
            Assert.Null(p.HiddenIn);
        }

        [Fact]
        public void IfSheSawYouHideSheOpensThatPlace()
        {
            var m = Solo();
            var p = m.Players[0];
            var (id, at) = FirstHide(m);
            p.Pos = at;
            m.Entity.Pos = new Vec2(at.X + 1.2f, at.Y, at.Floor);
            m.Entity.State = EntityState.Chase;
            m.Entity.TargetId = p.Id;
            var mem = m.Entity.MemoryOf(p.Id);
            mem.SeenNow = true; mem.LastSeenTick = m.Tick; mem.LastSeenPos = at;
            Assert.True(m.Hide(p.Id, id));
            Assert.Contains(id, m.Entity.SawHide);
            for (int i = 0; i < SimTime.Seconds(3) && p.HiddenIn != null; i++) m.Step();
            Assert.Null(p.HiddenIn);
            Assert.Contains(m.Events, e => e.Kind == "hide_checked" && e.Detail == id);
        }

        [Fact]
        public void ASurvivableHitStaggersYou()
        {
            var m = Solo();
            var p = m.Players[0];
            var start = p.Pos;
            m.HitPlayer(p, "injure", 1.2f);
            Assert.Equal(LifeState.Injured, p.Life);
            for (int i = 0; i < SimTime.Seconds(1); i++)
            {
                m.SetInput(p.Id, new PlayerInput { Pos = new Vec2(p.Pos.X + 0.2f, p.Pos.Y, p.Pos.Floor) });
                m.Step();
            }
            Assert.Equal(start.X, p.Pos.X, 3);                           // could not move while staggered
        }

        [Fact]
        public void AloneYouWakeAtTheEntryTwiceThenItIsOver()
        {
            var m = Solo();
            var p = m.Players[0];
            Assert.Equal(2, p.WakeUpsLeft);
            for (int round = 0; round < 2; round++)
            {
                p.Pos = new Vec2(30, 5, 0);
                m.HitPlayer(p, "down");
                Assert.Equal(LifeState.Downed, p.Life);
                for (int i = 0; i < SimTime.Seconds(7); i++) m.Step();
                Assert.Equal(LifeState.Injured, p.Life);
                Assert.Equal(m.Map.Entry.Id, m.RoomOf(p.Pos).Id);
            }
            Assert.Equal(2, m.Events.Count(e => e.Kind == "woke_up"));
            m.HitPlayer(p, "down");
            for (int i = 0; i < SimTime.Seconds(7); i++) m.Step();
            Assert.Equal(LifeState.Downed, p.Life);                      // the third time she keeps you
        }

        [Fact]
        public void ClimbingTheStairPutsYouOnTheFirstFloor()
        {
            // owner 2026-10-14: upstairs, READ and HIDE did nothing; the floor change was refused as a 4 m "step"
            var m = Solo();
            var p = m.Players[0];
            p.Pos = p.PrevPos = new Vec2(40.9f, 8.5f, 0);
            m.SetInput(p.Id, new PlayerInput { Pos = new Vec2(40.9f, 8.6f, 1) });
            m.Step();
            Assert.Equal(1, p.Pos.Floor);
            Assert.Equal(40.9f, p.Pos.X, 3);                              // not shoved sideways
            Assert.Equal(1, m.RoomOf(p.Pos).Floor);
            m.SetInput(p.Id, new PlayerInput { Pos = new Vec2(40.9f, 8.6f, 3) });   // no jumping two storeys
            m.Step();
            Assert.Equal(1, p.Pos.Floor);
        }

        [Fact]
        public void UpstairsYouCanHide()
        {
            var m = Solo();
            var p = m.Players[0];
            foreach (var r in m.Map.Rooms)
                foreach (var h in r.Def.Hides)
                {
                    if (r.Floor != 1) continue;
                    p.Pos = p.PrevPos = new Vec2(h.Pos[0] + 1f, h.Pos[1], 0);   // arrives by the stair, from floor 0
                    m.SetInput(p.Id, new PlayerInput { Pos = new Vec2(h.Pos[0] + 1f, h.Pos[1], 1) });
                    m.Step();
                    Assert.True(m.Hide(p.Id, h.Id));
                    return;
                }
            Assert.Fail("no hiding place on floor 1");
        }

        [Fact]
        public void WalkingUpToHerWhileSheSleepsWakesHer()
        {
            var m = Solo();
            var p = m.Players[0];
            m.Step();
            Assert.Equal(EntityState.Dormant, m.Entity.State);
            var e = m.Entity.Pos;
            p.Pos = p.PrevPos = new Vec2(e.X + 1.2f, e.Y, e.Floor);
            m.SetInput(p.Id, new PlayerInput { Pos = p.Pos });
            m.Step();
            Assert.NotEqual(EntityState.Dormant, m.Entity.State);
            Assert.Contains(m.Events, x => x.Kind == "woken");
        }

        [Fact]
        public void WithATeammateSheLeavesTheBodyAndTheyPullYouUp()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 5, Humans = 1, Bots = 1, MapId = "map.saltmarsh_slice" });
            var me = m.Players.First(p => !p.IsBot);
            var mate = m.Players.First(p => p.IsBot);
            while (m.Entity.State == EntityState.Dormant) m.Step();
            var room = m.Map.Room("room.ward_lower");
            me.Pos = me.PrevPos = room.Center;
            mate.Pos = mate.PrevPos = new Vec2(room.Center.X + 6f, room.Center.Y, room.Floor);
            m.Entity.Pos = new Vec2(room.Center.X - 1f, room.Center.Y, room.Floor);
            m.HitPlayer(me, "down");
            Assert.Equal(LifeState.Downed, me.Life);
            for (int i = 0; i < SimTime.Seconds(28) && me.Life == LifeState.Downed; i++)
            {
                m.SetInput(me.Id, new PlayerInput { Pos = me.Pos, Facing = me.Facing });
                m.Step();
            }
            Assert.Equal(LifeState.Injured, me.Life);                        // revived before bleeding out
            Assert.Contains(m.Events, e => e.Kind == "revived" && e.Actor == me.Id);
        }

        [Fact]
        public void TheNearestTeammateComesFromAnotherRoom()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 5, Humans = 1, Bots = 2, MapId = "map.saltmarsh_slice" });
            var me = m.Players.First(p => !p.IsBot);
            while (m.Entity.State == EntityState.Dormant) m.Step();
            me.Pos = me.PrevPos = m.Map.Room("room.ward_lower").Center;
            foreach (var b in m.Players.Where(p => p.IsBot)) b.Pos = b.PrevPos = m.Map.Room("room.ambulance_bay").Center;   // far off, other rooms
            m.Entity.Pos = new Vec2(me.Pos.X - 1f, me.Pos.Y, me.Pos.Floor);
            m.HitPlayer(me, "down");
            for (int i = 0; i < SimTime.Seconds(29) && me.Life == LifeState.Downed; i++)
            {
                m.SetInput(me.Id, new PlayerInput { Pos = me.Pos, Facing = me.Facing });
                m.Step();
            }
            Assert.Equal(LifeState.Injured, me.Life);
        }

        [Fact]
        public void TeammatesNeverMarkTheBoardForAPlayerAndSearchSlowly()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 9, Humans = 1, Bots = 3, MapId = "map.saltmarsh_slice" });
            var me = m.Players.First(p => !p.IsBot);
            me.Invulnerable = true;
            for (int i = 0; i < SimTime.Seconds(180); i++) { m.SetInput(me.Id, new PlayerInput { Pos = me.Pos }); m.Step(); }
            Assert.Empty(m.MarkedLaws);
            int found = m.Clues.Count(c => c.Found);
            Assert.True(found <= 4, $"teammates found {found} clues in 3 minutes");     // at most one each per 2 minutes (+ first)
        }
    }
}
