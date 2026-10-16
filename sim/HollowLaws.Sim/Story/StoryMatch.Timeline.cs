namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// The authored truth and its branches (data/scenarios events). Each tick, in data order, an event that has not fired
    /// fires when its window is open, its flags hold, and its actor (if any) is in the building and, if a room is given,
    /// in that room. Flags set by one event are seen by the events after it in the same tick. Interventions change flags
    /// before this runs; nothing here is random.
    /// </summary>
    public sealed partial class StoryMatch
    {
        private void FireEvents()
        {
            var events = Scenario.Events;
            for (int i = 0; i < events.Count; i++)
            {
                var ce = events[i];
                if (_fired[i] || Tick < ce.AtTick || Tick >= ce.UntilTick) continue;
                if (!OutcomeEvaluator.Holds(ce.Def.Requires, ce.Def.BlockedBy, Flags)) continue;
                if (ce.ActorIndex >= 0)
                {
                    var actor = People[ce.ActorIndex];
                    if (actor.Offsite) continue;
                    if (ce.Def.Room != null && RoomIdOf(actor.Pos) != ce.Def.Room) continue;
                }
                Fire(ce);
            }
        }

        private void Fire(CompiledEvent ce)
        {
            var e = ce.Def;
            _fired[ce.Index] = true;
            foreach (var f in e.Sets) Flags.Add(f);
            foreach (var f in e.Clears) Flags.Remove(f);
            foreach (var m in e.Moves)
            {
                var a = Person(m.Person);
                if (a.EngagedBy != null) EndEngagementOf(a, "moved");
                if (m.From != null || a.Offsite) a.Pos = Spot(a, m.From ?? m.To);
                a.Offsite = false;
                a.OverrideRoom = m.To;
                a.HasPath = false;
                a.RouteEntry = -1;
            }
            Emit("timeline", e.Id, e.Presentation ?? e.Actor);
            if (e.Witness != null) Emit("witnessed", e.Witness, e.Id);
        }
    }
}
