using System.Collections.Generic;
using HollowLaws.EditorTools;
using HollowLaws.Game.Audio.Harrow;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>Harrow Court's sound (P7, data/audio/harrow_court.yaml): every clip the soundscape, the case and the phone
    /// name loads in Unity, the import settings follow mobile practice (mono; long clips Vorbis in memory, short ones ADPCM),
    /// and the clocks of the Echo's Law have a recorded tick and a run-down.</summary>
    public class HarrowAudioTests
    {
        private static SoundscapeDef Def => Soundscape.ForMap(SimContent.Load(), "map.harrow_court");

        private static IEnumerable<string> EveryClip(SoundscapeDef s)
        {
            foreach (var b in s.Beds) { foreach (var l in b.Layers) yield return l.Clip; foreach (var o in b.Oneshots) foreach (var c in o.Clips) yield return c; }
            foreach (var z in s.Zones) { foreach (var l in z.Layers) yield return l.Clip; foreach (var o in z.Oneshots) foreach (var c in o.Clips) yield return c; }
            foreach (var e in s.Emitters) yield return e.Clip;
            foreach (var kv in s.Surfaces.Steps) foreach (var c in kv.Value) yield return c;
            foreach (var c in s.Cues) yield return c.Clip;
            foreach (var st in s.Stingers) yield return st.Clip;
            yield return s.Phone.Ring;
            yield return s.Phone.CallBed;
            yield return s.Phone.VoicemailBed;
            foreach (var v in s.Phone.Voices) foreach (var c in v.Clips) yield return c;
            foreach (var c in s.Phone.Cues) yield return c.Clip;
        }

        [Test]
        public void TheSoundscapeLoadsFromTheBundledContent()
        {
            var s = Def;
            Assert.IsNotNull(s, "data/audio is bundled (scripts/sync_sim.sh)");
            Assert.AreEqual("HarrowAudio", s.Clips);
            Assert.IsNotNull(Soundscape.Bed(s, 3, "state.tomorrow", "tomorrow"));
            Assert.IsNotNull(Soundscape.Bed(s, 3, "state.today", "deadline"));
        }

        [Test]
        public void EveryNamedClipLoads()
        {
            foreach (var name in EveryClip(Def))
            {
                var c = HarrowSounds.Get(name);
                Assert.IsNotNull(c, name);
                Assert.Greater(c.length, 0.1f, name);
            }
            Assert.IsNotNull(HarrowSounds.Get("clock_tick_wall"));
            Assert.IsNotNull(HarrowSounds.Get("clock_run_down"));
        }

        [Test]
        public void ImportSettingsFollowMobilePractice()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/HarrowAudio" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var a = (AudioImporter)AssetImporter.GetAtPath(path);
                Assert.IsTrue(a.forceToMono, path);
                var s = a.GetOverrideSampleSettings("Android");
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip.length > HarrowAudioImport.LongSeconds + 0.5f)
                {
                    Assert.AreEqual(AudioCompressionFormat.Vorbis, s.compressionFormat, path);
                    Assert.AreEqual(AudioClipLoadType.CompressedInMemory, s.loadType, path);
                }
                else if (clip.length < HarrowAudioImport.LongSeconds - 0.5f)
                {
                    Assert.AreEqual(AudioCompressionFormat.ADPCM, s.compressionFormat, path);
                    Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, s.loadType, path);
                }
            }
        }

        [Test]
        public void TheHuntMusicHasItsClips()
        {
            foreach (var name in new[] { HarrowHuntMusic.DroneClip, HarrowHuntMusic.PulseClip, HarrowHuntMusic.CloseClip,
                                         HarrowHuntMusic.SpottedClip, HarrowHuntMusic.CaughtClip, HarrowHuntMusic.LostClip })
            {
                var c = HarrowSounds.Get(name);
                Assert.IsNotNull(c, name);
                Assert.Greater(c.length, 1f, name);
            }
            Assert.GreaterOrEqual(HarrowSounds.Get(HarrowHuntMusic.DroneClip).length, 20f, "the drone must not be heard repeating");
        }

        [Test]
        public void LoopsAreLongEnoughNotToBeHeardRepeating()
        {
            foreach (var b in Def.Beds)
                foreach (var l in b.Layers)
                    Assert.GreaterOrEqual(HarrowSounds.Get(l.Clip).length, 20f, l.Clip);
        }
    }
}
