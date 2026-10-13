using System.Collections;
using HollowLaws.Game.Player;
using HollowLaws.Game.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    public class InteractorTests
    {
        private GameObject _eye, _frame;

        [TearDown] public void TearDown() { Object.Destroy(_eye); Object.Destroy(_frame); }

        private DoorView Door(Vector3 framePos)
        {
            _frame = new GameObject("frame");
            _frame.transform.position = framePos;
            var hinge = new GameObject("hinge");
            hinge.transform.SetParent(_frame.transform, false);
            hinge.transform.localPosition = new Vector3(0.49f, 0, 0);
            return hinge.AddComponent<DoorView>();
        }

        [UnityTest]
        public IEnumerator FocusesADoorRoughlyAheadWithinReach()
        {
            var door = Door(new Vector3(0.4f, 0, 1.8f));                 // a little off-centre: no precise aim needed
            _eye = new GameObject("eye");
            _eye.transform.position = new Vector3(0, 1.6f, 0);
            var it = _eye.AddComponent<Interactor>();
            yield return null;
            Assert.AreSame(door, it.Focus);
            Assert.IsTrue(it.Use());
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(door.IsOpen);
        }

        [UnityTest]
        public IEnumerator IgnoresDoorsBehindOrOutOfReach()
        {
            Door(new Vector3(0, 0, -1.5f));                               // behind the player
            _eye = new GameObject("eye");
            _eye.transform.position = new Vector3(0, 1.6f, 0);
            var it = _eye.AddComponent<Interactor>();
            yield return null;
            Assert.IsNull(it.Focus);
            _frame.transform.position = new Vector3(0, 0, 6f);            // ahead but too far
            yield return new WaitForSeconds(0.15f);
            Assert.IsNull(it.Focus);
            Assert.IsFalse(it.Use());
        }
    }
}
