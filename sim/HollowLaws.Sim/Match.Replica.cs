using HollowLaws.Sim.Core;

namespace HollowLaws.Sim
{
    /// <summary>
    /// Setters for a replica: a non-master peer's copy of the match, which is never stepped (no lockstep) but written
    /// from the master's snapshots and per-tick digests (State.TickDigest). Never call these on the master's match.
    /// </summary>
    public sealed partial class Match
    {
        public void SetTickForReplica(int tick) => Tick = tick;

        /// <summary>How long a counter a Warden sets up lasts, in ticks (the same Law params UseCounter uses).</summary>
        public int CounterTicks(string kind) => kind switch
        {
            "salt" => SimTime.Seconds(LawParam("law.cannot_cross_salt", "line_duration_s", 90)),
            "candles" => SimTime.Seconds(LawParam("law.blind_to_candlelight", "candle_burn_s", 60)),
            "valve" => SimTime.Seconds(LawParam("law.cannot_cross_running_water", "channel_duration_s", 60)),
            _ => SimTime.Seconds(20),
        };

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
