using HollowLaws.Sim.State;

namespace HollowLaws.Sim.AI
{
    /// <summary>The director's pacing, menace, deck and incident state in a snapshot (MatchSnapshot).</summary>
    public sealed partial class Director
    {
        internal void WriteState(StateWriter w)
        {
            w.Byte((byte)State);
            w.Int(StateUntilTick);
            w.Float(Menace);
            w.SortedMap(Intensity);
            w.Int(Peaks);
            w.VarU((ulong)Deck.Count);
            foreach (var c in Deck) w.Str(c);
            w.Str(_lastCard);
            w.Int(_nextCardTick);
            w.Int(_nextIncidentTick);
            w.VarU((ulong)Incidents.Count);
            foreach (var i in Incidents) w.Str(i);
            w.Int(_componentsPicked);
            w.Int(ChaseEscapes);
        }

        internal void ReadState(StateReader r)
        {
            State = (PacingState)r.Byte();
            StateUntilTick = r.Int();
            Menace = r.Float();
            Intensity.Clear();
            for (int n = r.Count(); n > 0; n--) Intensity[r.StrNotNull()] = r.Float();
            Peaks = r.Int();
            Deck.Clear();
            for (int n = r.Count(); n > 0; n--) Deck.Add(r.StrNotNull());
            _lastCard = r.Str();
            _nextCardTick = r.Int();
            _nextIncidentTick = r.Int();
            Incidents.Clear();
            for (int n = r.Count(); n > 0; n--) Incidents.Add(r.StrNotNull());
            _componentsPicked = r.Int();
            ChaseEscapes = r.Int();
        }
    }
}
