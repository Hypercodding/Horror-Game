using HollowLaws.Game.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>Day 29: with five players, Low lights the player's flashlight and only the two nearest teammates'.</summary>
    public class LightRankTests
    {
        private GameObject _root;

        [TearDown] public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void LowKeepsThePlayerAndTheTwoNearestTeammates()
        {
            _root = new GameObject("rank");
            var cam = new GameObject("cam") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.transform.SetParent(_root.transform);
            var budget = _root.AddComponent<TierLightBudget>();
            var zs = new[] { 0f, 30f, 4f, 20f, 8f }; // player, then teammates far, near, far, near
            budget.flashlights = new Light[zs.Length];
            for (int i = 0; i < zs.Length; i++)
            {
                var go = new GameObject("light" + i);
                go.transform.SetParent(_root.transform);
                go.transform.position = new Vector3(0, 0, zs[i]);
                budget.flashlights[i] = go.AddComponent<Light>();
            }
            budget.Apply(0);
            budget.Rank();
            budget.Apply(0);
            var on = new bool[zs.Length];
            for (int i = 0; i < zs.Length; i++) on[i] = budget.flashlights[i].enabled;
            CollectionAssert.AreEqual(new[] { true, false, true, false, true }, on);
            budget.Apply(1);
            foreach (var l in budget.flashlights) Assert.IsTrue(l.enabled, "Mid lights all five");
        }
    }
}
