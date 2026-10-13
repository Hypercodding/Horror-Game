using System.Linq;
using HollowLaws.EditorTools;
using HollowLaws.Game.Office;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowLaws.Tests.EditMode
{
    /// <summary>The home screen (the Warden's office) is wired: menu, tappable board/cabinet/lamp, views, sound, sane lighting.</summary>
    public class OfficeSceneTests
    {
        [Test]
        public void TheOfficeIsAWorkingMenu()
        {
            EditorSceneManager.OpenScene(OfficeBuilder.ScenePath);
            var menu = Object.FindAnyObjectByType<OfficeMenu>();
            Assert.IsNotNull(menu);
            Assert.IsNotNull(menu.officeCamera);
            Assert.IsTrue(menu.views.home != null && menu.views.board != null && menu.views.cabinet != null);
            Assert.IsNotNull(menu.font);
            var kinds = Object.FindObjectsByType<OfficeHotspot>(FindObjectsSortMode.None).Select(h => h.kind).OrderBy(k => k).ToArray();
            CollectionAssert.AreEqual(new[] { OfficeHotspot.Kind.Board, OfficeHotspot.Kind.Cabinet, OfficeHotspot.Kind.Lamp }, kinds);
            foreach (var h in Object.FindObjectsByType<OfficeHotspot>(FindObjectsSortMode.None))
                Assert.IsNotNull(h.GetComponentInChildren<Collider>(), h.kind + " must be tappable");
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);
            Assert.IsTrue(Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(a => a.loop && a.clip != null && a.clip.name == "amb_office_music"));
        }

        [Test]
        public void ReflectionsCannotBlowOut()
        {
            EditorSceneManager.OpenScene(OfficeBuilder.ScenePath);
            // an HDR probe bake once came out at half-float max and turned the room white on phones
            foreach (var p in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) Assert.IsFalse(p.hdr);
            Assert.AreEqual(UnityEngine.Rendering.DefaultReflectionMode.Custom, RenderSettings.defaultReflectionMode);
        }
    }
}
