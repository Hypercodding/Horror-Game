using System.Collections;
using System.Linq;
using HollowLaws.Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HollowLaws.Tests
{
    /// <summary>The corridor's HUD: joystick always on screen, the to-do list, the map opens and closes.</summary>
    public class HudTests
    {
        [UnityTest]
        public IEnumerator JoystickObjectivesAndMap()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Maps/Saltmarsh/LookTest_Corridor.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            for (int i = 0; i < 10; i++) yield return null;
            var hud = Object.FindAnyObjectByType<WardenHud>();
            Assert.IsNotNull(hud);
            var stick = hud.Canvas.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "Stick");
            Assert.IsTrue(stick.gameObject.activeInHierarchy, "the joystick is visible before any touch");
            var objectives = hud.Canvas.GetComponentsInChildren<Text>(true).Where(t => t.name.StartsWith("Title")).Select(t => t.text).ToList();
            CollectionAssert.IsSupersetOf(objectives, new[] { "Explore the ward", "Open every door", "Survive five minutes" });
            var mapButton = hud.Canvas.GetComponentsInChildren<Button>(true).First(b => b.name == "Map");
            mapButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(HudPanels.AnyOpen, "the map opens");
            Assert.IsTrue(hud.IsOverButton(new Vector2(Screen.width / 2f, Screen.height / 2f)), "touches go to the map while it is open");
            var close = hud.Canvas.GetComponentsInChildren<Button>(true).First(b => b.name == "Close");
            close.onClick.Invoke();
            yield return null;
            Assert.IsFalse(HudPanels.AnyOpen);
        }

        [UnityTearDown]
        public IEnumerator LeaveAnEmptyScene()
        {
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
