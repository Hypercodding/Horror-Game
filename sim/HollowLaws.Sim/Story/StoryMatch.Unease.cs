using System;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.State;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// Tomorrow's unease (data/scenarios/&lt;case&gt;_unease.yaml, <see cref="UneaseScheduler"/>): the building's incidents
    /// as "unease" story events, so online every phone stages the same one. A case without the file has none. Presentation
    /// only: the scene match (the Echo) is read, never written.
    /// </summary>
    public sealed partial class StoryMatch
    {
        /// <summary>The scene's incident scheduler, or null (the living session, or a case without an unease file).</summary>
        public UneaseScheduler? Unease { get; private set; }

        private void InitUnease(Content content)
        {
            if (Tomorrow == null || !content.Unease.TryGetValue(Scenario.Id, out var def) || def.Stage != "tomorrow") return;
            var errors = UneaseScheduler.Check(def, Scenario, Map.Def);
            if (errors.Count > 0) throw new InvalidOperationException($"{def.Id}: " + string.Join("; ", errors));
            Unease = new UneaseScheduler(def, Scenario, Options.Seed, (actor, detail) => Emit("unease", actor, detail));
        }

        private void StepUnease()
        {
            if (Unease != null && Tomorrow != null) Unease.Step(Tick, Tomorrow, _understoodTick);
        }

        private void UneaseClue(string playerId, string clueId)
        {
            if (Unease != null && Tomorrow != null) Unease.OnClue(Tick, Tomorrow, playerId, clueId);
        }

        private void WriteUneaseState(StateWriter w)
        {
            w.Bool(Unease != null);
            Unease?.Write(w);
        }

        private void ReadUneaseState(StateReader r)
        {
            if (r.Bool() != (Unease != null)) throw new StateException("story snapshot unease differs");
            Unease?.Read(r);
        }
    }
}
