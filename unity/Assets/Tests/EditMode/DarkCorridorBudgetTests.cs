using System.Linq;
using HollowLaws.Game.Presentation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.Tests
{
    /// <summary>Day 25 acceptance: the benchmark scene keeps the research/07 per-tier budgets.</summary>
    public class DarkCorridorBudgetTests
    {
        private const string ScenePath = "Assets/Benchmarks/DarkCorridor/DarkCorridor.unity";

        [TestCase(0, 0, 3, false)]
        [TestCase(1, 1, 6, true)]
        [TestCase(2, 3, 6, true)]
        public void TierBudgetsHold(int tier, int maxShadowed, int maxFogCards, bool beams)
        {
            EditorSceneManager.OpenScene(ScenePath);
            var budget = Object.FindAnyObjectByType<TierLightBudget>();
            Assert.IsNotNull(budget, "scene has no TierLightBudget");
            budget.Apply(tier);

            int shadowed = budget.flashlights.Count(l => l.shadows != LightShadows.None);
            Assert.LessOrEqual(shadowed, maxShadowed, "shadow-casting realtime lights");
            Assert.LessOrEqual(budget.fogCards.Count(c => c.activeSelf), maxFogCards, "fog cards");
            Assert.AreEqual(beams, budget.beams.All(b => b.activeSelf), "beam cones");
            Assert.LessOrEqual(Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.lightmapBakeType == LightmapBakeType.Realtime), 6,
                "realtime lights (research/07: at most 6)");

            var asset = QualitySettings.GetRenderPipelineAssetAt(tier) as UniversalRenderPipelineAsset;
            Assert.IsNotNull(asset);
            if (maxShadowed == 0) Assert.IsFalse(asset.supportsAdditionalLightShadows, "Low must not render flashlight shadows");
        }

        [TestCase(1)]
        [TestCase(2)]
        public void MonsterCastsAShadowFromThePlayersFlashlight(int tier)
        {
            EditorSceneManager.OpenScene(ScenePath);
            var budget = Object.FindAnyObjectByType<TierLightBudget>();
            budget.Apply(tier);
            var player = budget.flashlights[0];
            Assert.AreEqual("Flashlight_player", player.name, "the player's light must be first (it gets the shadow budget)");
            Assert.AreNotEqual(LightShadows.None, player.shadows);
            Assert.IsTrue(((UniversalRenderPipelineAsset)QualitySettings.GetRenderPipelineAssetAt(tier)).supportsAdditionalLightShadows);
            var monster = GameObject.Find("Monster_StandIn").GetComponent<MeshRenderer>();
            Assert.AreEqual(ShadowCastingMode.On, monster.shadowCastingMode);
        }

        [Test]
        public void LightingIsBakedWithProbes()
        {
            EditorSceneManager.OpenScene(ScenePath);
            Assert.Greater(LightmapSettings.lightmaps.Length, 0, "no baked lightmaps");
            Assert.IsNotNull(Object.FindAnyObjectByType<LightProbeGroup>());
            Assert.Less(RenderSettings.ambientLight.maxColorComponent, 0.06f, "ambient must stay low");
        }
    }
}
