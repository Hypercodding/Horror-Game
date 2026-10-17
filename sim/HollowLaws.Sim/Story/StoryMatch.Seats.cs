using System;
using System.Collections.Generic;
using HollowLaws.Sim.Core;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// D-21 in the story (owner 2026-10-15: never an AI in a person's place; a player who drops out is marked inactive
    /// honestly), the same rules as Hollow Laws (Match.Commands.cs). In Tomorrow these pass to the scene's match. In
    /// Today and the Deadline:
    ///   away (the app went to the background, or the link dropped): the Warden is out of play at once. Nobody drives it,
    ///   no person sees, hears or catches it, it cannot talk or act, a conversation it held ends, and what it carried
    ///   drops where it stood (<see cref="Dropped"/>: a teammate can pick it up, or the person hunting for it takes it
    ///   back). The seat is held <see cref="AwayHoldSeconds"/>.
    ///   back within the hold: in play again where it left, empty-handed, unseen for <see cref="ReturnGraceSeconds"/>.
    ///   left (LEAVE, quit, or the hold ran out): gone for good. Never replaced, never back.
    /// Bots (AI Wardens chosen at the start) never go away. Nothing here is random.
    /// </summary>
    public sealed partial class StoryMatch
    {
        public const int AwayHoldSeconds = Match.AwayHoldSeconds;
        public const float ReturnGraceSeconds = Match.ReturnGraceSeconds;
        /// <summary>How close a Warden must be to pick up a dropped story item.</summary>
        public const float PickUpRangeM = 1.5f;

        /// <summary>Story items lying where an away or departed Warden dropped them.</summary>
        public List<DroppedItem> Dropped { get; } = new List<DroppedItem>();

        /// <summary>The player's app went away or their link dropped (<paramref name="reason"/>: "away" or "disconnected").
        /// Event "away" (detail = reason); "dropped" for each item they carried.</summary>
        public bool Background(string playerId, string reason = "away")
        {
            if (Finished) return false;
            if (Tomorrow != null) return Tomorrow.Background(playerId, reason);
            var p = PlayerById(playerId);
            if (p == null || p.IsBot || p.Away || p.Left) return false;
            TakeOutOfPlay(p, "away");
            p.Away = true;
            p.AwayUntilTick = Tick + SimTime.Seconds(AwayHoldSeconds);
            Emit("away", p.Id, reason);
            return true;
        }

        /// <summary>Back within the hold: in play again where they left, hands empty, unseen for a moment.</summary>
        public bool Return(string playerId)
        {
            if (Finished) return false;
            if (Tomorrow != null) return Tomorrow.Return(playerId);
            var p = PlayerById(playerId);
            if (p == null || !p.Away) return false;
            p.Away = false;
            p.AwayUntilTick = -1;
            p.Sprinting = p.Crouching = false;
            p.VoiceLevel = 0f;
            if (Map.RoomAt(p.Pos) == null || Map.Blocked(p.Pos)) p.Pos = LandingSpot(p.Pos.Floor, p.Index);
            p.PrevPos = p.Pos;
            p.UnseenUntilTick = Math.Max(p.UnseenUntilTick, Tick + SimTime.Seconds(ReturnGraceSeconds));
            Emit("returned", p.Id);
            return true;
        }

        /// <summary>A person left for good (<paramref name="reason"/>: "left" or "hold_expired"). Event "left".</summary>
        public bool Leave(string playerId, string reason = "left")
        {
            if (Tomorrow != null) return !Finished && Tomorrow.Leave(playerId, reason);
            var p = PlayerById(playerId);
            if (p == null || p.IsBot || p.Left) return false;
            if (!p.Away) TakeOutOfPlay(p, "left");
            p.Away = false;
            p.AwayUntilTick = -1;
            p.Left = true;
            Emit("left", p.Id, reason);
            return true;
        }

        /// <summary>Out of play: carried items drop where they stood, their conversation ends, nobody perceives or chases
        /// them, their ask to wait is withdrawn.</summary>
        private void TakeOutOfPlay(StoryPlayer p, string why)
        {
            foreach (var item in p.Carrying)
            {
                Dropped.Add(new DroppedItem { Item = item, Pos = p.Pos, By = p.Id });
                Emit("dropped", p.Id, item + " " + RoomIdOf(p.Pos));
            }
            p.Carrying.Clear();
            for (int i = Engagements.Count - 1; i >= 0; i--) if (Engagements[i].PlayerId == p.Id) EndEngagement(i, why);
            p.WaitVote = -1;
            p.Sprinting = p.Crouching = false;
            p.VoiceLevel = 0f;
            foreach (var a in People)
            {
                a.Perceiving &= ~(1 << p.Index);
                if (a.HuntTarget == p.Id) a.HuntTarget = null;
            }
        }

        /// <summary>Holds run out: the person has left.</summary>
        private void UpdateAway()
        {
            foreach (var p in Players)
                if (p.Away && Tick >= p.AwayUntilTick) Leave(p.Id, "hold_expired");
        }

        /// <summary>Pick up a dropped story item within reach. Event "picked_up".</summary>
        public bool PickUp(string playerId, string item)
        {
            LastRefusal = null;
            if (!Living || Finished) return Refuse("not in Today or the Deadline");
            var p = PlayerById(playerId);
            if (p == null) return Refuse("no such player");
            if (!p.Active) return Refuse("you are away");
            for (int i = 0; i < Dropped.Count; i++)
            {
                var d = Dropped[i];
                if (d.Item != item || d.Pos.Floor != p.Pos.Floor || Vec2.Distance(d.Pos, p.Pos) > PickUpRangeM) continue;
                Dropped.RemoveAt(i);
                if (!p.Carrying.Contains(item)) p.Carrying.Add(item);
                Emit("picked_up", p.Id, item);
                return true;
            }
            return Refuse("nothing like that within reach");
        }

        /// <summary>The person whose hunt seeks this item takes it back off the floor: their recover flags apply.</summary>
        private void Recover(PersonAgent a, int droppedIndex, string how)
        {
            var h = a.Def.Hunt!;
            var d = Dropped[droppedIndex];
            Dropped.RemoveAt(droppedIndex);
            foreach (var f in h.OnRecoverSets) Flags.Add(f);
            foreach (var f in h.OnRecoverClears) Flags.Remove(f);
            a.HuntTarget = null;
            Emit("recovered", a.Id, d.Item + " " + how);
        }

        /// <summary>When the night ends, an item still on the floor is held by nobody: the person who wanted it back has it.</summary>
        private void RecoverLeftovers()
        {
            for (int i = Dropped.Count - 1; i >= 0; i--)
                foreach (var a in People)
                    if (a.Def.Hunt != null && a.Def.Hunt.SeekItem == Dropped[i].Item) { Recover(a, i, "end"); break; }
        }

        /// <summary>
        /// A neutral place to stand on a floor: the lobby (the map's entry) on its own floor, else the floor's stair landing
        /// (the stairs room, just inside the opening from the corridor), nudged per Warden so two never stack; the lobby
        /// if the floor has no stairs.
        /// </summary>
        public Vec2 LandingSpot(int floor, int index)
        {
            World.Room? stairs = null;
            if (floor != Map.Entry.Floor)
                foreach (var r in Map.Rooms) if (r.Floor == floor && r.Def.Kind == "stairs") { stairs = r; break; }
            Vec2 at;
            World.Room room;
            World.Door? link = null;
            if (stairs != null)
                foreach (var d in stairs.Doors)
                    if (!d.Stairs && !d.Backstage && d.Other(stairs).Def.Kind != "stairs") { link = d; break; }
            if (stairs != null && link != null)
            {
                var door = link.PointIn(stairs);
                var c = stairs.Center;
                var dir = (new Vec2(c.X, c.Y, floor) - new Vec2(door.X, door.Y, floor)).Normalized();
                at = new Vec2(door.X + dir.X * 0.9f, door.Y + dir.Y * 0.9f, floor);
                room = stairs;
            }
            else
            {
                room = Map.Entry;
                at = room.Center;
            }
            var p = new Vec2(at.X + (index % 3 - 1) * 0.6f, at.Y + (index / 3) * 0.6f, room.Floor);
            return Map.Unblock(room.Clamp(p));
        }
    }
}
