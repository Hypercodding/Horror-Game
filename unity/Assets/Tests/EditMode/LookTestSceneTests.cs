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
        public void NoBakeBlockersLeftBehind()
        {
            EditorSceneManager.OpenScene(SanatoriumBuilder.ScenePath);
            Assert.IsFalse(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name == "BakeBlocker"));
        }
    }
}
