using System.Linq;
using HollowLaws.EditorTools.Saltmarsh;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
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

        private static CharacterController Body(Vector3 at)
        {
            var body = new GameObject("TestWarden");
            var cc = body.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.3f; cc.center = Vector3.up * 0.875f;
            cc.stepOffset = 0.35f; cc.slopeLimit = 45f;
            body.transform.position = at;
            Physics.SyncTransforms();
            return cc;
        }

        /// <summary>
        /// Owner 2026-10-16: teammates went from halfway up the stair into the Matron's office through the rail. The sim's
        /// solids (data/maps/saltmarsh_slice.yaml) must be where the scene is solid: a player cannot step off the flight
        /// through the rail, or from the office into the stair hole, and the sim's rail and hole cover those lines.
        /// </summary>
        [Test]
        public void TheSimsRailAndHoleAreWhereTheSceneIsSolid()
        {
            var map = SimContent.Load().Maps["map.saltmarsh_slice"];
            var rail = map.Solids.Single(s => s.Id == "solid.stair_rail");
            var hole = map.Solids.Single(s => s.Id == "solid.office_stair_hole");
            Assert.AreEqual(0, rail.Floor);
            Assert.LessOrEqual(rail.Box[0], SaltmarshStairs.X1 + 0.03f, "the sim's rail starts at the flight's edge");
            Assert.GreaterOrEqual(rail.Box[2], SaltmarshStairs.RailX, "the sim's rail covers the scene's");
            Assert.LessOrEqual(rail.Box[1], SaltmarshStairs.Y0 + 0.01f, "from the foot");
            Assert.GreaterOrEqual(rail.Box[3], SaltmarshStairs.TopY - 0.01f, "to the north wall");
            Assert.AreEqual(1, hole.Floor);
            var h = Rect.MinMaxRect(hole.Box[0], hole.Box[1], hole.Box[2], hole.Box[3]);
            Assert.AreEqual(SaltmarshStairs.OfficeHole, h, "presentation and data agree on the hole");
            Assert.LessOrEqual(h.xMin, SaltmarshStairs.X0 - 0.1f + 0.01f);
            Assert.GreaterOrEqual(h.xMax, SaltmarshStairs.RailX, "covers the hole and its guard");
            Assert.LessOrEqual(h.yMin, SaltmarshStairs.Y0);

            EditorSceneManager.OpenScene(SaltmarshBuilder.ScenePath);
            Physics.SyncTransforms();
            float midX = (SaltmarshStairs.X0 + SaltmarshStairs.X1) / 2f;
            // halfway up the flight, walking east: the rail stops you
            foreach (float z in new[] { 3.5f, 5f, 6.5f, 8f })
            {
                var cc = Body(new Vector3(midX, SaltmarshStairs.HeightAt(z) + 0.05f, z));
                var p = Walk(cc, new Vector3(44f, 0f, z));
                Assert.Less(p.x, rail.Box[2], $"stepped through the rail at z {z}: {p}");
                Object.DestroyImmediate(cc.gameObject);
            }
            // in the office, walking west over the hole: the guard stops you on the office floor
            foreach (float z in new[] { 3f, 5f, 7.5f })
            {
                var cc = Body(new Vector3(43.5f, SimSpace.FloorHeight + 0.05f, z));
                var p = Walk(cc, new Vector3(40.4f, 0f, z));
                Assert.Greater(p.y, SimSpace.FloorHeight - 0.3f, $"fell into the stair hole at z {z}: {p}");
                Assert.GreaterOrEqual(p.x, h.xMax - 0.4f, $"the sim's hole reaches where you stop (z {z}): {p}");
                Object.DestroyImmediate(cc.gameObject);
            }
        }
    }
}
