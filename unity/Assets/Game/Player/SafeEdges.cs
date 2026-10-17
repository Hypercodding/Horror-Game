using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// Keeps full-screen menu panels (the office's screens) clear of a camera cutout, the same way the HUD does
    /// (HudLayout.Frame SafeLeft / SafeRight, canvas units; the canvas matches height, 1080 tall). For each root it
    /// moves the direct children: anchored to the left edge they move right by SafeLeft, to the right edge left by
    /// SafeRight, centred by half the difference; a stretched container with no graphic of its own (a list, a body)
    /// is inset on both sides. Backdrops (a stretched child with an Image: shades, modals, fades) still cover the whole
    /// screen. Each child's first-seen placement is its base, so applying again is harmless.
    /// </summary>
    public sealed class SafeEdges
    {
        private struct Base { public Vector2 Pos, OffMin, OffMax; }

        private readonly Dictionary<RectTransform, Base> _bases = new Dictionary<RectTransform, Base>();
        private readonly List<RectTransform> _roots = new List<RectTransform>();
        private Vector2 _applied = new Vector2(-1f, -1f);

        /// <summary>The cutout insets now (left, right), canvas units. Captures and tests pretend with HudLayout.CutoutOverride.</summary>
        public static Vector2 Insets()
        {
            if (HudLayout.CutoutOverride.HasValue) return HudLayout.CutoutOverride.Value;
            var s = Screen.safeArea;
            float k = HudLayout.H / Mathf.Max(1f, Screen.height);
            return new Vector2(Mathf.Max(0f, s.xMin * k), Mathf.Max(0f, (Screen.width - s.xMax) * k));
        }

        public void Add(RectTransform root)
        {
            if (root == null || _roots.Contains(root)) return;
            _roots.Add(root);
            Apply(root, Insets());
        }

        /// <summary>Call every frame (cheap: compares two floats unless the cutout changed, e.g. the phone turned round).</summary>
        public void Tick()
        {
            var cut = Insets();
            if (cut == _applied) return;
            _applied = cut;
            for (int i = 0; i < _roots.Count; i++) Apply(_roots[i], cut);
        }

        /// <summary>Place one root's children now (a panel being shown may have grown new children since).</summary>
        public void Refresh(RectTransform root)
        {
            if (root != null) Apply(root, Insets());
        }

        private void Apply(RectTransform root, Vector2 cut)
        {
            if (root == null) return;
            for (int i = 0; i < root.childCount; i++)
            {
                var r = root.GetChild(i) as RectTransform;
                if (r == null) continue;
                if (!_bases.TryGetValue(r, out var b))
                {
                    b = new Base { Pos = r.anchoredPosition, OffMin = r.offsetMin, OffMax = r.offsetMax };
                    _bases[r] = b;
                }
                float ax0 = r.anchorMin.x, ax1 = r.anchorMax.x;
                if (Mathf.Abs(ax1 - ax0) < 0.001f)
                {
                    float dx = ax0 <= 0.01f ? cut.x : ax0 >= 0.99f ? -cut.y : (cut.x - cut.y) * 0.5f;
                    var p = new Vector2(b.Pos.x + dx, r.anchoredPosition.y);
                    if ((r.anchoredPosition - p).sqrMagnitude > 0.01f) r.anchoredPosition = p;
                }
                else if (ax0 <= 0.01f && ax1 >= 0.99f && r.GetComponent<Graphic>() == null)
                {
                    r.offsetMin = new Vector2(b.OffMin.x + cut.x, r.offsetMin.y);
                    r.offsetMax = new Vector2(b.OffMax.x - cut.y, r.offsetMax.y);
                }
            }
        }
    }
}
