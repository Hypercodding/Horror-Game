using System.Linq;
using HollowLaws.Net.Loopback;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using Xunit;

namespace HollowLaws.Net.Tests
{
    /// <summary>
    /// D-21 seats in a story stage over the loopback cloud (docs/tomorrow/sim.md "For Unity and the net layer"): the
    /// master calls Story.Background/Return/Leave where Hollow Laws calls the match's (a seat gone quiet, a dropped link, a
    /// Bye, a rejoin); a guest may ask to pick an item up and to wait, and the wait runs when every Warden in play asks.
    /// </summary>
    public class StorySeatNetTests
    {
        private const string Build = "test+n4s1";
        private const string Case = "scenario.case1_kitchen_2b";

        private static LoopbackRig Today(int phones, out FakePhone host)
        {
            var rig = new LoopbackRig(NetTestContent.Get(), Build, 11);
            host = rig.AddPhone("Host");
            var h = host;
            host.Driver.CreateRoom("eu");
            rig.Run(2f, until: () => h.Driver.Phase == NetPhase.Lobby);
            for (int i = 1; i < phones; i++) rig.AddPhone("Guest" + i).Driver.JoinRoom(host.Session.Room);
            rig.Run(5f, until: () => h.Driver.Lobby.Count == phones && h.Driver.AllReady);
            Assert.True(host.Driver.AllReady);
            host.Driver.StoryProgressOf = id => id == Case ? new CaseProgress(Case) { Stage = CaseStage.TomorrowDone } : null;
            host.Driver.SetMode(RoomMode.Story(Case, 1, Stage.Today));
            rig.Run(2f, until: () => rig.Phones.All(p => p.Driver.Mode.IsStory));
            host.Driver.StartMatch();
            rig.Run(5f, until: () => rig.Phones.All(p => p.Driver.Phase == NetPhase.Playing && p.Driver.Story != null && p.Driver.LocalPlayerId != null));
            Assert.All(rig.Phones, p => Assert.NotNull(p.Driver.LocalPlayerId));
            return rig;
        }

        /// <summary>Every live phone sends its Warden standing where its replica has it (a person holding still).</summary>
        private static void Play(LoopbackRig rig, float seconds, System.Func<bool>? until = null)
        {
            const float frame = 1f / 60f;
            for (float t = 0; t < seconds; t += frame)
            {
                foreach (var p in rig.Phones)
                {
                    if (p.Frozen || p.Session.IsDead || p.Driver.Story == null || p.Driver.LocalPlayerId == null) continue;
                    var me = p.Driver.Story.PlayerById(p.Driver.LocalPlayerId);
                    if (me != null) p.Driver.SubmitLocalInput(new PlayerInput { Pos = me.Pos, Facing = me.Facing });
                }
                rig.Update(frame);
                if (until != null && until()) return;
            }
        }

        [Fact]
        public void GuestsMayAskToPickUpAndToWait()
        {
            Assert.True(NetMatchDriver.ClientMayIssue(StoryCommandKind.PickUp));
            Assert.True(NetMatchDriver.ClientMayIssue(StoryCommandKind.Wait));
            Assert.False(NetMatchDriver.ClientMayIssue(StoryCommandKind.None));
        }

        [Fact]
        public void AStoryGuestGoneQuietIsAwayAndReturnsWhenItsInputsDo()
        {
            var rig = Today(2, out var host);
            Play(rig, 3f);
            var guest = rig.Phones[1];
            string id = guest.Driver.LocalPlayerId!;
            var m = host.Driver.Story!;
            Assert.True(m.PlayerById(id)!.Active);
            guest.Frozen = true;                                   // the app paused: nothing sent
            Play(rig, 5f, until: () => m.PlayerById(id)!.Away);
            Assert.True(m.PlayerById(id)!.Away);
            Assert.Contains(m.Events, e => e.Kind == "away" && e.Actor == id && e.Detail == "away");
            Assert.NotNull(m.WhyNotWait(host.Driver.LocalPlayerId!));          // nobody waits while a Warden is away
            guest.Frozen = false;
            Play(rig, 3f, until: () => !m.PlayerById(id)!.Away);
            Assert.False(m.PlayerById(id)!.Away);
            Assert.Contains(m.Events, e => e.Kind == "returned" && e.Actor == id);
            Play(rig, 1f);
            Assert.Contains(guest.Driver.StoryEvents, e => e.Kind == "returned" && e.Actor == id);
        }

        [Fact]
        public void ADroppedStoryLinkIsAwayDisconnected()
        {
            var rig = Today(3, out var host);
            Play(rig, 3f);
            var lost = rig.Phones[2];
            string id = lost.Driver.LocalPlayerId!;
            rig.Cloud.Kill(lost.Session);
            var m = host.Driver.Story!;
            Play(rig, 15f, until: () => m.Events.Exists(e => e.Kind == "away" && e.Actor == id && e.Detail == "disconnected"));
            Assert.True(m.PlayerById(id)!.Away);
            Assert.Contains(m.Events, e => e.Kind == "away" && e.Actor == id && e.Detail == "disconnected");
        }

        [Fact]
        public void AStoryGuestWhoLeavesIsGoneAndCannotComeBack()
        {
            var rig = Today(3, out var host);
            Play(rig, 3f);
            var leaver = rig.Phones[1];
            string id = leaver.Driver.LocalPlayerId!;
            leaver.Driver.LeaveGracefully();
            var m = host.Driver.Story!;
            Play(rig, 3f, until: () => m.PlayerById(id)!.Left);
            Assert.True(m.PlayerById(id)!.Left);
            Assert.Single(m.Events, e => e.Kind == "left" && e.Actor == id && e.Detail == "left");
            Assert.DoesNotContain(m.Events, e => e.Kind == "away" && e.Actor == id);
            Play(rig, 2f);
            var again = rig.AddPhone(name: leaver.Session.Name, token: leaver.Driver.Settings.Who.PlayerToken);
            again.Driver.JoinRoom(host.Session.Room);
            Play(rig, 5f, until: () => again.Driver.Phase == NetPhase.Failed);
            Assert.Equal(NetPhase.Failed, again.Driver.Phase);
            Assert.Equal(JoinFailure.LeftThisCase, again.Driver.LastJoin.Failure);
        }

        [Fact]
        public void AWaitRunsWhenEveryWardenOnlineAsks()
        {
            var rig = Today(2, out var host);
            Play(rig, 2f);
            var guest = rig.Phones[1];
            var m = host.Driver.Story!;
            int before = m.Minute;
            Assert.Null(guest.Driver.Story!.WhyNotWait(guest.Driver.LocalPlayerId!));
            guest.Driver.SendStoryCommand(new StoryCommand(StoryCommandKind.Wait, "ignored", "+15"));
            Play(rig, 2f, until: () => m.WaitAsks == 1);
            Assert.Equal(1, m.WaitAsks);
            Assert.Equal(2, m.WaitAsksNeeded);
            Play(rig, 1f);
            Assert.Equal(1, guest.Driver.Story!.WaitAsks);                     // the replica shows "1/2 want to wait"
            host.Driver.SendStoryCommand(new StoryCommand(StoryCommandKind.Wait, "p1", "+15"));
            Play(rig, 2f, until: () => m.Events.Exists(e => e.Kind == "wait_end"));
            Assert.Contains(m.Events, e => e.Kind == "wait_start");
            Assert.Contains(m.Events, e => e.Kind == "wait_end");
            Assert.True(m.Minute > before + 1, $"the clock ran on: {before} -> {m.Minute}");
            Play(rig, 1f);
            Assert.Contains(guest.Driver.StoryEvents, e => e.Kind == "wait_end");
        }
    }
}
