using HollowLaws.EditorTools.Saltmarsh;
using HollowLaws.Game.Presentation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowLaws.Tests.EditMode
{
    /// <summary>
    /// Owner's phone test: "stairs are not proper, unable to go to the first floor; they are in front of the door".
    /// A body the size of the player (CharacterController, the Warden's step and slope limits) walks from the ground-floor
    /// ward through the stairwell doorway, up the flight, along the landing and into the upper ward.
    /// </summary>
    public class SaltmarshStairTests
    {
        private static Vector3 Walk(CharacterController cc, Vector3 target, float speed = 3f)
        {
            for (int i = 0; i < 2000; i++)
            {
                var to = target - cc.transform.position;
                to.y = 0f;
                if (to.magnitude < 0.15f) break;
                var step = to.normalized * Mathf.Min(speed * 0.02f, to.magnitude) + Vector3.down * 0.2f;   // walk + gravity
                cc.Move(step);
            }
            return cc.transform.position;
        }

        [Test]
        public void TheWardStairTakesYouToTheFirstFloor()
        {
            EditorSceneManager.OpenScene(SaltmarshBuilder.ScenePath);
            Physics.SyncTransforms();
            var body = new GameObject("TestWarden");
            var cc = body.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.3f; cc.center = Vector3.up * 0.875f;
            cc.stepOffset = 0.35f; cc.slopeLimit = 45f;
            body.transform.position = new Vector3(38.6f, 0.05f, 1.5f);                 // in the lower ward, by the stairwell opening
            Physics.SyncTransforms();

            float midX = (SaltmarshStairs.X0 + SaltmarshStairs.X1) / 2f;
            var p = Walk(cc, new Vector3(midX, 0f, 1.5f));                               // through the doorway
            Assert.Greater(p.x, 40.3f, "could not get through the stairwell doorway: " + p);
            p = Walk(cc, new Vector3(midX, 0f, SaltmarshStairs.Y0 - 0.2f));               // to the foot
            p = Walk(cc, new Vector3(midX, 0f, SaltmarshStairs.Y1 + 0.6f), 2f);           // up the flight
            Assert.Greater(p.y, 3.7f, "did not reach the landing: " + p);
            p = Walk(cc, new Vector3(38.5f, 0f, 9f));                                    // west through the upper doorway
            Assert.Less(p.x, 39.6f, "could not get from the landing into the upper ward: " + p);
            Assert.Greater(p.y, 3.7f, "fell off on the way: " + p);
            Object.DestroyImmediate(body);
        }
    }
}
