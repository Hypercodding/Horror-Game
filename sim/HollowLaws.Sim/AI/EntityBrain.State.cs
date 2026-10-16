using HollowLaws.Sim.State;

namespace HollowLaws.Sim.AI
{
    /// <summary>The director's current inputs to the brain (never positions) in a snapshot.</summary>
    public sealed partial class EntityBrain
    {
        internal void WriteState(StateWriter w)
        {
            w.Float(Aggression);
            w.Str(HintRoom);
            w.Bool(FinaleMode);
            w.Bool(Roused);
        }

        internal void ReadState(StateReader r)
        {
            Aggression = r.Float();
            HintRoom = r.Str();
            FinaleMode = r.Bool();
            Roused = r.Bool();
        }
    }
}
