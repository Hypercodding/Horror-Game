using System.Collections;
using HollowLaws.Game.Audio.Harrow;
using HollowLaws.Game.Office;
using HollowLaws.Game.Player;
using HollowLaws.Game.Story;
using HollowLaws.Sim.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    /// <summary>Harrow Court's sound on a real story stage (P7): the installer puts the ambience, the cues and the footsteps
    /// on it; the bed follows the floor and the state; the voice count keeps to the tier; a case cue plays from its room;
    /// and the ambience allocates nothing per frame.</summary>
    public class HarrowAudioStageTests
    {
        private const string Case = "scenario.case1_kitchen_2b";
        private GameObject _rig, _office;

        [TearDown]
        public void TearDown()
        {
            if (_rig != null) Object.Destroy(_rig);
            if (_office != null) Object.Destroy(_office);
            if (StoryStage.Instance != null) Object.Destroy(StoryStage.Instance.gameObject);
            StorySession.Active = false;
            StorySaves.EraseAll(Case);
        }

        private StoryStage MakeStage(Stage stage)
        {
            StorySaves.EraseAll(Case);
            _rig = new GameObject("Warden");
            _rig.AddComponent<CharacterController>();
            var eye = new GameObject("Eye");
            eye.transform.SetParent(_rig.transform, false);
            eye.transform.localPosition = new Vector3(0, 1.6f, 0);
            eye.AddComponent<Camera>();
            eye.AddComponent<AudioListener>();
            var w = _rig.AddComponent<WardenController>();
            w.cameraPivot = eye.transform;
            w.enabled = false;
            StorySession.CaseId = Case;
            StorySession.Start = new SessionStart { Stage = stage };
            StorySession.Online = false;
            StorySession.Active = true;
            return new GameObject("StoryStage").AddComponent<StoryStage>();
        }

        [UnityTest]
        public IEnumerator TodayHasTheBuildingAliveAndItsCues()
        {
            var s = MakeStage(Stage.Today);
            yield return null;
            Assert.IsTrue(HarrowAudioInstaller.Install(s));
            yield return null;
            yield return null;
            var amb = s.GetComponent<HarrowAmbience>();
            var cues = s.GetComponent<HarrowCueAudio>();
            var feet = s.GetComponent<HarrowFootsteps>();
            Assert.IsTrue(amb.Ready);
            s.TeleportTo("room.2b_kitchen");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual("bed.today.flats", amb.Bed);
            Assert.That(amb.PlayingBeds, Is.InRange(1, amb.Budget.Beds));
            Assert.AreEqual("lino", feet.Surface);
            Assert.IsNotNull(feet.Feet);
            s.TeleportTo("room.2_stair");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual("zone.stair_core", amb.Zone);
            Assert.AreEqual("terrazzo", feet.Surface);
            s.TeleportTo("room.boiler");
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual("bed.today.basement", amb.Bed);
            Assert.That(amb.PlayingLoops, Is.InRange(1, amb.Budget.Emitters), "the boiler is a positional loop");
            Assert.AreEqual("sting_today", cues.Last, "the stage's stinger");
            Assert.IsTrue(cues.PlayCue("sound.piano_starts", "event.piano"));
            Assert.AreEqual("cue_piano_2a", cues.Last);
        }

        [UnityTest]
        public IEnumerator TomorrowIsSilentAndAllocatesNothingPerFrame()
        {
            var s = MakeStage(Stage.Tomorrow);
            yield return null;
            HarrowAudioInstaller.Install(s);
            s.Invulnerable(true);
            s.TeleportTo("room.2b_kitchen");
            yield return new WaitForSeconds(0.8f);
            var amb = s.GetComponent<HarrowAmbience>();
            Assert.AreEqual("bed.tomorrow.flats", amb.Bed);
            for (int i = 0; i < 30; i++) yield return null;                      // settle (first clip loads, pools)
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 120; i++) amb.Step();
            long used = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(used, Is.LessThan(1024), "zero managed allocations per frame (CLAUDE.md budgets)");
        }
    

        [UnityTest]
        public IEnumerator HarkersHuntHasItsMusicAndAllocatesNothingPerFrame()
        {
            var s = MakeStage(Stage.Today);
            yield return null;
            Assert.IsTrue(HarrowAudioInstaller.Install(s));
            yield return null;
            yield return null;
            var music = s.GetComponent<HarrowHuntMusic>();
            Assert.IsNotNull(music, "the installer adds the hunt music");
            Assert.IsTrue(music.Ready);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(music.Searching, "nobody hunts at 15:00");
            Assert.AreEqual(0f, music.Level, "no music before the hunt");
            var m = s.Match;
            var harker = m.Person("person.dennis_harker");
            m.Flags.Add(harker.Def.Hunt.While);                       // test only: as event.harker_misses_sheets sets it
            var room = m.Map.RoomAt(harker.Pos);
            Assert.IsNotNull(room);
            s.TeleportTo(room.Id);                                    // stand where he is
            yield return new WaitForSeconds(1.0f);
            Assert.IsTrue(music.Searching, "his hunt flag holds: he is searching");
            Assert.Greater(music.Level, 0.1f, "the drone comes in");
            Assert.Greater(music.Closeness, 0.3f, "he is near");
            Assert.Greater(music.PulseLevel, 0.1f, "the pulse is up");
            Assert.That(music.Layers, Is.InRange(2, 3));
            for (int i = 0; i < 30; i++) yield return null;           // settle
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 120; i++) music.Step();
            long used = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(used, Is.LessThan(1024), "zero managed allocations per frame (CLAUDE.md budgets)");
            float was = music.Level;
            music.Hear(new HollowLaws.Sim.Model.SimEvent { Kind = "hunt_end", Actor = harker.Id, Detail = "time_jump" });
            Assert.IsTrue(music.Holding, "it stops on hunt_end");
            Assert.AreEqual("hunt_lost", music.LastSting);
            yield return new WaitForSeconds(0.8f);
            Assert.Less(music.Level, was, "and fades");
            music.Hear(new HollowLaws.Sim.Model.SimEvent { Kind = "caught", Actor = harker.Id, Detail = s.LocalId });
            Assert.AreEqual("hunt_caught", music.LastSting);
            m.Flags.Remove(harker.Def.Hunt.While);
            yield return null;
            Assert.IsFalse(music.Searching);
        }

        [UnityTest]
        public IEnumerator TheOpeningCallHasItsLineAndItsSounds()
        {
            StorySaves.EraseAll(Case);
            _office = new GameObject("Office");
            var menu = _office.AddComponent<OfficeMenu>();
            yield return null;
            yield return null;
            var audio = _office.GetComponent<OfficeCallAudio>();
            Assert.IsNotNull(audio, "the office's phone has its sound");
            Assert.IsTrue(menu.Story.PickUp());
            yield return null;
            Assert.AreEqual("ph_bell_ring_once", audio.LastClip, "the first line is the bell (sound.phone_ring)");
            Assert.IsTrue(audio.BedPlaying, "rain on the line under the call");
            menu.Story.NextLine();                                      // (Rain on the line. Someone breathing.)
            menu.Story.NextLine();                                      // her first line: now her recorded voice down the line
            Assert.That(audio.LastClip, Does.StartWith("call.case1.opening."), "the sister's first line is her recorded voice");
            for (int i = 0; i < 20 && menu.Story.CallPlaying; i++) menu.Story.NextLine();
            yield return null;
            Assert.IsFalse(audio.BedPlaying, "the line goes when the call ends");
        }
    }
}
