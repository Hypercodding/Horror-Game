using System.Collections;
using System.Linq;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    /// <summary>The playable corridor: the Matron is driven by the sim (she moves only where the sim's entity is) and animates.</summary>
    public class MatronInSceneTests
    {
        [UnityTest]
        public IEnumerator TheMatronFollowsTheSimEntity()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Maps/Saltmarsh/LookTest_Corridor.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            var runner = Object.FindAnyObjectByType<SimRunner>();
            var view = Object.FindAnyObjectByType<MatronView>();
            Assert.IsNotNull(runner, "no SimRunner");
            Assert.IsNotNull(view, "no Matron");
            Assert.AreEqual("map.looktest_corridor", runner.Match.Map.Def.Id);
            Assert.IsNotNull(view.animator.runtimeAnimatorController);
            var start = view.transform.position;
            yield return new WaitForSecondsRealtime(20f);               // past the look-test director's 15 s grace
            var simPos = SimSpace.ToUnity(runner.Match.Entity.Pos);
            Assert.Less(Vector3.Distance(view.transform.position, simPos), 0.6f, "the view sits where the sim says");
            Assert.Greater(runner.Match.Tick, 300);
            Assert.AreNotEqual(HollowLaws.Sim.Model.EntityState.Dormant, runner.Match.Entity.State, "she woke up");
            Assert.Greater(Vector3.Distance(start, view.transform.position), 0.5f, "she moved");
            Assert.IsTrue(view.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.sharedMesh != null), "she has meshes");
            Debug.Log($"[MatronTest] start {start} now {view.transform.position} state {runner.Match.Entity.State}");
        }

        [UnityTearDown]
        public IEnumerator LeaveAnEmptyScene()
        {
            // the corridor's walls and its player must not leak into the other play-mode tests
            var empty = SceneManager.CreateScene("Empty" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc != empty) yield return SceneManager.UnloadSceneAsync(sc);
            }
        }
    }
}
