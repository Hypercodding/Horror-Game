using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>The case's next step in plain words (a real case reads it from the sim's CaseGuide; the look test has none).</summary>
    public interface INextStep
    {
        /// <summary>Changes whenever the step's words change (the HUD re-sets text only then: no per-frame allocations).</summary>
        int StepKey { get; }
        /// <summary>One line for the ribbon at the top.</summary>
        string StepShort { get; }
        /// <summary>The fuller version under the task list (how to test a hunch, who carries what).</summary>
        string StepLong { get; }
        /// <summary>False when the HUD should not show a step (the tutorial guides you itself; the case is over).</summary>
        bool StepShown { get; }
    }

    /// <summary>Everyone on the case and how they are (the CREW tab).</summary>
    public interface ICrew
    {
        int CrewCount { get; }
        /// <summary>Changes whenever any row would read differently.</summary>
        int CrewKey { get; }
        /// <summary>Row i: name (cached strings), their colour, a state word and its colour, AI or not, you or not.</summary>
        void CrewRow(int i, out string name, out Color dot, out string state, out Color stateColor, out bool ai, out bool you);
        /// <summary>Online, your microphone is off (the crew cannot hear you): a MIC OFF mark on your row.</summary>
        bool LocalMicOff { get; }
        /// <summary>Bumps when someone drops out, comes back or leaves (the HUD shows the crew for a moment).</summary>
        int CrewAlerts { get; }
    }
}
