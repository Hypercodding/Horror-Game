using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;
using Xunit;

namespace HollowLaws.Sim.Tests
{
    /// <summary>The seam Unity uses: humans drive players by input; content can come from bundled texts.</summary>
    public class HumanInputTests
    {
        private static Match HumanMatch(ulong seed = 1) =>
            new Match(TestContent.Get(), new MatchOptions { Seed = seed, Humans = 1, Bots = 3 });

        [Fact]
        public void HumansComeFirstAndBotsLeaveThemAlone()
        {
            var m = HumanMatch();
            Assert.False(m.Players[0].IsBot);
            Assert.All(m.Players.Skip(1), p => Assert.True(p.IsBot));
            var start = m.Players[0].Pos;
            m.Run(SimTime.Seconds(5));
            Assert.Equal(start, m.Players[0].Pos); // no input, no movement: bots never steer a human
        }

        [Fact]
        public void InputMovesTheHumanAndCountsAsMovement()
        {
            var m = HumanMatch();
            var p = m.Players[0];
            var start = p.Pos;
            for (int i = 0; i < 20; i++)
            {
                m.SetInput(p.Id, new PlayerInput { Pos = new Vec2(p.Pos.X + 0.1f, p.Pos.Y, p.Pos.Floor), Facing = 0f });
                m.Step();
            }
            Assert.InRange(p.Pos.X - start.X, 1.9f, 2.1f);
            m.SetInput(p.Id, new PlayerInput { Pos = new Vec2(p.Pos.X + 0.1f, p.Pos.Y, p.Pos.Floor) });
            m.Step();
            Assert.True(p.Moved);
        }

        [Fact]
        public void TeleportsAreClampedToHumanSpeed()
        {
            var m = HumanMatch();
            var p = m.Players[0];
            var start = p.Pos;
            m.SetInput(p.Id, new PlayerInput { Pos = new Vec2(start.X + 50f, start.Y, start.Floor) });
            m.Step();
            Assert.InRange(Vec2.Distance(start, p.Pos), 0f, Match.MaxHumanSpeed * SimTime.Dt + 1e-3f);
        }

        [Fact]
        public void VoiceIsALevelOnlyAndClamped()
        {
            var m = HumanMatch();
            var p = m.Players[0];
            m.SetInput(p.Id, new PlayerInput { Pos = p.Pos, VoiceLevel = 7f });
            m.Step();
            Assert.Equal(1f, p.VoiceLevel);
        }

        [Fact]
        public void ContentFromTextsMatchesContentFromDisk()
        {
            var dir = ContentLoader.FindDataDir();
            var texts = ContentLoader.Folders
                .Where(f => Directory.Exists(Path.Combine(dir, f)))
                .SelectMany(f => Directory.GetFiles(Path.Combine(dir, f), "*.yaml")
                    .Select(file => new KeyValuePair<string, string>(f + "/" + Path.GetFileName(file), File.ReadAllText(file))))
                .Reverse(); // order must not matter
            var a = ContentLoader.Load();
            var b = ContentLoader.LoadFromTexts(texts);
            Assert.Equal(a.Laws.Keys.OrderBy(k => k), b.Laws.Keys.OrderBy(k => k));
            Assert.Equal(a.Maps.Keys, b.Maps.Keys);
            string Log(Content c)
            {
                var m = new Match(c, new MatchOptions { Seed = 9 });
                m.Run(SimTime.Seconds(200));
                return string.Join("\n", m.Events);
            }
            Assert.Equal(Log(a), Log(b));
        }
    
        [Fact]
        public void HumansRunOutOfStaminaLikeBots()
        {
            var m = HumanMatch();
            var p = m.Players[0];
            int sprintTicks = 0;
            // 8 s of holding sprint: 6 s of stamina, then exhausted (no flicker) until it recovers to 1.5 s at t = 9 s
            for (int i = 0; i < SimTime.Seconds(8); i++)
            {
                m.SetInput(p.Id, new PlayerInput { Pos = new Vec2(p.Pos.X, p.Pos.Y, p.Pos.Floor), Sprinting = true });
                m.Step();
                if (p.Sprinting) sprintTicks++;
            }
            // 6 s of stamina at 1/s drain: sprinting stops after about 6 s
            Assert.InRange(sprintTicks, SimTime.Seconds(5.9f), SimTime.Seconds(6.1f));
        }

        [Fact]
        public void CrouchingIsQuieterAndHarderToSee()
        {
            var c = TestContent.Get().Controllers["controller.default"];
            Assert.True(c.Noise.Crouch < c.Noise.Walk && c.Noise.Walk < c.Noise.Sprint);
            Assert.True(c.Visibility.Crouch < c.Visibility.Walk);

            var m = HumanMatch();
            m.Run(SimTime.Seconds(50));
            var p = m.Players[0];
            p.Life = LifeState.Healthy;
            m.Entity.Pos = new Vec2(p.Pos.X + 3f, p.Pos.Y, p.Pos.Floor);
            m.Entity.Facing = Vec2.Heading(m.Entity.Pos, p.Pos);
            p.Crouching = false;
            float standing = m.Brain.SightRate(p);
            p.Crouching = true;
            float crouching = m.Brain.SightRate(p);
            Assert.True(standing > 0f);
            Assert.Equal(standing * c.Visibility.Crouch, crouching, 3);
        }

        [Fact]
        public void APlayerReadsAClueOnlyFromInsideItsRoom()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 3, Humans = 1, Bots = 0 });
            var p = m.Players[0];
            int i = m.Clues.FindIndex(c => !c.NeedsWitness && c.AvailableFromStart && !c.Clue.LoneOnly);
            Assert.True(i >= 0);
            var clue = m.Clues[i];
            var room = m.Map.Room(clue.RoomId);
            var elsewhere = m.Map.Rooms.First(r => r.Id != clue.RoomId);
            p.Pos = elsewhere.Center;
            Assert.False(m.Inspect(p.Id, i));                 // not from another room
            p.Pos = room.Center;
            Assert.True(m.Inspect(p.Id, i));
            Assert.True(clue.Found);
            Assert.Contains(m.Events, e => e.Kind == "clue_found" && e.Actor == p.Id);
            Assert.False(m.Inspect(p.Id, i));                 // once only
            int b = m.Clues.FindIndex(c => c.NeedsWitness);
            if (b >= 0)
            {
                p.Pos = m.Map.Room(m.Clues[b].RoomId).Center;
                Assert.False(m.Inspect(p.Id, b));             // behaviour clues are witnessed, never read
            }
        }

        [Fact]
        public void AHumanStandingInARoomDoesNotFindCluesByThemselves()
        {
            var m = new Match(TestContent.Get(), new MatchOptions { Seed = 3, Humans = 1, Bots = 0 });
            var p = m.Players[0];
            var clue = m.Clues.First(c => !c.NeedsWitness && c.AvailableFromStart && !c.Clue.LoneOnly);
            var room = m.Map.Room(clue.RoomId);
            for (int i = 0; i < SimTime.Seconds(20); i++)
            {
                m.SetInput(p.Id, new PlayerInput { Pos = room.Center });
                m.Step();
            }
            Assert.False(clue.Found);   // reading it is the only way (owner: notes appeared without knowing where from)
        }
    }
}
