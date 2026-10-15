using System.Collections;
using System.Linq;
using HollowLaws.Game.Maps;
using HollowLaws.Game.Player;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    /// <summary>
    /// Owner 2026-10-15: "sudden table appear in the door and unable to get out of room". The gurney-crash incident used to
    /// leave a gurney with a permanent collider wherever it stopped, doorways included. Staged from every neighbouring
    /// room of the player in Saltmarsh: in flight it never collides with the player; once settled it has no collider,
    /// and none is left in or by a doorway.
    /// </summary>
    public class IncidentDoorwayTests
    {
        private bool _mapLoaded;

        [UnityTearDown]
        public IEnumerator UnloadTheMap()
        {
            if (!_mapLoaded) yield break;
            _mapLoaded = false;
            var empty = SceneManager.CreateScene("AfterIncidentDoorway_" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s != empty && s.isLoaded) yield return SceneManager.UnloadSceneAsync(s);
            }
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AGurneyNeverStaysInADoorwayNorBlocksTheWarden()
        {
            LogAssert.ignoreFailingMessages = true;
            PlayerPrefs.SetInt(HollowLaws.Game.Case.CaseBriefing.SeenKey, 1);
            GameSession.Mode = GameMode.Solo;
            _mapLoaded = true;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Maps/Saltmarsh/Saltmarsh.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var runner = Object.FindAnyObjectByType<SimRunner>();
            var view = Object.FindAnyObjectByType<IncidentView>();
            var warden = Object.FindAnyObjectByType<WardenController>();
            Assert.IsNotNull(runner); Assert.IsNotNull(view); Assert.IsNotNull(warden);
            Assert.IsNotNull(view.gurney, "the scene wires the gurney model");
            var input = warden.GetComponent<WardenInput>();
            if (input != null) input.enabled = false;
            runner.Queue(m => { foreach (var p in m.Players) p.Invulnerable = true; });
            var cc = warden.GetComponent<CharacterController>();
            var m0 = runner.Match;
            int staged = 0, inFlightChecked = 0, rooms = 0;
            foreach (var roomId in new[] { "room.rotunda", "room.ward_lower", "room.annexe_hall", "room.hydro_baths" })
            {
                if (!m0.Map.TryRoom(roomId, out var here)) continue;
                // stand in the middle of this room (the sim and the body together: input alone is speed-clamped)
                var at = here.Center;
                runner.Queue(m => { var p = m.PlayerById(runner.LocalPlayerId); p.Pos = p.PrevPos = at; });
                cc.enabled = false;
                warden.transform.position = SimSpace.ToUnity(at) + Vector3.up * 0.05f;
                cc.enabled = true;
                yield return new WaitForSeconds(0.3f);
                foreach (var next in here.Doors.Where(d => !d.Backstage && !d.Stairs).Select(d => d.Other(here)).Distinct())
                {
                    rooms++;
                    view.Stage("scare.gurney_crash", next.Id);
                    staged++;
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < 1.0f)
                    {
                        foreach (var g in Gurneys())
                            foreach (var c in g.GetComponentsInChildren<Collider>())
                            {
                                Assert.IsTrue(Physics.GetIgnoreCollision(c, cc), "a flying gurney must never push or stop the Warden");
                                inFlightChecked++;
                            }
                        yield return null;
                    }
                    while (Time.realtimeSinceStartup - t0 < 5.0f) yield return null;
                    foreach (var g in Gurneys())
                    {
                        Assert.IsEmpty(g.GetComponentsInChildren<Collider>(), "a settled gurney is scenery: no collider");
                        Assert.IsFalse(IncidentView.InADoorway(g.transform.position), $"a gurney was left in a doorway at {g.transform.position}");
                    }
                }
            }
            Assert.Greater(staged, 4);
            Debug.Log($"[IncidentDoorway] {staged} gurneys from {rooms} neighbouring rooms; {Gurneys().Length} left as scenery; {inFlightChecked} in-flight checks");
            Assert.Greater(inFlightChecked, 0, "the gurneys never flew");
        }

        private static GameObject[] Gurneys() =>
            Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.parent == null && t.name.StartsWith("SM_Gurney")).Select(t => t.gameObject).ToArray();
    }
}
