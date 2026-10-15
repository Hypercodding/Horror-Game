namespace HollowLaws.Sim
{
    /// <summary>
    /// Setters for a replica: a non-master peer's copy of the match, which is never stepped (no lockstep) but written
    /// from the master's snapshots and per-tick digests (State.TickDigest). Never call these on the master's match.
    /// </summary>
    public sealed partial class Match
    {
        public void SetTickForReplica(int tick) => Tick = tick;

        public void SetProgressForReplica(MatchOutcome outcome, bool anchorFound, bool hiddenRevealed, bool bindingStarted, int bindStep, float bindProgressS)
        {
            Outcome = outcome;
            AnchorFound = anchorFound;
            HiddenLawRevealed = hiddenRevealed;
            BindingStarted = bindingStarted;
            BindStep = bindStep;
            BindProgressS = bindProgressS;
        }
    }
}
