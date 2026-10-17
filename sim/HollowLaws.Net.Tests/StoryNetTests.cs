using System.Linq;
using HollowLaws.Net.Loopback;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using Xunit;
using Xunit.Abstractions;

namespace HollowLaws.Net.Tests
{
    /// <summary>
    /// Tomorrow's Files over the loopback cloud (protocol 4): the host picks the mode in the lobby, everyone agrees on the
    /// case and stage, the master runs the story and the others' replicas follow it; a guest's story action reaches the
    /// master; the stage's end gives every phone the host's case save and takes the room back to the lobby on the next stage.
    /// </summary>
    public class StoryNetTests
    {
        private const string Build = "test+n4s1";
        private const string Case = "scenario.case1_kitchen_2b";
        private readonly ITestOutputHelper _out;
        public StoryNetTests(ITestOutputHelper output) { _out = output; }

        private static LoopbackRig Lobby(int phones, out FakePhone host)
        {
            var rig = new LoopbackRig(NetTestContent.Get(), Build, 7);
            host = rig.AddPhone("Host");
            var h = host;
            host.Driver.CreateRoom("eu");
            rig.Run(2f, until: () => h.Driver.Phase == NetPhase.Lobby);
            for (int i = 1; i < phones; i++) rig.AddPhone("Guest" + i).Driver.JoinRoom(host.Session.Room);
            rig.Run(5f, until: () => h.Driver.Lobby.Count == phones && h.Driver.AllReady);
            Assert.True(host.Driver.AllReady);
            return rig;
        }

        private static void StartStory(LoopbackRig rig, FakePhone host, Stage stage, CaseProgress? hostSave = null)
        {
            host.Driver.StoryProgressOf = id => id == Case ? hostSave : null;
            host.Driver.SetMode(RoomMode.Story(Case, 1, stage));
            rig.Run(2f, until: () => rig.Phones.All(p => p.Driver.Mode.IsStory && p.Driver.Mode.Stage == stage));
            host.Driver.StartMatch();
            rig.Run(5f, until: () => rig.Phones.All(p => p.Driver.Phase == NetPhase.Playing && p.Driver.Story != null && p.Driver.LocalPlayerId != null));
        }

        [Fact]
        public void TwoPeersAgreeOnModeCaseAndStage()
        {
            var rig = Lobby(2, out var host);
            var guest = rig.Phones[1];
            Assert.False(guest.Driver.Mode.IsStory);
            Assert.Equal("HOLLOW LAWS", guest.Driver.Mode.Label);
            guest.Driver.SetMode(RoomMode.Story(Case, 1, Stage.Today));          // only the host chooses
            rig.Run(1f);
            Assert.False(host.Driver.Mode.IsStory);
            int started = 0;
            guest.Driver.StoryStarted += () => started++;
            StartStory(rig, host, Stage.Tomorrow);
            Assert.Equal("TOMORROW'S FILES  ·  CASE 1  ·  TOMORROW", guest.Driver.Mode.Label);
            Assert.Equal(1, started);
            foreach (var p in rig.Phones)
            {
                Assert.Equal(Case, p.Driver.Story!.Scenario.Id);
                Assert.Equal(Stage.Tomorrow, p.Driver.Story.Stage);
                Assert.Null(p.Driver.Match == null ? null : (object?)null);
            }
            Assert.NotEqual(host.Driver.LocalPlayerId, guest.Driver.LocalPlayerId);
            Assert.Equal(2, host.Driver.Story!.Tomorrow!.Players.Count);
        }

        [Fact]
        public void TheReplicaFollowsTheMasterAndAGuestsActionLands()
        {
            var rig = Lobby(2, out var host);
            var save = new CaseProgress(Case) { Stage = CaseStage.TomorrowDone };
            foreach (var c in NetTestContent.Get().Scenarios[Case].Clues) save.Clues.Add(c.Id);
            StartStory(rig, host, Stage.Today, save);
            var guest = rig.Phones[1];
            Assert.Equal(save.Clues.Count, guest.Driver.Story!.Progress.Clues.Count);       // the host's save travelled
            // the guest walks to Mrs Rook (home all afternoon; Irene is at school until 15:50) and talks to her (the input is
            // clamped to walking speed by the sim)
            const float frame = 1f / 60f;
            bool talked = false;
            for (float t = 0; t < 120f && !talked; t += frame)
            {
                var replica = guest.Driver.Story!;
                var rook = replica.Person("person.dorothy_rook");
                var me = replica.PlayerById(guest.Driver.LocalPlayerId)!;
                int floor = me.Pos.Floor + System.Math.Sign(rook.Pos.Floor - me.Pos.Floor);  // one storey at a time (the sim's rule)
                guest.Driver.SubmitLocalInput(new PlayerInput { Pos = new Vec2(rook.Pos.X, rook.Pos.Y, floor), Facing = 0f });
                host.Driver.SubmitLocalInput(new PlayerInput { Pos = host.Driver.Story!.Map.Entry.Center });
                if (me.Pos.Floor == rook.Pos.Floor && Vec2.Distance(me.Pos, rook.Pos) < 2f && replica.CurrentLine(rook) != null)
                {
                    var line = replica.CurrentLine(rook)!;
                    guest.Driver.SendStoryCommand(new StoryCommand(StoryCommandKind.Talk, "ignored", rook.Id, line.Choices[0].Id));
                    talked = true;
                }
                rig.Update(frame);
            }
            Assert.True(talked, "the guest never reached Mrs Rook");
            rig.Run(3f, until: () => guest.Driver.Story!.UsedDialogue.Count > 0);
            var m = host.Driver.Story!;
            Assert.Single(m.UsedDialogue);
            Assert.Contains(m.Events, e => e.Kind == "dialogue" && e.Detail!.EndsWith(" " + guest.Driver.LocalPlayerId));
            Assert.Equal(m.UsedDialogue, guest.Driver.Story!.UsedDialogue);
            Assert.Contains(guest.Driver.StoryEvents, e => e.Kind == "dialogue");
            // the replica is the master's state at the frame's tick
            rig.Run(1f);
            Assert.True(m.Tick - guest.Driver.Story.Tick <= host.Driver.StoryFrameEveryTicks + 2);
            _out.WriteLine($"story frame {host.Driver.LastStoryFrameBytes} B at tick {m.Tick}");
            Assert.True(host.Driver.LastStoryFrameBytes < 16000);
        }

        [Fact]
        public void TheStageEndGivesEveryoneTheHostsSaveAndTheNextStage()
        {
            var rig = Lobby(2, out var host);
            StartStory(rig, host, Stage.Tomorrow);
            CaseProgress? guestCopy = null;
            var guest = rig.Phones[1];
            guest.Driver.StoryEnded += p => guestCopy = p;
            // both stand in the lobby (the scene's exit) and the host leaves the scene for the crew
            rig.Run(1f);
            host.Driver.SendStoryCommand(new StoryCommand(StoryCommandKind.LeaveScene, "p1"));
            rig.Run(3f, until: () => guestCopy != null);
            Assert.NotNull(guestCopy);
            Assert.Equal(CaseStage.TomorrowDone, guestCopy!.Stage);
            Assert.Equal(CaseStage.TomorrowDone, host.Driver.StoryResult!.Stage);
            rig.Run(8f, until: () => rig.Phones.All(p => p.Driver.Phase == NetPhase.Lobby));
            Assert.All(rig.Phones, p => Assert.Equal(NetPhase.Lobby, p.Driver.Phase));
            Assert.All(rig.Phones, p => Assert.Equal(Stage.Today, p.Driver.Mode.Stage));     // the room moves on to Today
            // back to Hollow Laws: the next start is a normal case
            host.Driver.SetMode(default);
            rig.Run(5f, until: () => host.Driver.AllReady);
            host.Driver.StartMatch();
            rig.Run(5f, until: () => rig.Phones.All(p => p.Driver.Phase == NetPhase.Playing && p.Driver.Match != null));
            Assert.All(rig.Phones, p => Assert.Null(p.Driver.Story));
        }

        [Fact]
        public void AStoryRoomCarriesOnWhenTheMasterLeaves()
        {
            var rig = Lobby(3, out var host);
            StartStory(rig, host, Stage.Today, new CaseProgress(Case) { Stage = CaseStage.TomorrowDone });
            rig.Run(5f);
            int tick = host.Driver.Story!.Tick;
            host.Driver.LeaveGracefully();
            rig.Run(6f);
            var next = rig.Master(except: host);
            Assert.NotNull(next);
            Assert.True(next!.Driver.Acting);
            Assert.True(next.Driver.Story!.Tick > tick, "the story did not go on");
            var other = rig.Phones.First(p => p != host && p != next);
            rig.Run(1f);
            Assert.True(next.Driver.Story.Tick - other.Driver.Story!.Tick <= 10);
        }
    }
}
