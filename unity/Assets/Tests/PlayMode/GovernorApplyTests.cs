using System.Collections;
using HollowLaws.Game.Perf;
using HollowLaws.Game.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace HollowLaws.Tests
{
    /// <summary>The governor's actions reach the renderer and the scene, and never the player's flashlight shadow.</summary>
    public class GovernorApplyTests
    {
        private GameObject _scene;

        [TearDown]
        public void TearDown()
        {
            if (_scene != null) Object.Destroy(_scene);
            if (QualityGovernor.Instance != null) { QualityGovernor.Instance.ForceLevel(0); Object.Destroy(QualityGovernor.Instance); }
            TierLightBudget.GovernorFogCardFraction = 1f;
            TierLightBudget.GovernorTeammateShadows = true;
        }

        [UnityTest]
        public IEnumerator DeepestLevelLowersQualityButKeepsThePlayersShadow()
        {
            QualitySettings.SetQualityLevel(2, true); // High: 3 shadowed lights, 6 fog cards
            _scene = new GameObject("Budget");
            var budget = _scene.AddComponent<TierLightBudget>();
            budget.flashlights = new[] { NewLight("player"), NewLight("mate1"), NewLight("mate2") };
            budget.fogCards = new GameObject[6];
            for (int i = 0; i < 6; i++) { budget.fogCards[i] = new GameObject("fog" + i); budget.fogCards[i].transform.SetParent(_scene.transform); }
            budget.Apply(2);

            var gov = QualityGovernor.Start();
            yield return null;
            var asset = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            float startScale = asset.renderScale;
            StringAssert.Contains("(governed)", asset.name, "the governor must work on a runtime copy, not the project asset");

            gov.ForceLevel(GovernorLogic.Ladder.Length - 1);
            yield return null;
            Assert.Less(asset.renderScale, startScale);
            Assert.AreEqual(3, System.Array.FindAll(budget.fogCards, c => c.activeSelf).Length, "fog cards halved");
            Assert.AreNotEqual(LightShadows.None, budget.flashlights[0].shadows, "the player's flashlight keeps its shadow (it shows the monster)");
            Assert.AreEqual(LightShadows.None, budget.flashlights[1].shadows);
            Assert.AreEqual(LightShadows.None, budget.flashlights[2].shadows);
        }

        private Light NewLight(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_scene.transform);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            return l;
        }
    }
}
