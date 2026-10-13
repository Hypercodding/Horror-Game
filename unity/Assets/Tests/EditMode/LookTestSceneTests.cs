using System.Linq;
using HollowLaws.EditorTools;
using HollowLaws.Game.Presentation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>The playable look-test corridor: every door works and opens onto a closed room, never the void.</summary>
    public class LookTestSceneTests
    {
        [Test]
        public void EveryDoorOpensOntoARoom()
        {
            EditorSceneManager.OpenScene(SanatoriumBuilder.ScenePath);
            Physics.SyncTransforms();
            var doors = Object.FindObjectsByType<DoorView>(FindObjectsSortMode.None);
            Assert.AreEqual(4, doors.Length, "four doors");
            foreach (var d in doors)
            {
                var frame = d.transform.parent;
                Vector3 inward = frame.forward;                       // module local +Z is the room side
                // below the window sill (0.9 m) and above the window head (2.6 m): the back wall must be there
                foreach (float y in new[] { 0.5f, 2.9f })
                {
                    Vector3 start = frame.position + Vector3.up * y + inward * 0.4f;
                    Assert.IsTrue(Physics.Raycast(start, inward, out var hit, 6f), $"door at {frame.position}: nothing behind it at {y} m");
                    Assert.Less(hit.distance, 5f, $"door at {frame.position}: the room is too deep or open");
                }
                Assert.IsNotNull(d.transform.GetComponentInChildren<BoxCollider>(), "the leaf blocks the player when shut");
            }
        }

        [Test]
        public void NoTwoFloorSlabsOverlap()
        {
            // two floors in one plane flicker on phones (owner saw it in the doorways)
            EditorSceneManager.OpenScene(SanatoriumBuilder.ScenePath);
            var slabs = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Where(r => r.transform.root.name.StartsWith("SM_Floor2m") || r.transform.parent != null && r.transform.parent.name.StartsWith("SM_Floor2m"))
                .Select(r => r.bounds).ToList();
            Assert.Greater(slabs.Count, 10);
            for (int i = 0; i < slabs.Count; i++)
                for (int j = i + 1; j < slabs.Count; j++)
                {
                    float ox = Mathf.Min(slabs[i].max.x, slabs[j].max.x) - Mathf.Max(slabs[i].min.x, slabs[j].min.x);
                    float oz = Mathf.Min(slabs[i].max.z, slabs[j].max.z) - Mathf.Max(slabs[i].min.z, slabs[j].min.z);
                    Assert.IsFalse(ox > 0.01f && oz > 0.01f, $"floor slabs overlap at {slabs[i].center} / {slabs[j].center}");
                }
        }

        [Test]
        public void TheWardHasSound()
        {
            EditorSceneManager.OpenScene(SanatoriumBuilder.ScenePath);
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length, "one listener (the player's ears)");
            var loops = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Where(a => a.loop && a.clip != null && a.playOnAwake).ToList();
            Assert.GreaterOrEqual(loops.Count, 8, "drone, drips, lamp, wind");
            foreach (var d in Object.FindObjectsByType<DoorView>(FindObjectsSortMode.None))
                Assert.IsTrue(d.audioSource != null && d.creakOpen != null && d.shut != null, "every door creaks and shuts");
            var matron = Object.FindAnyObjectByType<HollowLaws.Game.Audio.MatronAudio>();
            Assert.IsNotNull(matron);
            Assert.AreEqual(4, matron.heels.Length);
            Assert.IsNotNull(matron.windup);
            Assert.IsNotNull(matron.spotted);
            Assert.IsTrue(matron.music != null && matron.chase != null, "a chase music layer");
            Assert.IsNotNull(matron.hit);
            Assert.IsTrue(loops.Any(l => l.clip.name == "amb_distant_groans"), "distant groans");
            Assert.IsTrue(loops.Any(l => l.clip.name == "amb_rain_window"), "rain on the windows");
            Assert.IsNotNull(Object.FindAnyObjectByType<HollowLaws.Game.Audio.FootstepAudio>());
            Assert.IsNotNull(Object.FindAnyObjectByType<HollowLaws.Game.Audio.HeartbeatAudio>());
            Assert.GreaterOrEqual(Object.FindObjectsByType<AudioReverbZone>(FindObjectsSortMode.None).Length, 5);
        }

        [Test]
        public void ReflectionsCannotBlowOut()
        {
            EditorSceneManager.OpenScene(SanatoriumBuilder.ScenePath);
            foreach (var p in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) Assert.IsFalse(p.hdr, "HDR probe bakes washed the ward white on phones");
        }

        [Test]
        public void NoBakeBlockersLeftBehind()
        {
            EditorSceneManager.OpenScene(SanatoriumBuilder.ScenePath);
            Assert.IsFalse(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name == "BakeBlocker"));
        }
    }
}
