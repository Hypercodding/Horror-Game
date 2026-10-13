using System.Collections;
using HollowLaws.Game.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    public class DoorViewTests
    {
        private GameObject _go;

        [TearDown] public void TearDown() => Object.Destroy(_go);

        [UnityTest]
        public IEnumerator OpensThenShuts()
        {
            _go = new GameObject("hinge");
            var door = _go.AddComponent<DoorView>();
            door.seconds = 0.2f;
            yield return null;
            Assert.IsTrue(door.Use());
            yield return new WaitForSeconds(0.35f);
            Assert.IsTrue(door.IsOpen);
            Assert.AreEqual(door.openAngle, Mathf.DeltaAngle(0, _go.transform.localEulerAngles.y), 0.5f);
            door.Use();
            yield return new WaitForSeconds(0.35f);
            Assert.IsFalse(door.IsOpen);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0, _go.transform.localEulerAngles.y), 0.5f);
        }

        [UnityTest]
        public IEnumerator LockedDoorRattlesButStaysShut()
        {
            _go = new GameObject("hinge");
            var door = _go.AddComponent<DoorView>();
            door.locked = true;
            yield return null;
            Assert.IsFalse(door.Use());
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(door.Moving, "rattles");
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(door.IsOpen);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0, _go.transform.localEulerAngles.y), 0.1f);
        }
    }
}
