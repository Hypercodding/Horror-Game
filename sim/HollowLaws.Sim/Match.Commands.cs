using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;

namespace HollowLaws.Sim
{
    /// <summary>
    /// Player commands as data, and the away/takeover rules (research/12 §4 rule 6): when a human's app goes to the
    /// background an AI drives their character and the slot is held for <see cref="AwayHoldSeconds"/>; back within the
    /// hold, they take it over again with everything they carry; after it, the slot is freed (the AI keeps it and a
    /// late human may claim it). The stand-in is an ordinary teammate bot: it gets no knowledge the player did not have,
    /// assists slowly like any teammate, and the entity treats it exactly like a person.
    /// </summary>
    public sealed partial class Match
    {
        public const int AwayHoldSeconds = 120;
        /// <summary>Most Wardens a match can hold (humans and AI).</summary>
        public const int MaxPlayers = 5;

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
                case CommandKind.Background: return Background(c.PlayerId);
                case CommandKind.Return: return Return(c.PlayerId);
                case CommandKind.ClaimSlot: return ClaimSlot(c.A) != null;
            }
            return false;
        }

        /// <summary>The player's app went away: an AI takes the character and the slot is held.</summary>
        public bool Background(string playerId)
        {
            var p = PlayerById(playerId);
            if (p == null || p.IsBot || p.Away || p.Life == LifeState.Escaped) return false;
            p.Away = true;
            p.AwayUntilTick = Tick + SimTime.Seconds(AwayHoldSeconds);
            p.VoiceLevel = 0f;
            Emit("away", p.Id, "AI holds the slot");
            return true;
        }

        /// <summary>The player is back within the hold: they take the character over again, inventory and all.</summary>
        public bool Return(string playerId)
        {
            var p = PlayerById(playerId);
            if (p == null || !p.Away) return false;
            p.Away = false;
            p.AwayUntilTick = -1;
            p.Sprinting = false;
            p.VoiceLevel = 0f;
            Emit("returned", p.Id);
            return true;
        }

        /// <summary>
        /// A human joins a running match: they take an AI slot (the preferred one if it is AI, else the first), or a new
        /// Warden steps in at the entry if there is room. Returns the player id, or null if the match is full of people.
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

        /// <summary>Holds run out: the AI keeps the character and the slot is free for anyone.</summary>
        private void UpdateAway()
        {
            foreach (var p in Players)
            {
                if (!p.Away || Tick < p.AwayUntilTick) continue;
                p.Away = false;
                p.AwayUntilTick = -1;
                p.IsBot = true;
                Emit("slot_freed", p.Id, "hold expired; the AI keeps the character");
            }
        }
    }
}
