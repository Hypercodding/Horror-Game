using System;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;

namespace HollowLaws.Sim
{
    /// <summary>
    /// Player commands as data, and the seat rules for people who drop out (owner decision 2026-10-15, superseding
    /// research/12 rule 6: "never an AI takes the place of a disconnected or left player; a left player must be marked
    /// inactive honestly"):
    ///   away (the app went to the background, or the connection dropped): the Warden is taken out of play at once.
    ///   Nobody drives it, she cannot see, hear or target it, it counts for nothing (the lair, a revive), and what it
    ///   carried drops where it stood so the team can go on. The seat is held <see cref="AwayHoldSeconds"/>.
    ///   back within the hold: the Warden returns to play where it left (or at the entry), with empty hands.
    ///   left (LEAVE, quit, or the hold ran out): the Warden is gone for good (<see cref="LifeState.Left"/>). Never replaced.
    /// AI Wardens exist only where the match started with them (empty seats at the start); a late human may take one.
    /// </summary>
    public sealed partial class Match
    {
        public const int AwayHoldSeconds = 120;
        /// <summary>Most Wardens a match can hold (humans and AI).</summary>
        public const int MaxPlayers = 5;
        /// <summary>A Warden back from being away cannot be hit for this long (their screen is still coming up).</summary>
        public const float ReturnGraceSeconds = 5f;

        /// <summary>Apply a command at a tick boundary. Returns true when the match accepted it.</summary>
        public bool Apply(in MatchCommand c)
        {
            switch (c.Kind)
            {
                case CommandKind.Inspect: return Inspect(c.PlayerId, c.Index);
                case CommandKind.Hide: return c.A != null && Hide(c.PlayerId, c.A);
                case CommandKind.Unhide: return Unhide(c.PlayerId);
                case CommandKind.UseCounter: return c.A != null && UseCounter(c.PlayerId, c.A, c.B);
                case CommandKind.MarkLaw: return c.A != null && PlayerById(c.PlayerId) != null && MarkLaw(c.A, c.PlayerId);
                case CommandKind.Background: return Background(c.PlayerId, c.A ?? "away");
                case CommandKind.Return: return Return(c.PlayerId);
                case CommandKind.ClaimSlot: return ClaimSlot(c.A) != null;
                case CommandKind.Leave: return Leave(c.PlayerId, "left");
            }
            return false;
        }

        /// <summary>
        /// The player's app went away or their connection dropped (<paramref name="reason"/>: "away" or "disconnected"):
        /// their Warden is out of play until they return or the hold runs out. Event "away", detail = reason.
        /// </summary>
        public bool Background(string playerId, string reason = "away")
        {
            var p = PlayerById(playerId);
            if (p == null || p.IsBot || p.Away || p.Life == LifeState.Escaped || p.Life == LifeState.Left || p.Life == LifeState.Echo) return false;
            TakeOutOfPlay(p);
            p.Away = true;
            p.AwayUntilTick = Tick + SimTime.Seconds(AwayHoldSeconds);
            Emit("away", p.Id, reason);
            return true;
        }

        /// <summary>The player is back within the hold: their Warden returns to play where it left, hands empty.</summary>
        public bool Return(string playerId)
        {
            var p = PlayerById(playerId);
            if (p == null || !p.Away) return false;
            p.Away = false;
            p.AwayUntilTick = -1;
            p.Sprinting = false;
            p.VoiceLevel = 0f;
            // where they stood if that is open floor in a room, else the entry
            var room = Map.RoomAt(p.Pos);
            if (room == null || Map.Blocked(p.Pos)) p.Pos = Jitter(Map.Entry.Center, p.Index);
            p.PrevPos = p.Pos;
            p.ProtectedUntilTick = Math.Max(p.ProtectedUntilTick, Tick + SimTime.Seconds(ReturnGraceSeconds));
            Emit("returned", p.Id);
            return true;
        }

        /// <summary>
        /// A human joins a running match: they take an AI seat (the preferred one if it is AI, else the first), or a new
        /// Warden steps in at the entry if there is room. Never a person's seat (away or left). Returns the player id,
        /// or null if there is no room.
        /// </summary>
        public string? ClaimSlot(string? preferredId)
        {
            Player? slot = null;
            var pref = PlayerById(preferredId);
            if (pref != null && pref.IsBot) slot = pref;
            if (slot == null)
                foreach (var p in Players)
                    if (p.IsBot) { slot = p; break; }
            if (slot == null)
            {
                if (Players.Count >= MaxPlayers || Options.ScenarioMode) return null;
                int i = Players.Count;
                slot = new Player("p" + (i + 1), i) { WakeUpsLeft = DirectorDef.SoloWakeUps };
                slot.Pos = slot.PrevPos = Jitter(Map.Entry.Center, i);
                Players.Add(slot);
            }
            slot.IsBot = false;
            slot.Away = false;
            slot.AwayUntilTick = -1;
            slot.Sprinting = false;
            slot.VoiceLevel = 0f;
            Emit("slot_claimed", slot.Id);
            return slot.Id;
        }

        /// <summary>
        /// A person left for good: they pressed LEAVE, quit, or their hold ran out (<paramref name="reason"/>: "left" or
        /// "hold_expired"). Their Warden leaves the world: what it carried drops where it stood, she forgets it, nobody can
        /// revive it, and nobody takes its place. Event "left", detail = reason.
        /// </summary>
        public bool Leave(string playerId, string reason)
        {
            var p = PlayerById(playerId);
            if (p == null || p.IsBot || p.Life == LifeState.Left) return false;
            TakeOutOfPlay(p);
            p.Away = false;
            p.AwayUntilTick = -1;
            p.Life = LifeState.Left;
            Emit("left", p.Id, reason);
            return true;
        }

        /// <summary>Out of play: items drop where they stood, out of hiding, no revive under way, she forgets them.</summary>
        private void TakeOutOfPlay(Player p)
        {
            foreach (var c in Components)
                if (c.CarriedBy == p.Id) { c.CarriedBy = null; c.RoomId = RoomOf(p.Pos).Id; }
            p.Inventory.Clear();
            p.SaltLeft = 0;
            if (p.HiddenIn != null) { Emit("unhid", p.Id, p.HiddenIn); p.HiddenIn = null; }   // views put the camera back
            p.ReviveProgressTicks = 0;
            p.Sprinting = false;
            p.Crouching = false;
            p.VoiceLevel = 0f;
            Brain.Forget(p.Id);
        }

        /// <summary>Holds run out: the person has left (their Warden is gone; nobody takes it over).</summary>
        private void UpdateAway()
        {
            foreach (var p in Players)
            {
                if (!p.Away || Tick < p.AwayUntilTick) continue;
                Leave(p.Id, "hold_expired");
            }
        }
    }
}
