using System.Collections.Generic;
using HollowLaws.EditorTools;
using HollowLaws.Game.Audio.Voice;
using HollowLaws.Game.People;
using HollowLaws.Game.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    /// <summary>
    /// The recorded voices (Resources/Voices/&lt;line id&gt;): every spoken line the bundled case data gives an id has its
    /// clip (except the player's own lines, which stay text), a sample of each id family resolves, a missing id is silent
    /// and never an error, the import settings follow mobile practice, and VoicePlayer keeps one line per speaker, moves
    /// the speaker's mouth for it and stops it when asked. tools/tests/test_voice_clips.py checks the same list from
    /// tools/voice_lines against the files.
    /// </summary>
    public class VoiceTests
    {
        private GameObject _go;

        [TearDown]
        public void TearDown() { if (_go != null) Object.DestroyImmediate(_go); }

        /// <summary>Every spoken line's voice id in the bundled data (the same families tools/voice_lines lists), with whether
        /// the player says it.</summary>
        private static List<(string id, bool player)> AllIds()
        {
            var c = SimContent.Load();
            var ids = new List<(string, bool)>();
            void Add(string id, string who) { if (!string.IsNullOrEmpty(id)) ids.Add((id, who == "You")); }
            foreach (var cs in c.Scenarios.Values)
            {
                foreach (var p in cs.People)
                {
                    foreach (var d in p.Dialogue)
                    {
                        Add(d.Id, p.Name);
                        foreach (var ch in d.Choices) if (!string.IsNullOrEmpty(ch.Reply)) Add(d.Id + "." + ch.Id, p.Name);
                    }
                    foreach (var n in p.OnNotice) if (n.Says != null) Add(n.Id, p.Name);
                    if (p.Hunt != null)
                    {
                        foreach (var l in p.Hunt.Says) Add(l.Id, p.Name);
                        if (p.Hunt.OnCatchSays != null) Add(p.Hunt.OnCatchSays.Id, p.Name);
                    }
                }
                foreach (var iv in cs.Interventions)
                {
                    foreach (var l in iv.Lines) if (!string.IsNullOrEmpty(l.Who)) Add(l.Id, l.Who);
                    if (iv.ReleaseLine != null && !string.IsNullOrEmpty(iv.ReleaseLine.Who)) Add(iv.ReleaseLine.Id, iv.ReleaseLine.Who);
                }
                foreach (var l in cs.Understood) if (!string.IsNullOrEmpty(l.Who)) Add(l.Id, l.Who);
            }
            foreach (var t in c.StoryTexts.Values)
                foreach (var call in t.Calls)
                    foreach (var l in call.Lines) if (!string.IsNullOrEmpty(l.Who)) Add(l.Id, l.Who);
            foreach (var lb in c.Leads.Values)
                foreach (var lead in lb.Leads)
                    foreach (var h in lead.Hints) Add(h.Id, "");
            return ids;
        }

        [Test]
        public void ASampleOfEveryIdFamilyResolves()
        {
            string[] sample =
            {
                "dlg.irene.post", "dlg.irene.post.council", "dlg.harker.stairs",          // a line, a reply
                "say.irene.notice1", "say.harker.hunt1", "say.harker.caught",            // noticed, the hunt
                "say.keep_irene_talking.01", "say.keep_irene_talking.release",           // an intervention, its release
                "hint.case1.irene.near1", "hint.case1.irene.phone1",                     // the porter's nudges
                "call.case1.opening.03", "call.case1.between.02",                        // the office phone
                "vm.case1.irene_alive.02",                                               // a voicemail
            };
            foreach (var id in sample)
            {
                var clip = VoiceClips.Get(id);
                Assert.IsNotNull(clip, id);
                Assert.Greater(clip.length, 0.3f, id);
                Assert.AreSame(clip, VoiceClips.Get(id), "loaded once and cached: " + id);
            }
        }

        [Test]
        public void EverySpokenLineHasItsClipExceptThePlayersOwn()
        {
            var ids = AllIds();
            Assert.Greater(ids.Count, 150, "the bundled case data (scripts/sync_sim.sh)");
            var missing = new List<string>();
            int player = 0;
            foreach (var (id, isPlayer) in ids)
            {
                if (isPlayer) { player++; Assert.IsNull(VoiceClips.Get(id), "the player's own line stays text: " + id); continue; }
                if (VoiceClips.Get(id) == null) missing.Add(id);
            }
            Assert.IsEmpty(missing, "no clip in Resources/Voices for: " + string.Join(", ", missing));
            Assert.AreEqual(2, player, "the player says two lines");
        }

        [Test]
        public void AMissingLineIsSilentNeverAnError()
        {
            Assert.IsNull(VoiceClips.Get("dlg.nobody.nothing"));
            Assert.IsNull(VoiceClips.Get(null));
            Assert.AreEqual(0f, VoiceClips.Length("dlg.nobody.nothing"));
            _go = new GameObject("Voices");
            var vp = _go.AddComponent<VoicePlayer>();
            Assert.AreEqual(0f, vp.Play("dlg.nobody.nothing", "person.x", VoiceKind.InPerson));
            Assert.AreEqual(0f, vp.Play(null, null, VoiceKind.Telephone));
            Assert.IsFalse(vp.AnySpeaking);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void OneLinePerSpeakerTheMouthMovesAndAStopStopsIt()
        {
            _go = new GameObject("Voices");
            var vp = _go.AddComponent<VoicePlayer>();
            var irene = new GameObject("Irene").AddComponent<PersonView>();
            irene.transform.SetParent(_go.transform, false);
            float a = vp.Play("dlg.irene.post", "person.irene_vale", VoiceKind.InPerson, irene);
            Assert.Greater(a, 0f);
            Assert.IsTrue(vp.Speaking("person.irene_vale"));
            Assert.IsTrue(irene.Talking, "her mouth moves while the line is said");
            Assert.AreEqual(1, Sources(vp, "dlg.irene.post"));
            // her reply cuts what is left of the line: still one voice for her
            vp.Play("dlg.irene.post.council", "person.irene_vale", VoiceKind.InPerson, irene);
            Assert.AreEqual(0, Sources(vp, "dlg.irene.post"));
            Assert.AreEqual(1, Sources(vp, "dlg.irene.post.council"));
            // someone else may speak at the same time; the phone is 2D and band-limited
            vp.Play("call.case1.opening.03", "phone", VoiceKind.Telephone);
            AudioSource phone = null;
            foreach (var s in vp.GetComponentsInChildren<AudioSource>()) if (s.clip != null && s.clip.name == "call.case1.opening.03") phone = s;
            Assert.IsNotNull(phone);
            Assert.AreEqual(0f, phone.spatialBlend);
            Assert.IsTrue(phone.GetComponent<AudioLowPassFilter>().enabled && phone.GetComponent<AudioHighPassFilter>().enabled);
            Assert.AreEqual(VoicePlayer.LowPassHz, phone.GetComponent<AudioLowPassFilter>().cutoffFrequency, 1f);
            Assert.AreEqual(VoicePlayer.HighPassHz, phone.GetComponent<AudioHighPassFilter>().cutoffFrequency, 1f);
            Assert.IsTrue(VoicePlayer.HasPlayed("call.case1.opening") && VoicePlayer.HasPlayed("dlg.irene.post"));
            vp.Stop("person.irene_vale");
            Assert.IsFalse(vp.Speaking("person.irene_vale"));
            Assert.IsFalse(irene.Talking, "the card closed: her mouth stops with the line");
            Assert.IsTrue(vp.Speaking("phone"));
            vp.StopAll();
            Assert.IsFalse(vp.AnySpeaking);
        }

        [Test]
        public void InPersonTheVoiceComesFromTheSpeakerMostly3D()
        {
            _go = new GameObject("Voices");
            var vp = _go.AddComponent<VoicePlayer>();
            var ade = new GameObject("Ade").AddComponent<PersonView>();
            ade.transform.SetParent(_go.transform, false);
            ade.transform.position = new Vector3(4f, 0f, 2f);
            vp.Play("hint.case1.irene.near1", "person.ade_okafor", VoiceKind.InPerson, ade);
            foreach (var s in vp.GetComponentsInChildren<AudioSource>())
            {
                if (s.clip == null) continue;
                Assert.AreEqual(VoicePlayer.SpatialBlend, s.spatialBlend, 1e-3f);
                Assert.Less(Vector3.Distance(s.transform.position, new Vector3(4f, 1.6f, 2f)), 0.01f, "at his head (no rig: 1.6 m up)");
                Assert.IsFalse(s.GetComponent<AudioLowPassFilter>().enabled, "no telephone band in person");
                return;
            }
            Assert.Fail("no source got the clip");
        }

        private static int Sources(VoicePlayer vp, string clip)
        {
            int n = 0;
            foreach (var s in vp.GetComponentsInChildren<AudioSource>()) if (s.clip != null && s.clip.name == clip) n++;
            return n;
        }

        [Test]
        public void ImportSettingsFollowMobilePractice()
        {
            var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/Voices" });
            Assert.Greater(guids.Length, 150);
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var a = (AudioImporter)AssetImporter.GetAtPath(path);
                Assert.IsTrue(a.forceToMono, path);
                foreach (var platform in new[] { "Android", "iOS" })
                {
                    var s = a.GetOverrideSampleSettings(platform);
                    Assert.AreEqual(AudioCompressionFormat.Vorbis, s.compressionFormat, platform + " " + path);
                    Assert.AreEqual(AudioClipLoadType.CompressedInMemory, s.loadType, platform + " " + path);
                    Assert.AreEqual(VoiceAudioImport.SampleRate, s.sampleRateOverride, platform + " " + path);
                }
            }
        }
    }
}
