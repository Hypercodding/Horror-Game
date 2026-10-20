using System.Collections.Generic;
using HollowLaws.Game.Sim;
using HollowLaws.Game.Story;
using HollowLaws.Sim.Story;
using NUnit.Framework;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>
    /// Today's notebook and the people's real actions, as Unity runs them: the case's leads load from the bundled data
    /// (scripts/sync_sim.sh), the NEXT line names a lead with its place and time, every prop the data asks for is built
    /// (and blocks nobody), and no dialogue line or notice still carries a stage direction for the HUD to print.
    /// </summary>
    public class StoryLeadsPresentationTests
    {
        private const string Case = "scenario.case1_kitchen_2b";

        private static StoryMatch Today()
        {
            var content = SimContent.Load();
            var p = new CaseProgress(Case) { Stage = CaseStage.TomorrowDone };
            foreach (var c in content.Scenarios[Case].Clues) p.Clues.Add(c.Id);
            return new StoryMatch(content, new StoryOptions { Seed = 5, Stage = Stage.Today, Humans = 1, Bots = 0 }, p);
        }

        [Test]
        public void TheNotebookLoadsAndTheNextLineNamesALead()
        {
            var m = Today();
            Assert.Greater(m.Leads.Leads.Count, 0, "the leads file is bundled (run scripts/sync_sim.sh)");
            m.Step();
            int lead = m.MostUrgentLead();
            Assert.GreaterOrEqual(lead, 0);
            var next = m.LeadNextLine(lead);
            StringAssert.Contains(" — ", next);
            StringAssert.IsMatch("[0-9][0-9]:[0-9][0-9]", next);
            var ranked = new List<int>();
            m.RankLeads(ranked);
            Assert.AreEqual(lead, ranked[0]);
        }

        [Test]
        public void EveryPropTheDataAsksForIsBuiltAndBlocksNobody()
        {
            var def = SimContent.Load().Scenarios[Case];
            var parent = new GameObject("props test").transform;
            try
            {
                int n = 0;
                foreach (var p in def.People)
                foreach (var pr in p.Props)
                {
                    var t = StoryProps.Make(pr.Prop, parent);
                    Assert.Greater(t.GetComponentsInChildren<MeshRenderer>().Length, 0, pr.Prop);
                    Assert.AreEqual(0, t.GetComponentsInChildren<Collider>().Length, pr.Prop + " must not block the Warden");
                    foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
                        Assert.AreNotEqual(Color.magenta, r.sharedMaterial.color, pr.Prop + " has no mesh of its own (StoryProps.Make)");
                    n++;
                }
                Assert.Greater(n, 4);
            }
            finally { Object.DestroyImmediate(parent.gameObject); }
        }

        [Test]
        public void NoSpokenLineCarriesAStageDirection()
        {
            foreach (var p in SimContent.Load().Scenarios[Case].People)
            {
                foreach (var d in p.Dialogue)
                {
                    StringAssert.DoesNotContain("(", d.Line, d.Id);
                    foreach (var c in d.Choices) if (c.Reply != null) StringAssert.DoesNotContain("(", c.Reply, d.Id + "." + c.Id);
                }
                foreach (var n in p.OnNotice) if (n.Says != null) StringAssert.DoesNotContain("(", n.Says, p.Id);
            }
        }
    }
}
