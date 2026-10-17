namespace HollowLaws.Sim.Story
{
    /// <summary>What a player asks the story to do, between ticks (the story counterpart of Model.CommandKind).</summary>
    public enum StoryCommandKind : byte
    {
        None = 0,
        /// <summary>Tomorrow: read a story clue (A = clue id). In the clue's room, or within a metre of it.</summary>
        InspectClue = 1,
        /// <summary>Today/Deadline: say a dialogue choice to a person (A = person id, B = choice id).</summary>
        Talk = 2,
        /// <summary>Today/Deadline: make an intervention (A = intervention id).</summary>
        Intervene = 3,
        /// <summary>Stop holding a person in conversation (A = intervention id).</summary>
        Release = 4,
        /// <summary>Tomorrow: the crew leaves the scene (everyone present must be at the exit room).</summary>
        LeaveScene = 5,
        /// <summary>Tomorrow: a Warden's hands on the scene (A = wind_clock or safelight, B = the fixture id or null): Match.UseCounter.</summary>
        UseCounter = 6,
        /// <summary>Today/Deadline: pick up a story item lying within reach (A = item id), e.g. contact sheets an away
        /// Warden dropped (D-21).</summary>
        PickUp = 7,
        /// <summary>Today: ask to let the clock run on (A = "HH:MM", or "+N" minutes; null or "" withdraws the ask). Solo it
        /// runs at once; with several people it runs when every Warden in play has asked (the earliest time asked wins).
        /// Refused while anyone is in a conversation, hunted, or away. <see cref="StoryMatch.WhyNotWait"/>.</summary>
        Wait = 8,
    }

    /// <summary>
    /// A story action as plain data so it can cross the network later. Applied by <see cref="StoryMatch.Apply(in StoryCommand)"/>
    /// at a tick boundary in arrival order. The player id comes from the sender's seat, never from the wire.
    /// </summary>
    public struct StoryCommand
    {
        public StoryCommandKind Kind;
        public string PlayerId;
        public string? A;
        public string? B;

        public StoryCommand(StoryCommandKind kind, string playerId, string? a = null, string? b = null)
        {
            Kind = kind; PlayerId = playerId; A = a; B = b;
        }

        public override string ToString() => $"{Kind} {PlayerId} {A} {B}";
    }
}
