namespace HollowLaws.Game.Player
{
    /// <summary>What the objectives list shows. The look test supplies its own; a real match will read the sim's case
    /// state (clues found, Laws marked, binding, escape) through the same interface.</summary>
    public interface IObjectives
    {
        string Header { get; }
        int Count { get; }
        string Title(int i);
        /// <summary>Short progress text ("2/4", "3:10"), or empty.</summary>
        string Progress(int i);
        bool Done(int i);
        /// <summary>Bumps whenever anything shown changed (the HUD only rebuilds text then: no per-frame allocations).</summary>
        int Version { get; }
        /// <summary>Has the player been inside room i of the map (in the sim's room order)?</summary>
        bool Visited(int roomIndex);
    }
}
