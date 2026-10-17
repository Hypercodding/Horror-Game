using UnityEngine;

namespace HollowLaws.Game.Harrow
{
    /// <summary>
    /// The real object a case fixture is (Tomorrow's Files P6): put in the Harrow scenes by the builder (HarrowScene) as
    /// FixtureArt_&lt;fixture id&gt; at the data's position. EchoFixtures then skips its stand-in meshes and drives this
    /// instead: <see cref="SetLit"/> swaps the lit and dark materials (the darkroom safelight). Presentation only.
    /// </summary>
    public sealed class FixtureArt : MonoBehaviour
    {
        public string fixtureId = "";
        public Renderer[] renderers = new Renderer[0];
        [Tooltip("The material that glows when the fixture is on, and its dark twin (same atlas, no emission).")]
        public Material lit, dark;

        public static FixtureArt Find(string fixtureId)
        {
            var go = GameObject.Find("FixtureArt_" + fixtureId);
            return go != null ? go.GetComponent<FixtureArt>() : null;
        }

        public void SetLit(bool on)
        {
            if (lit == null || dark == null) return;
            var want = on ? lit : dark;
            var other = on ? dark : lit;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] == other) { mats[i] = want; changed = true; }
                if (changed) r.sharedMaterials = mats;
            }
        }
    }
}
