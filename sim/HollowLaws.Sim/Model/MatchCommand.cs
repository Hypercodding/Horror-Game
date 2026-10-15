namespace HollowLaws.Sim.Model
{
    /// <summary>What a player (or the network layer on their behalf) asks the match to do between ticks.</summary>
    public enum CommandKind : byte
    {
        None = 0,
        /// <summary>Read a clue: <see cref="MatchCommand.Index"/> = clue index.</summary>
        Inspect = 1,
        /// <summary>Hide: <see cref="MatchCommand.A"/> = hiding place id.</summary>
        Hide = 2,
        Unhide = 3,
        /// <summary>A counter: A = kind (salt, candles, bell, valve, salt_take), B = target id or null.</summary>
        UseCounter = 4,
        /// <summary>Mark a Law on the case board: A = law id.</summary>
        MarkLaw = 5,
        /// <summary>The player's app went to the background or dropped: an AI takes over and the slot is held 120 s.</summary>
        Background = 6,
        /// <summary>The player is back within the hold: they take their character back as it is now.</summary>
        Return = 7,
        /// <summary>A human joins a running match: they take this AI slot (A = preferred player id, or null for any).</summary>
        ClaimSlot = 8,
        /// <summary>The player left for good (LEAVE, or quit the app): AI fill takes the Warden over, else it leaves the world.</summary>
        Leave = 9,
    }

    /// <summary>
    /// A player action as plain data, so it can cross the network (the Unity layer's Action&lt;Match&gt; closures cannot).
    /// Applied by <see cref="Match.Apply"/> at a tick boundary, in arrival order, so the sim stays deterministic.
    /// The player id is set by whoever runs the match from the sender's slot, never trusted from the wire.
    /// </summary>
    public struct MatchCommand
    {
        public CommandKind Kind;
        public string PlayerId;
        public int Index;
        public string? A;
        public string? B;

        public MatchCommand(CommandKind kind, string playerId, string? a = null, string? b = null, int index = 0)
        {
            Kind = kind;
            PlayerId = playerId;
            A = a;
            B = b;
            Index = index;
        }

        public override string ToString() => $"{Kind} {PlayerId} {Index} {A} {B}";
    }
}
