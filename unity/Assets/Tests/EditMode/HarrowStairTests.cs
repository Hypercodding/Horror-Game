using System.Linq;
using HollowLaws.EditorTools.Harrow;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowLaws.Tests.EditMode
{
    /// <summary>
    /// Harrow Court greybox (Tomorrow's Files P2): a body the size of the player walks the built dog-leg stair from the
    /// basement to the roof, flight by flight as the map's flights say, and arrives at each floor's height; the lift's
    /// shut landing gates keep it out of the shaft. The core scene alone holds the stair, so the test opens only that.
    /// </summary>
    public class HarrowStairTests
    {
        private static Vector3 Walk(CharacterController cc, Vector3 target, float speed = 2.5f)
        {
            for (int i = 0; i < 3000; i++)
            {
                var to = target - cc.transform.position;
                to.y = 0f;
                if (to.magnitude < 0.15f) break;
                cc.Move(to.normalized * Mathf.Min(speed * 0.02f, to.magnitude) + Vector3.down * 0.2f);
            }
            return cc.transform.position;
        }

        private static CharacterController Body(Vector3 at)
        {
            var body = new GameObject("TestWarden");
            var cc = body.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = Vector3.up * 0.9f;
            cc.stepOffset = 0.3f; cc.slopeLimit = 45f;
            body.transform.position = at;
            Physics.SyncTransforms();
            return cc;
        }

        [TestCase("tomorrow")]
        [TestCase("today")]
        public void TheStairClimbsFromTheBasementToTheRoof(string state)
        {
            EditorSceneManager.OpenScene(HarrowBuilder.ScenePath(state, "Core"));
            Physics.SyncTransforms();
            var map = new WorldMap(SimContent.Load().Maps[HarrowBuilder.MapId]);
            float storey = map.Def.StoreyHeightM;
            var west = map.Def.Flights.First(f => f.Floor == 0 && f.Climbs == "north");
            var east = map.Def.Flights.First(f => f.Floor == 0 && f.Climbs == "south");
            float wx = (west.Box[0] + west.Box[2]) / 2f, ex = (east.Box[0] + east.Box[2]) / 2f;
            float landZ = west.Box[1] - 0.6f, halfZ = west.Box[3] + 0.5f;
            var cc = Body(new Vector3(wx, 0.05f, landZ));
            for (int f = 0; f < 5; f++)
            {
                Walk(cc, new Vector3(wx, 0, landZ));
                var p = Walk(cc, new Vector3(wx, 0, halfZ));
                Assert.AreEqual(f * storey + storey / 2f, p.y, 0.2f, $"floor {f}: not on the half landing: {p}");
                Walk(cc, new Vector3(ex, 0, halfZ));
                p = Walk(cc, new Vector3(ex, 0, landZ - 0.1f));
                Assert.AreEqual((f + 1) * storey, p.y, 0.2f, $"floor {f}: did not reach floor {f + 1}: {p}");
            }
            Object.DestroyImmediate(cc.gameObject);
        }

        [Test]
        public void ShutLiftGatesKeepYouOutOfTheShaft()
        {
            EditorSceneManager.OpenScene(HarrowBuilder.ScenePath("tomorrow", "Core"));
            Physics.SyncTransforms();
            var map = new WorldMap(SimContent.Load().Maps[HarrowBuilder.MapId]);
            var gate = map.Door("door.2_lift");
            float y = map.Room("room.2_lift").Floor * map.Def.StoreyHeightM;
            // the corridor itself is in the level scene: a temporary floor to stand on
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(gate.Def.Pos[0], y - 0.1f, gate.Def.Pos[1] - 1.5f);
            floor.transform.localScale = new Vector3(3f, 0.2f, 3f);
            var cc = Body(new Vector3(gate.Def.Pos[0], y + 0.05f, gate.Def.Pos[1] - 1.2f));
            var p = Walk(cc, new Vector3(gate.Def.Pos[0], 0, gate.Def.Pos[1] + 1.2f));
            Assert.Less(p.z, gate.Def.Pos[1], "walked through a shut landing gate into the shaft: " + p);
            Assert.AreEqual(y, p.y, 0.2f);
            Object.DestroyImmediate(cc.gameObject);
            Object.DestroyImmediate(floor);
        }
    }
}
