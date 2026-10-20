using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Story;
using Xunit;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>
    /// Case 1's words (P7): the clue graph is fair, every document agrees with the night the sim plays, and every person,
    /// clue, intervention, presentation key and outcome has its text. The words are text only (the sim ignores them), so
    /// this reads them from the YAML with its own small view of the file.
    /// </summary>
    public class CaseWordsTests
    {
        // ---------------- a text-only view of data/scenarios/case1_kitchen_2b.yaml ----------------

        public sealed class WFile
        {
            public List<WClue> Clues { get; set; } = new List<WClue>();
            public List<WPerson> People { get; set; } = new List<WPerson>();
            public List<WIntervention> Interventions { get; set; } = new List<WIntervention>();
            public List<WCue> Cues { get; set; } = new List<WCue>();
            public List<WLine> Understood { get; set; } = new List<WLine>();
        }
        public sealed class WClue { public string Id { get; set; } = ""; public WDoc? Document { get; set; } }
        public sealed class WDoc
        {
            public string Title { get; set; } = "";
            public List<string> Lines { get; set; } = new List<string>();
            public List<WFact> Facts { get; set; } = new List<WFact>();
        }
        public sealed class WFact
        {
            public string From { get; set; } = "";
            public string To { get; set; } = "";
            public string? Event { get; set; }
            public string? Person { get; set; }
            public string? Room { get; set; }
            public bool Absent { get; set; }
        }
        public sealed class WPerson
        {
            public string Id { get; set; } = "";
            public string? Voice { get; set; }
            public List<WNode> Dialogue { get; set; } = new List<WNode>();
            public List<WNotice> OnNotice { get; set; } = new List<WNotice>();
            public WHunt? Hunt { get; set; }
        }
        public sealed class WNode
        {
            public string Id { get; set; } = "";
            public string Line { get; set; } = "";
            public List<WChoice> Choices { get; set; } = new List<WChoice>();
        }
        public sealed class WChoice { public string Id { get; set; } = ""; public string Text { get; set; } = ""; public string? Reply { get; set; } }
        public sealed class WNotice { public string? Says { get; set; } public string? Id { get; set; } }
        public sealed class WSpoken { public string Id { get; set; } = ""; public string Text { get; set; } = ""; }
        public sealed class WHunt { public List<WSpoken> Says { get; set; } = new List<WSpoken>(); public WSpoken? OnCatchSays { get; set; } }
        public sealed class WIntervention
        {
            public string Id { get; set; } = "";
            public string Kind { get; set; } = "";
            public string From { get; set; } = "";
            public string To { get; set; } = "";
            public List<WLine> Lines { get; set; } = new List<WLine>();
            public WLine? ReleaseLine { get; set; }
        }
        public sealed class WLine { public string Who { get; set; } = ""; public string Text { get; set; } = ""; public string? Cue { get; set; } public string? At { get; set; } }
        public sealed class WCue { public string Key { get; set; } = ""; public string Kind { get; set; } = ""; public string? At { get; set; } public string Text { get; set; } = ""; }

        private static WFile? _words;
        private static WFile Words => _words ??= new DeserializerBuilder()
            .WithNamingConvention(UnderscoredNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build()
            .Deserialize<WFile>(File.ReadAllText(Path.Combine(ContentLoader.FindDataDir(), "scenarios", "case1_kitchen_2b.yaml")));

        private static CaseDef Def => StoryFixture.Content.Scenarios[StoryFixture.CaseId];

        private const int MaxLine = 110, MaxChoice = 60;

        // ---------------- the clue graph ----------------

        /// <summary>
        /// research/31 risks: every truth is reachable by at least two independent clues. Independent here means found in
        /// different places: two clues in the same room can be missed together (or both be the one red herring), so each
        /// truth needs clues in at least two rooms.
        /// </summary>
        [Fact]
        public void EveryTruthIsReachableByTwoIndependentClues()
        {
            foreach (var t in Def.Truths)
            {
                var clues = Def.Clues.Where(c => c.Reveals.Contains(t.Id)).ToList();
                Assert.True(clues.Count >= 2, $"{t.Id}: {clues.Count} clue(s)");
                Assert.True(clues.Select(c => c.Room).Distinct().Count() >= 2, $"{t.Id}: all its clues are in {clues[0].Room}");
            }
        }

        /// <summary>Every clue points at a truth, and the "understood too much" count can be reached.</summary>
        [Fact]
        public void EveryClueMattersAndTheKeyCluesCanWakeTheEcho()
        {
            Assert.All(Def.Clues, c => Assert.NotEmpty(c.Reveals));
            Assert.True(Def.Clues.Count(c => c.Key) >= Def.Stages.Tomorrow.UnderstoodAfterKeyClues);
        }

        /// <summary>Every intervention that needs knowledge from Tomorrow can be learned from two clues, not one.</summary>
        [Fact]
        public void EveryInterventionIsLearnableTwoWays()
        {
            foreach (var iv in Def.Interventions.Where(i => i.NeedsCluesAny.Count > 0))
                Assert.True(iv.NeedsCluesAny.Count >= 2, iv.Id);
        }

        // ---------------- documents agree with the night ----------------

        [Fact]
        public void EveryClueHasADocument()
        {
            Assert.Equal(Def.Clues.Select(c => c.Id), Words.Clues.Select(c => c.Id));
            foreach (var c in Words.Clues)
            {
                Assert.True(c.Document != null, c.Id + " has no document");
                Assert.NotEmpty(c.Document!.Title);
                Assert.NotEmpty(c.Document.Lines);
                Assert.All(c.Document.Lines, l => Assert.True(l.Length <= MaxLine, $"{c.Id}: line too long: {l}"));
            }
        }

        /// <summary>
        /// No red herring contradicts the truth: every timed claim a document makes (the coroner's tag, the CCTV card,
        /// Mrs Rook's notebook, the porter's round book) is checked against the unchanged night the sim plays, the night
        /// tomorrow's file records.
        /// </summary>
        [Fact]
        public void EveryTimedFactInTheDocumentsHappensOnTheUnchangedNight()
        {
            var m = StoryFixture.Living(bots: 1);
            var seen = new HashSet<(string person, string room, int minute)>();
            while (!m.Finished)
            {
                m.Step();
                int minute = m.Scenario.MinuteAt(m.Tick);
                foreach (var a in m.People) if (!a.Offsite) seen.Add((a.Id, m.RoomIdOf(a.Pos), minute));
            }
            Assert.Equal("outcome.unchanged", m.Outcome!.Id);
            var fired = m.Events.Where(e => e.Kind == "timeline").Select(e => (e.Actor, m.Scenario.MinuteAt(e.Tick))).ToList();

            int n = 0, offStage = 0;
            foreach (var c in Words.Clues)
            foreach (var f in c.Document!.Facts)
            {
                n++;
                int from = StoryTime.Parse(f.From), to = StoryTime.Parse(f.To);
                Assert.True(from <= to, $"{c.Id}: {f.From}..{f.To}");
                string what = $"{c.Id}: {f.Event ?? f.Person + " in " + f.Room} {f.From}..{f.To}";
                if (f.Event != null)
                {
                    Assert.Contains(Def.Events, e => e.Id == f.Event);
                    Assert.True(fired.Any(x => x.Item1 == f.Event && x.Item2 >= from && x.Item2 <= to), what + " did not happen");
                    continue;
                }
                Assert.Contains(Def.People, p => p.Id == f.Person);
                // A stated time range must be true for most of it, not for one minute of it (a "15.45 to 16.20" that is
                // really "16.19" is a red herring nobody can check); an "absent" claim must hold for every minute. The
                // evening between Today and the Deadline is not played (D-24): its minutes are checked against the
                // schedule the night keeps off stage (the porter's eleven o'clock round starts at 23:00, in the jump).
                var person = Def.People.Single(p => p.Id == f.Person);
                bool Planned(int mi) => person.Schedule.Any(e => StoryTime.Parse(e.From) <= mi && StoryTime.Parse(e.To) > mi
                                                                && (e.Room == f.Room || (e.Route != null && e.Route.Contains(f.Room!))));
                var minutes = Enumerable.Range(from, to - from + 1).ToList();
                int present = minutes.Count(mi => m.Scenario.InJump(mi) ? Planned(mi) : seen.Contains((f.Person!, f.Room!, mi)));
                if (minutes.All(mi => m.Scenario.InJump(mi))) offStage++;
                Assert.True(f.Absent ? present == 0 : Most(present, minutes.Count),
                    $"{what}: there {present} of {minutes.Count} min" + (f.Absent ? " (should be never)" : " (should be most)"));
            }
            Assert.True(n >= 10, "the documents should pin the night down with times");
            Assert.True(offStage <= 2, "most timed facts should be ones the sim plays, not the evening off stage");
        }

        /// <summary>More than half of the minutes (a one-minute claim: that minute).</summary>
        private static bool Most(int present, int minutes) => present * 2 > minutes;

        // ---------------- people ----------------

        [Fact]
        public void EveryPersonHasAVoiceAndSomethingToSay()
        {
            Assert.Equal(Def.People.Select(p => p.Id), Words.People.Select(p => p.Id));
            foreach (var p in Words.People)
            {
                Assert.False(string.IsNullOrWhiteSpace(p.Voice), p.Id + " has no voice note");
                Assert.True(p.Dialogue.Count >= 2, p.Id + " needs an opener and a follow-up");
                Assert.True(p.OnNotice.Count >= 1 && p.OnNotice.All(n => !string.IsNullOrWhiteSpace(n.Says)),
                    p.Id + " needs a line for noticing you");
            }
        }

        /// <summary>Short lines for a phone screen, and every choice gets an answer.</summary>
        [Fact]
        public void EveryChoiceHasAShortReply()
        {
            foreach (var p in Words.People)
            foreach (var d in p.Dialogue)
            {
                Assert.True(d.Line.Length <= MaxLine, d.Id);
                Assert.InRange(d.Choices.Count, 2, 3);
                foreach (var c in d.Choices)
                {
                    Assert.True(c.Text.Length <= MaxChoice, $"{d.Id}:{c.Id} choice too long");
                    Assert.False(string.IsNullOrWhiteSpace(c.Reply), $"{d.Id}:{c.Id} has no reply");
                    Assert.True(c.Reply!.Length <= MaxLine, $"{d.Id}:{c.Id} reply too long");
                }
            }
        }

        /// <summary>The hunter talks while he hunts and when he catches you.</summary>
        [Fact]
        public void HarkerHasHuntingLines()
        {
            var h = Words.People.Single(p => p.Id == "person.dennis_harker").Hunt!;
            Assert.True(h.Says.Count >= 2);
            Assert.False(string.IsNullOrWhiteSpace(h.OnCatchSays?.Text));
            Assert.All(h.Says, l => Assert.StartsWith("say.harker.", l.Id));
        }

        /// <summary>"Keep Irene talking" works as a scene: she has something to say every story minute of the window.</summary>
        [Fact]
        public void KeepingIreneTalkingHasALineForEveryMinute()
        {
            var iv = Words.Interventions.Single(i => i.Id == "intervention.keep_irene_talking");
            var minutes = iv.Lines.Where(l => l.At != null).Select(l => StoryTime.Parse(l.At!)).ToHashSet();
            for (int t = StoryTime.Parse(iv.From); t <= StoryTime.Parse(iv.To); t++) Assert.Contains(t, minutes);
            Assert.NotNull(iv.ReleaseLine);
        }

        [Fact]
        public void EveryInterventionHasLines()
        {
            Assert.Equal(Def.Interventions.Select(i => i.Id), Words.Interventions.Select(i => i.Id));
            foreach (var iv in Words.Interventions)
            {
                Assert.NotEmpty(iv.Lines);
                Assert.All(iv.Lines, l => Assert.True(l.Text.Length <= MaxLine, iv.Id + ": " + l.Text));
            }
        }

        // ---------------- presentation ----------------

        /// <summary>Every presentation key the sim emits (echoes, timeline events) says what it is, for audio.</summary>
        [Fact]
        public void EveryPresentationKeyIsDescribed()
        {
            var keys = new HashSet<string>(Words.Cues.Select(c => c.Key));
            Assert.Equal(Words.Cues.Count, keys.Count);
            foreach (var e in Def.Stages.Tomorrow.Echoes) Assert.Contains(e.Presentation, keys);
            foreach (var e in Def.Events.Where(e => e.Presentation != null)) Assert.Contains(e.Presentation!, keys);
        }

        /// <summary>The echoes replay Irene's last movements in the order they happened.</summary>
        [Fact]
        public void TheEchoesKeepTheOrderOfHerLastMinutes()
        {
            var cue = Words.Cues.ToDictionary(c => c.Key, c => c);
            var echoes = Def.Stages.Tomorrow.Echoes;
            for (int i = 1; i < echoes.Count; i++) Assert.True(echoes[i].AtS > echoes[i - 1].AtS);
            // the story minutes they echo (where given) run forward with the replay, 23:05 to 23:31
            var minutes = echoes.Select(e => cue[e.Presentation].At).Where(a => a != null).Select(a => StoryTime.Parse(a!)).ToList();
            Assert.True(minutes.Count >= 10);
            for (int i = 1; i < minutes.Count; i++) Assert.True(minutes[i] >= minutes[i - 1], $"echo {i} goes back in time");
            Assert.NotEmpty(Words.Understood);
        }

        // ---------------- the office ----------------

        private static StoryTextDef Text => StoryFixture.Content.StoryTexts[StoryFixture.CaseId];

        [Fact]
        public void EveryOutcomeHasItsVoicemailPaperAndPhoto()
        {
            foreach (var o in Def.Outcomes)
            {
                var vm = Text.Call(o.Voicemail);
                Assert.True(vm != null && vm.Kind == "voicemail", o.Id + ": no voicemail " + o.Voicemail);
                Assert.True(vm!.Lines.Count >= 3, o.Voicemail);
                var paper = Text.Paper(o.Id);
                Assert.True(paper != null, o.Id + ": no paper");
                Assert.Equal(o.Headline, paper!.Headline);
                Assert.False(string.IsNullOrWhiteSpace(paper.Body));
                Assert.False(string.IsNullOrWhiteSpace(Text.Photo(o.Id)?.Caption), o.Id + ": no photo caption");
            }
        }

        /// <summary>The design's lines are there word for word (research/31 §1 and §4.4).</summary>
        [Fact]
        public void TheSistersLinesAndTheTwistAreThere()
        {
            var opening = Text.Call("call.case1.opening")!;
            Assert.Equal("call", opening.Kind);
            Assert.Contains(opening.Lines, l => l.Text.Contains("You have eleven minutes. Find out how she died."));
            Assert.Contains(opening.Lines, l => l.Text.Contains("Don't look under the bed."));
            var twist = Text.Call("vm.case1.irene_alive")!;
            Assert.Contains(twist.Lines, l => l.Text.Contains("your sister called me yesterday"));
            Assert.Contains(twist.Lines, l => l.Text.Contains("She said you'd come here pretending to save me."));
            Assert.Contains(twist.Lines, l => l.Cue == "sound.footsteps_outside");
            // every best ending is the twist
            Assert.All(Def.Outcomes.Where(o => o.Best), o => Assert.Equal("vm.case1.irene_alive", o.Voicemail));
            // the warning in the opening call has something under the bed
            Assert.Contains(Def.Clues, c => c.Id == "clue.under_bed" && c.Room == "room.2b_bedroom");
        }

        [Fact]
        public void OfficeLinesAreShort()
        {
            foreach (var c in Text.Calls)
            foreach (var l in c.Lines)
                Assert.True(l.Text.Length <= MaxLine, $"{c.Id}: {l.Text}");
        }
    }
}
