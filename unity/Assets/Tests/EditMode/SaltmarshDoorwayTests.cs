using System.Collections.Generic;
using HollowLaws.EditorTools.Saltmarsh;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowLaws.Tests.EditMode
{
    /// <summary>Owner: "unable to go out due to this table, fix all such issues". A player-sized body must walk through
    /// every doorway and opening, both ways, with every door open.</summary>
    public class SaltmarshDoorwayTests
    {
        [Test]
        public void EveryDoorwayCanBeWalkedThroughBothWays()
        {
            EditorSceneManager.OpenScene(SaltmarshBuilder.ScenePath);
            foreach (var d in Object.FindObjectsByType<DoorView>(FindObjectsSortMode.None))
                d.transform.localRotation = Quaternion.Euler(0f, d.openAngle, 0f);        // every door open
            Physics.SyncTransforms();
            var map = new WorldMap(SimContent.Load().Maps[SaltmarshBuilder.MapId]);
            var body = new GameObject("TestWarden");
            var cc = body.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.3f; cc.center = Vector3.up * 0.875f; cc.stepOffset = 0.35f; cc.slopeLimit = 45f;
            var blocked = new List<string>();
            foreach (var d in map.Doors)
            {
                if (d.Backstage || d.Stairs) continue;
                float px = d.Def.Pos[0], py = d.Def.Pos[1];
                var a = d.A;
                bool horiz = Mathf.Abs(py - a.Y) < 0.3f || Mathf.Abs(py - (a.Y + a.D)) < 0.3f;
                var n = horiz ? Vector3.forward : Vector3.right;
                var at = new Vector3(px, a.Floor * SaltmarshGeometry.FloorH + 0.05f, py);
                foreach (float dir in new[] { 1f, -1f })
                {
                    body.transform.position = at - n * dir * 1.6f;
                    Physics.SyncTransforms();
                    var target = at + n * dir * 1.6f;
                    for (int i = 0; i < 400; i++)
                    {
                        var to = target - body.transform.position; to.y = 0f;
                        if (to.magnitude < 0.15f) break;
                        cc.Move(to.normalized * Mathf.Min(0.06f, to.magnitude) + Vector3.down * 0.2f);
                    }
                    var end = body.transform.position - target; end.y = 0f;
                    if (end.magnitude > 0.4f) blocked.Add($"{d.Id} ({(dir > 0 ? "+" : "-")}) stopped at {body.transform.position}");
                }
            }
            Object.DestroyImmediate(body);
            Assert.IsEmpty(blocked, string.Join("\n", blocked));
        }
    }
}
