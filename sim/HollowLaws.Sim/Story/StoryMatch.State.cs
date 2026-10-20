using System.Collections.Generic;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.State;

namespace HollowLaws.Sim.Story
{
    /// <summary>The session's own fields in a <see cref="StorySnapshot"/>. Everything that changes after construction.</summary>
    public sealed partial class StoryMatch
    {
        /// <summary>A replica takes the host's case save with its state (StorySnapshot.Restore).</summary>
        internal void ReplaceProgress(CaseProgress p)
        {
            if (p.CaseId != Scenario.Id) throw new StateException("case save is for another case");
            Progress = p;
        }

        internal void WriteState(StateWriter w)
        {
            w.Int(Tick);
            w.Byte((byte)Stage);
            w.Bool(Finished);
            w.Str(Outcome?.Id);
            w.Bool(Tomorrow != null);
            if (Tomorrow != null)
            {
                w.Bool(Understood);
                w.Int(_echoNext);
                WriteTomorrowState(w);
                var inner = MatchSnapshot.Take(Tomorrow);
                w.VarU((ulong)inner.Length);
                w.Bytes(inner, 0, inner.Length);
            }
            else
            {
                w.SortedSet(Flags);
                w.VarU((ulong)_fired.Length);
                foreach (var f in _fired) w.Bool(f);
                w.SortedSet(UsedDialogue);
                w.VarU((ulong)Done.Count);
                foreach (var d in Done) { w.Str(d.Id); w.Str(d.PlayerId); w.Int(d.Tick); }
                w.VarU((ulong)Engagements.Count);
                foreach (var e in Engagements) { w.Int(e.Intervention); w.Str(e.PlayerId); w.Int(e.Person); }
                w.VarU((ulong)Players.Count);
                foreach (var p in Players)
                {
                    w.Str(p.Id); w.Bool(p.IsBot);
                    w.Vec(p.Pos); w.Vec(p.PrevPos); w.Float(p.Facing);
                    w.Bool(p.Crouching); w.Bool(p.Sprinting); w.Float(p.VoiceLevel);
                    w.VarU((ulong)p.Carrying.Count);
                    foreach (var c in p.Carrying) w.Str(c);
                    w.Bool(p.Away); w.Int(p.AwayUntilTick); w.Bool(p.Left);
                    w.Int(p.UnseenUntilTick); w.Int(p.HoldInputUntilTick); w.Int(p.WaitVote); w.Int(p.WaitVoteTick);
                    w.Int(p.HintDueTick); w.Int(p.HintsGiven);
                }
                w.VarU((ulong)Dropped.Count);
                foreach (var d in Dropped) { w.Str(d.Item); w.Vec(d.Pos); w.Str(d.By); }
                w.Int(WaitTargetTick);
                w.VarU((ulong)_steps.Length);
                foreach (var st in _steps) w.Byte((byte)st);
                w.VarU((ulong)People.Count);
                foreach (var a in People)
                {
                    w.Str(a.Id); w.Bool(a.Offsite); w.Vec(a.Pos); w.Float(a.Facing); w.Int(a.Trust);
                    w.Str(a.OverrideRoom); w.Int(a.RouteEntry); w.Int(a.RouteStep); w.Str(a.EngagedBy);
                    w.Int(a.HuntStep); w.Str(a.HuntTarget); w.Int(a.Perceiving); w.Int(a.NoticeFired);
                    w.Bool(a.HasPath); w.Vec(a.PathGoal); w.Int(a.PathStep); w.Int(a.RepathTick);
                    w.VarU((ulong)a.Path.Count);
                    foreach (var v in a.Path) w.Vec(v);
                }
            }
            Bots.WriteState(w);
        }

        internal void ReadState(StateReader r, Content content)
        {
            Tick = r.Int();
            byte stage = r.Byte();
            if (stage > (byte)Stage.Deadline) throw new StateException("bad stage " + stage);
            Stage = (Stage)stage;
            Finished = r.Bool();
            var outcome = r.Str();
            Outcome = outcome != null ? new OutcomeResult { Def = Scenario.Outcome(outcome) } : null;
            bool tomorrow = r.Bool();
            if (tomorrow != (Tomorrow != null)) throw new StateException("story snapshot session kind differs");
            Events.Clear();                               // events are output: the restored session starts a fresh log
            if (Tomorrow != null)
            {
                Understood = r.Bool();
                _echoNext = r.Int();
                ReadTomorrowState(r);
                int len = r.Count(1 << 24);
                var bytes = new byte[len];
                for (int i = 0; i < len; i++) bytes[i] = r.Byte();
                Tomorrow = MatchSnapshot.Create(content, bytes);
            }
            else
            {
                Flags.Clear();
                for (int n = r.Count(4096); n > 0; n--) Flags.Add(r.StrNotNull());
                if (r.Count(4096) != _fired.Length) throw new StateException("timeline length differs");
                for (int i = 0; i < _fired.Length; i++) _fired[i] = r.Bool();
                UsedDialogue.Clear();
                for (int n = r.Count(4096); n > 0; n--) UsedDialogue.Add(r.StrNotNull());
                Done.Clear();
                for (int n = r.Count(4096); n > 0; n--) Done.Add(new InterventionRecord { Id = r.StrNotNull(), PlayerId = r.StrNotNull(), Tick = r.Int() });
                Engagements.Clear();
                for (int n = r.Count(64); n > 0; n--) Engagements.Add(new Engagement { Intervention = r.Int(), PlayerId = r.StrNotNull(), Person = r.Int() });
                if (r.Count(16) != Players.Count) throw new StateException("player count differs");
                foreach (var p in Players)
                {
                    if (r.StrNotNull() != p.Id) throw new StateException("player order differs");
                    p.IsBot = r.Bool();
                    p.Pos = r.Vec(); p.PrevPos = r.Vec(); p.Facing = r.Float();
                    p.Crouching = r.Bool(); p.Sprinting = r.Bool(); p.VoiceLevel = r.Float();
                    p.Carrying.Clear();
                    for (int n = r.Count(64); n > 0; n--) p.Carrying.Add(r.StrNotNull());
                    p.Away = r.Bool(); p.AwayUntilTick = r.Int(); p.Left = r.Bool();
                    p.UnseenUntilTick = r.Int(); p.HoldInputUntilTick = r.Int(); p.WaitVote = r.Int(); p.WaitVoteTick = r.Int();
                    p.HintDueTick = r.Int(); p.HintsGiven = r.Int();
                }
                Dropped.Clear();
                for (int n = r.Count(64); n > 0; n--) Dropped.Add(new DroppedItem { Item = r.StrNotNull(), Pos = r.Vec(), By = r.StrNotNull() });
                WaitTargetTick = r.Int();
                if (r.Count(4096) != _steps.Length) throw new StateException("lead steps differ");
                for (int i = 0; i < _steps.Length; i++)
                {
                    byte b = r.Byte();
                    if (b > (byte)LeadStatus.Failed) throw new StateException("bad lead status " + b);
                    _steps[i] = (LeadStatus)b;
                }
                _hintCursor = 0;
                if (r.Count(256) != People.Count) throw new StateException("people count differs");
                foreach (var a in People)
                {
                    if (r.StrNotNull() != a.Id) throw new StateException("people order differs");
                    a.Offsite = r.Bool(); a.Pos = r.Vec(); a.Facing = r.Float(); a.Trust = r.Int();
                    a.OverrideRoom = r.Str(); a.RouteEntry = r.Int(); a.RouteStep = r.Int(); a.EngagedBy = r.Str();
                    a.HuntStep = r.Int(); a.HuntTarget = r.Str(); a.Perceiving = r.Int(); a.NoticeFired = r.Int();
                    a.HasPath = r.Bool(); a.PathGoal = r.Vec(); a.PathStep = r.Int(); a.RepathTick = r.Int();
                    a.Path.Clear();
                    for (int n = r.Count(4096); n > 0; n--) a.Path.Add(r.Vec());
                }
            }
            Bots.ReadState(r);
            if (r.Remaining != 0) throw new StateException("story snapshot has trailing bytes");
        }
    }
}
