using System;
using System.Collections.Generic;

namespace HollowLaws.Sim.Story
{
    /// <summary>The stages of a case (research/31 §4). Today and the Deadline are one living session on one clock.</summary>
    public enum Stage : byte { Tomorrow = 0, Today = 1, Deadline = 2 }

    /// <summary>A timeline event with its story times turned into living-session ticks.</summary>
    public sealed class CompiledEvent
    {
        public TimelineEventDef Def = null!;
        public int Index;
        public int AtTick;
        /// <summary>Exclusive: the event may fire in [AtTick, UntilTick).</summary>
        public int UntilTick;
        public int ActorIndex = -1;
    }

    /// <summary>
    /// A loaded case, ready to run: the data plus the clock. Today runs from today.from to today.to at its
    /// ticks-per-minute, then the Deadline from deadline.from to deadline.to at its own, on one tick counter. When
    /// today.to is before deadline.from the clock jumps (case 1: 18:00 -> 23:10): the story minutes between are not
    /// played, and every one of them maps to the first tick of the Deadline (<see cref="TodayTicks"/>), so a schedule
    /// entry or a window that starts in the jump starts with the Deadline, and one that lies wholly inside it never opens.
    /// Story times become whole ticks here, once, so the sim never compares float seconds.
    /// </summary>
    public sealed class Scenario
    {
        public CaseDef Def { get; }
        public string Id => Def.Id;
        public int TodayFrom { get; }
        /// <summary>The story minute Today ends (= <see cref="DeadlineFrom"/> unless the clock jumps).</summary>
        public int TodayTo { get; }
        public int DeadlineFrom { get; }
        /// <summary>True when the clock jumps from <see cref="TodayTo"/> to <see cref="DeadlineFrom"/> between the stages.</summary>
        public bool HasJump => TodayTo < DeadlineFrom;
        public int End { get; }
        public int TodayTpm { get; }
        public int DeadlineTpm { get; }
        public int TodayTicks { get; }
        public int LivingTicks { get; }
        public int TomorrowTicks { get; }
        public IReadOnlyList<CompiledEvent> Events => _events;
        /// <summary>Today's notebook (data/scenarios/&lt;case&gt;_leads.yaml); empty when the case has none.</summary>
        public LeadBook Leads { get; internal set; } = LeadBook.Empty;

        private readonly List<CompiledEvent> _events = new List<CompiledEvent>();
        private readonly Dictionary<string, int> _person = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _clue = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _intervention = new Dictionary<string, int>(StringComparer.Ordinal);

        public Scenario(CaseDef def)
        {
            Def = def;
            TodayFrom = StoryTime.Parse(def.Stages.Today.From);
            TodayTo = StoryTime.Parse(def.Stages.Today.To);
            DeadlineFrom = StoryTime.Parse(def.Stages.Deadline.From);
            End = StoryTime.Parse(def.Stages.Deadline.To);
            TodayTpm = def.Stages.Today.TicksPerMinute;
            DeadlineTpm = def.Stages.Deadline.TicksPerMinute;
            TodayTicks = (TodayTo - TodayFrom) * TodayTpm;
            LivingTicks = TodayTicks + (End - DeadlineFrom) * DeadlineTpm;
            TomorrowTicks = def.Stages.Tomorrow.LengthS * Core.SimTime.TicksPerSecond;
            for (int i = 0; i < def.People.Count; i++) _person[def.People[i].Id] = i;
            for (int i = 0; i < def.Clues.Count; i++) _clue[def.Clues[i].Id] = i;
            for (int i = 0; i < def.Interventions.Count; i++) _intervention[def.Interventions[i].Id] = i;
            for (int i = 0; i < def.Events.Count; i++)
            {
                var e = def.Events[i];
                int at = StoryTime.Parse(e.At);
                int until = e.Until != null ? StoryTime.Parse(e.Until) : at + 1;
                _events.Add(new CompiledEvent
                {
                    Def = e, Index = i, AtTick = TickAt(at), UntilTick = TickAt(until),
                    ActorIndex = e.Actor != null ? PersonIndex(e.Actor) : -1,
                });
            }
        }

        /// <summary>The living-session tick at which a story minute begins (clamped to the session; a minute inside the
        /// jump between Today and the Deadline is the Deadline's first tick).</summary>
        public int TickAt(int minute)
        {
            if (minute <= TodayFrom) return 0;
            if (minute <= TodayTo) return (minute - TodayFrom) * TodayTpm;
            if (minute <= DeadlineFrom) return TodayTicks;
            if (minute >= End) return LivingTicks;
            return TodayTicks + (minute - DeadlineFrom) * DeadlineTpm;
        }

        public int TickAt(string hhmm) => TickAt(StoryTime.Parse(hhmm));

        /// <summary>The story minute a living-session tick falls in.</summary>
        public int MinuteAt(int tick)
        {
            if (tick < TodayTicks) return TodayFrom + tick / TodayTpm;
            return Math.Min(End, DeadlineFrom + (tick - TodayTicks) / DeadlineTpm);
        }

        public Stage StageAt(int tick) => tick < TodayTicks ? Stage.Today : Stage.Deadline;

        /// <summary>True when this story minute falls in the unplayed hours between Today and the Deadline.</summary>
        public bool InJump(int minute) => minute > TodayTo && minute < DeadlineFrom;

        /// <summary>The time of day a stage is lit as (presentation only): the stage's <c>light</c>, else a default for
        /// its start time.</summary>
        public string LightOf(Stage stage)
        {
            var st = Def.Stages;
            if (stage == Stage.Tomorrow) return st.Tomorrow.Light;
            var l = stage == Stage.Today ? st.Today : st.Deadline;
            return l.Light ?? StoryLight.For(StoryTime.Parse(l.From));
        }

        public int PersonIndex(string id) => _person.TryGetValue(id, out var i) ? i : throw new KeyNotFoundException("person " + id);
        public bool HasPerson(string id) => _person.ContainsKey(id);
        public int ClueIndex(string id) => _clue.TryGetValue(id, out var i) ? i : -1;
        public int InterventionIndex(string id) => _intervention.TryGetValue(id, out var i) ? i : -1;
        public InterventionDef Intervention(string id) =>
            _intervention.TryGetValue(id, out var i) ? Def.Interventions[i] : throw new KeyNotFoundException("intervention " + id);
        public OutcomeDef Outcome(string id)
        {
            foreach (var o in Def.Outcomes) if (o.Id == id) return o;
            throw new KeyNotFoundException("outcome " + id);
        }

        /// <summary>FNV-1a of the case data that changes how it plays (snapshots refuse a different case build).</summary>
        public ulong Hash()
        {
            ulong h = 14695981039346656037UL;
            void Mix(string? s)
            {
                if (s != null) foreach (char c in s) { h ^= c; h *= 1099511628211UL; }
                h ^= 0xFF; h *= 1099511628211UL;
            }
            Mix(Def.Id); Mix(Def.Map);
            Mix(TodayFrom.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Mix(TodayTo.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Mix(DeadlineFrom.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Mix(LivingTicks.ToString(System.Globalization.CultureInfo.InvariantCulture));
            foreach (var p in Def.People) { Mix(p.Id); foreach (var s in p.Schedule) { Mix(s.From); Mix(s.Room); } }
            foreach (var e in Def.Events) { Mix(e.Id); Mix(e.At); Mix(e.Until); }
            foreach (var i in Def.Interventions) { Mix(i.Id); Mix(i.From); Mix(i.To); }
            foreach (var c in Def.Clues) { Mix(c.Id); Mix(c.Room); }
            foreach (var o in Def.Outcomes) Mix(o.Id);
            Leads.Mix(Mix);
            return h;
        }
    }
}
