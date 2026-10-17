using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// What the Wardens do in the story: commands, dialogue (short authored lines, 2-3 choices, trust effects) and
    /// interventions (research/31 §4.3), each checked where and when the data says it is possible.
    /// </summary>
    public sealed partial class StoryMatch
    {
        /// <summary>Why the last refused intervention or talk was refused (for the HUD and for tests).</summary>
        public string? LastRefusal { get; private set; }

        public bool Apply(in StoryCommand c)
        {
            switch (c.Kind)
            {
                case StoryCommandKind.InspectClue: return InspectClue(c.PlayerId, c.A);
                case StoryCommandKind.Talk: return c.A != null && c.B != null && Talk(c.PlayerId, c.A, c.B);
                case StoryCommandKind.Intervene: return c.A != null && Intervene(c.PlayerId, c.A);
                case StoryCommandKind.Release: return c.A != null && Release(c.PlayerId, c.A);
                case StoryCommandKind.LeaveScene: return LeaveScene(c.PlayerId);
                case StoryCommandKind.UseCounter: return Tomorrow != null && !Finished && c.A != null && Tomorrow.UseCounter(c.PlayerId, c.A, c.B);
                case StoryCommandKind.PickUp: return c.A != null && PickUp(c.PlayerId, c.A);
                case StoryCommandKind.Wait: return Wait(c.PlayerId, c.A);
            }
            return false;
        }

        /// <summary>A Hollow Laws command (hide, read a Law clue, mark a Law...) inside the Tomorrow scene.</summary>
        public bool Apply(in MatchCommand c) => Tomorrow != null && !Finished && Tomorrow.Apply(c);

        // ---------------- dialogue ----------------

        /// <summary>The line this person would say now: the first unused one whose window, trust and flags allow.</summary>
        public DialogueNodeDef? CurrentLine(PersonAgent a)
        {
            foreach (var n in a.Def.Dialogue)
            {
                if (UsedDialogue.Contains(n.Id)) continue;
                if (n.From != null && Tick < Scenario.TickAt(n.From)) continue;
                if (n.To != null && Tick >= Scenario.TickAt(n.To)) continue;
                if (n.MinTrust.HasValue && a.Trust < n.MinTrust.Value) continue;
                if (!OutcomeEvaluator.Holds(n.Requires, n.BlockedBy, Flags)) continue;
                return n;
            }
            return null;
        }

        public bool CanTalk(StoryPlayer p, PersonAgent a)
        {
            if (!Living || Finished || a.Offsite) return false;
            if (a.Def.Hunt != null && Flags.Contains(a.Def.Hunt.While)) return false;     // hunting, not chatting
            return p.Pos.Floor == a.Pos.Floor && Vec2.Distance(p.Pos, a.Pos) <= TalkRangeM && Map.LineOfSight(p.Pos, a.Pos, _ => true);
        }

        /// <summary>Say a choice of this person's current line. Trust moves by the choice; its flags are set.</summary>
        public bool Talk(string playerId, string personId, string choiceId)
        {
            LastRefusal = null;
            var p = PlayerById(playerId);
            if (p == null || !Scenario.HasPerson(personId)) return Refuse("no such player or person");
            var a = Person(personId);
            if (!p.Active) return Refuse("you are away");
            if (!CanTalk(p, a)) return Refuse("not in talking range");
            var line = CurrentLine(a);
            if (line == null) return Refuse("nothing to say");
            DialogueChoiceDef? choice = null;
            foreach (var c in line.Choices) if (c.Id == choiceId) { choice = c; break; }
            if (choice == null) return Refuse("no such choice");
            UsedDialogue.Add(line.Id);
            Emit("dialogue", a.Id, line.Id + ":" + choice.Id + " " + p.Id);
            ChangeTrust(a, choice.Trust, line.Id);
            foreach (var f in choice.Sets) Flags.Add(f);
            return true;
        }

        // ---------------- interventions ----------------

        private bool Refuse(string why) { LastRefusal = why; return false; }

        /// <summary>Null when the player can make this intervention now, else why not.</summary>
        public string? WhyNot(string playerId, string interventionId)
        {
            if (!Living || Finished) return "not in Today or the Deadline";
            int ii = Scenario.InterventionIndex(interventionId);
            if (ii < 0) return "no such intervention";
            var iv = Scenario.Def.Interventions[ii];
            var p = PlayerById(playerId);
            if (p == null) return "no such player";
            if (!p.Active) return "you are away";
            if (Tick < Scenario.TickAt(iv.From)) return "too early";
            if (Tick >= Scenario.TickAt(iv.To)) return "too late";
            if (iv.NeedsCluesAny.Count > 0)
            {
                bool known = false;
                foreach (var c in iv.NeedsCluesAny) if (Progress.Clues.Contains(c)) { known = true; break; }
                if (!known) return "you don't know enough (no clue from tomorrow points here)";
            }
            if (!OutcomeEvaluator.Holds(iv.Requires, iv.BlockedBy, Flags)) return "not now";
            var room = RoomIdOf(p.Pos);
            PersonAgent? who = iv.Person != null ? Person(iv.Person) : null;
            if (who != null && iv.MinTrust.HasValue && who.Trust < iv.MinTrust.Value) return who.Def.Name + " doesn't trust you enough";
            if (iv.Kind == "engage")
            {
                if (who == null || who.Offsite) return "they aren't here";
                if (who.EngagedBy != null) return "someone is already talking to them";
                if (who.Pos.Floor != p.Pos.Floor || Vec2.Distance(who.Pos, p.Pos) > iv.RangeM || RoomIdOf(who.Pos) != room) return "too far away";
                return null;
            }
            foreach (var d in Done) if (d.Id == interventionId) return "already done";
            if (!iv.Rooms.Contains(room)) return "not here";
            foreach (var pid in iv.RequiresPresent)
            {
                var x = Person(pid);
                if (x.Offsite || RoomIdOf(x.Pos) != room) return x.Def.Name + " isn't here";
            }
            foreach (var pid in iv.BlockedIfPresent)
            {
                var x = Person(pid);
                if (!x.Offsite && RoomIdOf(x.Pos) == room) return x.Def.Name + " is right here";
            }
            return null;
        }

        public bool Intervene(string playerId, string interventionId)
        {
            LastRefusal = WhyNot(playerId, interventionId);
            if (LastRefusal != null) return false;
            var iv = Scenario.Intervention(interventionId);
            var p = PlayerById(playerId)!;
            Done.Add(new InterventionRecord { Id = iv.Id, PlayerId = p.Id, Tick = Tick });
            if (iv.Kind == "engage")
            {
                var a = Person(iv.Person!);
                a.EngagedBy = p.Id;
                Engagements.Add(new Engagement { Intervention = Scenario.InterventionIndex(iv.Id), PlayerId = p.Id, Person = a.Index });
                foreach (var f in iv.SetsWhile) Flags.Add(f);
                Emit("engage", p.Id, iv.Id);
                return true;
            }
            foreach (var f in iv.Sets) Flags.Add(f);
            if (iv.Gives != null && !p.Carrying.Contains(iv.Gives)) p.Carrying.Add(iv.Gives);
            Emit("intervention", p.Id, iv.Id);
            // seen doing it: the people watching think less (or more) of you
            foreach (var kv in iv.SeenTrust)
            {
                var a = Person(kv.Key);
                if (CanPerceive(a, p)) ChangeTrust(a, kv.Value, "saw " + p.Id + ": " + iv.Id);
            }
            return true;
        }

        /// <summary>Stop holding someone in conversation.</summary>
        public bool Release(string playerId, string interventionId)
        {
            for (int i = 0; i < Engagements.Count; i++)
            {
                var e = Engagements[i];
                if (e.PlayerId != playerId || Scenario.Def.Interventions[e.Intervention].Id != interventionId) continue;
                EndEngagement(i, "released");
                return true;
            }
            return false;
        }

        /// <summary>A conversation holds while the Warden stays with the person, in the window.</summary>
        private void UpdateEngagements()
        {
            for (int i = Engagements.Count - 1; i >= 0; i--)
            {
                var e = Engagements[i];
                var iv = Scenario.Def.Interventions[e.Intervention];
                var a = People[e.Person];
                var p = PlayerById(e.PlayerId);
                if (Tick >= Scenario.TickAt(iv.To)) EndEngagement(i, "window");
                else if (p == null || !p.Active) EndEngagement(i, "away");
                else if (a.Offsite || p.Pos.Floor != a.Pos.Floor || Vec2.Distance(p.Pos, a.Pos) > iv.RangeM + 0.5f)
                    EndEngagement(i, "walked away");
            }
        }

        private void EndEngagementOf(PersonAgent a, string why)
        {
            for (int i = Engagements.Count - 1; i >= 0; i--) if (Engagements[i].Person == a.Index) EndEngagement(i, why);
        }

        private void EndEngagement(int i, string why)
        {
            var e = Engagements[i];
            var iv = Scenario.Def.Interventions[e.Intervention];
            Engagements.RemoveAt(i);
            People[e.Person].EngagedBy = null;
            foreach (var f in iv.SetsWhile) Flags.Remove(f);
            Emit("engage_end", e.PlayerId, iv.Id + " " + why);
        }
    }
}
