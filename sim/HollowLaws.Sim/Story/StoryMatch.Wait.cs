using HollowLaws.Sim.Core;

namespace HollowLaws.Sim.Story
{
    /// <summary>
    /// Letting the afternoon run on (<see cref="StoryCommandKind.Wait"/>): Today is about eleven real minutes and its
    /// beats are spread over three story hours, so a Warden who has done what they can for now may sit on the lobby
    /// bench and let the clock run to a time. The sim then steps the story in bulk, every tick as usual (people walk,
    /// the timeline fires, bots play), with the Wardens standing still, so the result is the same as waiting it out.
    ///
    /// The rule, the simplest one that is safe online:
    ///   - only in Today (the Deadline never waits), only forward, at most <see cref="MaxWaitMinutes"/> at a time, never
    ///     past the end of Today (waiting to 18:00 is waiting for the jump);
    ///   - only while nobody is in a conversation (an engage), nobody is being hunted (any hunt flag), and no Warden is
    ///     away (their 120 s hold must not run out while the clock races);
    ///   - unanimous: every Warden in play (not bots, not away, not left) must ask; the earliest time asked wins. Solo,
    ///     the one ask is everyone. An ask lapses after <see cref="WaitAskSeconds"/> or when withdrawn (A = null).
    ///   - it stops early when someone notices a Warden, a hunt starts, a Warden is caught or a conversation begins
    ///     ("wait_end" says why), so nothing that needs a person's hands is skipped.
    /// Events: "wait_ask" (actor: the Warden, detail: the time or "none"/"lapsed"), "wait_start" (detail "from to"),
    /// "wait_end" (detail "time reason"). Deterministic: it runs inside one <see cref="Step"/> at a tick boundary.
    /// </summary>
    public sealed partial class StoryMatch
    {
        public const int MaxWaitMinutes = 30;
        public const int WaitAskSeconds = 20;

        /// <summary>The tick an agreed wait runs to (the next <see cref="Step"/> runs it), or -1.</summary>
        public int WaitTargetTick { get; private set; } = -1;

        /// <summary>How many Wardens in play have asked to wait, and how many must.</summary>
        public int WaitAsks
        {
            get { int n = 0; foreach (var p in Players) if (Counts(p) && p.WaitVote >= 0) n++; return n; }
        }
        public int WaitAsksNeeded
        {
            get { int n = 0; foreach (var p in Players) if (Counts(p)) n++; return n; }
        }

        private static bool Counts(StoryPlayer p) => !p.IsBot && p.Active;

        /// <summary>Null when this Warden may ask to wait until <paramref name="minute"/> now, else why not.</summary>
        public string? WhyNotWait(string playerId, int minute)
        {
            if (!Living || Finished) return "not in Today";
            if (Stage != Stage.Today) return "the Deadline does not wait";
            var p = PlayerById(playerId);
            if (p == null) return "no such player";
            if (p.IsBot) return "bots do not ask to wait";
            if (!p.Active) return "you are away";
            if (minute <= Minute) return "that time has come";
            if (Engagements.Count > 0) return "someone is in a conversation";
            foreach (var a in People)
                if (a.Def.Hunt != null && Flags.Contains(a.Def.Hunt.While)) return "someone is looking for you";
            foreach (var q in Players) if (q.Away) return "a Warden is away";
            return null;
        }

        /// <summary>Null when this Warden may ask to wait a few minutes now (for the HUD's button), else why not.</summary>
        public string? WhyNotWait(string playerId) => WhyNotWait(playerId, Minute + 1);

        /// <summary>The story minute a wait argument means ("HH:MM", or "+N" minutes from now), clamped to the rule; -1 if
        /// it cannot be read.</summary>
        public int WaitMinute(string arg)
        {
            int target;
            if (arg.StartsWith("+"))
            {
                if (!int.TryParse(arg.Substring(1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int n)) return -1;
                target = Minute + n;
            }
            else
            {
                try { target = StoryTime.Parse(arg); }
                catch (System.FormatException) { return -1; }
            }
            if (target > Minute + MaxWaitMinutes) target = Minute + MaxWaitMinutes;
            if (target > Scenario.TodayTo) target = Scenario.TodayTo;
            return target;
        }

        /// <summary>Ask to wait (or, with a null or empty <paramref name="arg"/>, withdraw the ask).</summary>
        public bool Wait(string playerId, string? arg)
        {
            LastRefusal = null;
            var p = PlayerById(playerId);
            if (string.IsNullOrEmpty(arg))
            {
                if (p == null || p.WaitVote < 0) return false;
                p.WaitVote = -1;
                Emit("wait_ask", p.Id, "none");
                return true;
            }
            int minute = WaitMinute(arg!);
            if (minute < 0) return Refuse("not a time");
            var why = WhyNotWait(playerId, minute);
            if (why != null) return Refuse(why);
            p!.WaitVote = minute;
            p.WaitVoteTick = Tick;
            Emit("wait_ask", p.Id, StoryTime.Format(minute));
            if (WaitAsks < WaitAsksNeeded) return true;
            int to = minute;
            foreach (var q in Players) if (Counts(q) && q.WaitVote >= 0 && q.WaitVote < to) to = q.WaitVote;
            foreach (var q in Players) q.WaitVote = -1;
            WaitTargetTick = Scenario.TickAt(to);
            Emit("wait_start", "story", Clock + " " + StoryTime.Format(to));
            return true;
        }

        private void ExpireWaitVotes()
        {
            int lapse = SimTime.Seconds(WaitAskSeconds);
            foreach (var p in Players)
                if (p.WaitVote >= 0 && Tick - p.WaitVoteTick >= lapse) { p.WaitVote = -1; Emit("wait_ask", p.Id, "lapsed"); }
        }

        private void CancelWait(string why)
        {
            foreach (var p in Players) p.WaitVote = -1;
            if (WaitTargetTick >= 0) { WaitTargetTick = -1; Emit("wait_end", "story", Clock + " " + why); }
        }

        /// <summary>Run an agreed wait: whole ticks, the Wardens standing still, until the time or something that needs them.</summary>
        private void RunWait()
        {
            _input.Clear();
            string reason = "reached";
            while (!Finished && Tick < WaitTargetTick)
            {
                int mark = Events.Count;
                StepLiving();
                if (Stage != Stage.Today) { reason = "time_jump"; break; }
                var why = WaitInterruption(mark);
                if (why != null) { reason = why; break; }
            }
            if (WaitTargetTick < 0) return;                          // the jump ended it (CancelWait said so)
            WaitTargetTick = -1;
            Emit("wait_end", "story", Clock + " " + reason);
        }

        /// <summary>Why the wait must stop, from the events since <paramref name="mark"/>, or null.</summary>
        private string? WaitInterruption(int mark)
        {
            for (int i = mark; i < Events.Count; i++)
            {
                var e = Events[i];
                switch (e.Kind)
                {
                    case "noticed":
                        // detail "p1 room.x": a person has just noticed a Warden in play
                        var d = e.Detail ?? "";
                        int sp = d.IndexOf(' ');
                        var who = PlayerById(sp > 0 ? d.Substring(0, sp) : d);
                        if (who != null && !who.IsBot) return "noticed " + e.Actor;
                        break;
                    case "hunting": return "hunting " + e.Actor;
                    case "caught": return "caught";
                    case "engage": return "engage";
                    case "away": return "away";
                }
            }
            return null;
        }
    }
}
