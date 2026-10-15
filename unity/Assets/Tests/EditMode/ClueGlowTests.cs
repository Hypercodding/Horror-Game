using HollowLaws.EditorTools;
using HollowLaws.Game.Case;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>The clue glow stays subtle (owner: "glowing ... but not very much"): its rules and the shipped settings.</summary>
    public class ClueGlowTests
    {
        private static ClueGlowSettings Settings()
        {
            var s = ScriptableObject.CreateInstance<ClueGlowSettings>();
            s.idle = 0.045f; s.near = 0.1f; s.beam = 0.08f; s.max = 0.18f;
            s.nearDistance = 4f; s.farDistance = 14f; s.breathePeriod = 3f; s.breatheDepth = 0.35f;
            return s;
        }

        private static float Peak(ClueGlowSettings s, float d, float beam)
        {
            float best = 0f;
            for (int i = 0; i < 60; i++) best = Mathf.Max(best, ClueGlow.Target(s, d, beam, i * 0.05f));
            return best;
        }

        [Test]
        public void NearerAndInTheBeamIsBrighterButNeverPastTheCap()
        {
            var s = Settings();
            float far = Peak(s, 10f, 0f), near = Peak(s, 2f, 0f), lit = Peak(s, 2f, 1f);
            Assert.Greater(near, far * 1.5f, "walking up to a clue should make it easier to see");
            Assert.Greater(lit, near, "the torch on a clue should make it catch the light");
            Assert.LessOrEqual(lit, s.max + 1e-6f);
            Assert.Less(s.max, 0.9f * 0.5f, "well under the bloom threshold (0.9)");
            Assert.AreEqual(0f, ClueGlow.Target(s, 14.5f, 1f, 0f), "nothing from across the building");
        }

        [Test]
        public void ItBreathesSlowlyAndGently()
        {
            var s = Settings();
            float lo = 1f, hi = 0f;
            for (int i = 0; i < 300; i++)
            {
                float v = ClueGlow.Target(s, 2f, 0f, i * 0.01f);
                lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v);
            }
            Assert.Greater(lo, hi * 0.5f, "a slow breath, not a blink");
            Assert.AreEqual(ClueGlow.Target(s, 2f, 0f, 0.3f), ClueGlow.Target(s, 2f, 0f, 3.3f), 1e-4f, "period of 3 s");
        }

        [Test]
        public void TheProjectHasSettingsWithAGlowMaterial()
        {
            var s = AssetDatabase.LoadAssetAtPath<ClueGlowSettings>(ClueGlowSetup.SettingsPath);
            Assert.IsNotNull(s, "run ClueGlowSetup (Resources/ClueGlowSettings.asset)");
            Assert.IsNotNull(s.material);
            Assert.AreEqual("HollowLaws/ClueGlow", s.material.shader.name);
            Assert.LessOrEqual(s.max, 0.25f);
        }

        [Test]
        public void ItAddsAShellAndNoLights()
        {
            var s = Settings();
            s.material = new Material(Shader.Find("HollowLaws/ClueGlow"));
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var g = ClueGlow.Attach(go, s, null);
                Assert.IsNotNull(g);
                Assert.AreEqual(0, go.GetComponentsInChildren<Light>(true).Length);
                Assert.AreEqual(2, go.GetComponentsInChildren<MeshRenderer>(true).Length, "the prop and one glow shell");
                g.Evaluate(go.transform.position + Vector3.forward * 2f, null, 0f, true);
                Assert.Greater(g.Level, 0f);
                Assert.LessOrEqual(g.Level, s.max);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(s.material);
                Object.DestroyImmediate(s);
            }
        }
    }
}
