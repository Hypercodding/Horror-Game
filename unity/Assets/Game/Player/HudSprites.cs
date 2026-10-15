using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>Anti-aliased HUD shapes generated at start-up (no texture assets to manage).</summary>
    public static class HudSprites
    {
        /// <summary>A disc (ring = 0) or a ring (stroke as a fraction of the size).</summary>
        public static Sprite Disc(int size, float ring)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float r = size * 0.5f - 1.5f, c = (size - 1) * 0.5f, w = ring * size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    if (ring > 0f) a *= Mathf.Clamp01(d - (r - w) + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>A white rounded rectangle with 9-slice borders (cards, pills, bars).</summary>
        public static Sprite RoundedRect(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                    float dy = Mathf.Max(0, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                    float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        /// <summary>A checklist icon (three boxes, two ticked, three lines), white on transparent, drawn in code.</summary>
        public static Sprite Checklist(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float s = size / 64f, stroke = 2.6f * s;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float a = 0f;
                    for (int row = 0; row < 3; row++)
                    {
                        float cy = size - (14f + row * 18f) * s;              // rows from the top
                        // the box: an outlined square at the left
                        float bx = 13f * s, half = 5.5f * s;
                        float d = Mathf.Max(Mathf.Abs(x - bx), Mathf.Abs(y - cy));
                        a = Mathf.Max(a, Mathf.Clamp01(stroke * 0.5f - Mathf.Abs(d - half) + 0.5f));
                        // a tick in the first two boxes
                        if (row < 2)
                        {
                            a = Mathf.Max(a, Seg(x, y, bx - 3.5f * s, cy, bx - 0.5f * s, cy - 3f * s, stroke));
                            a = Mathf.Max(a, Seg(x, y, bx - 0.5f * s, cy - 3f * s, bx + 5f * s, cy + 5f * s, stroke));
                        }
                        // the line of text
                        a = Mathf.Max(a, Seg(x, y, 26f * s, cy, 54f * s, cy, stroke * 1.1f));
                    }
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float Seg(float x, float y, float ax, float ay, float bx, float by, float width)
        {
            float vx = bx - ax, vy = by - ay;
            float t = Mathf.Clamp01(((x - ax) * vx + (y - ay) * vy) / Mathf.Max(1e-4f, vx * vx + vy * vy));
            float dx = x - (ax + vx * t), dy = y - (ay + vy * t);
            return Mathf.Clamp01(width * 0.5f - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
        }

        /// <summary>A white ramp, transparent at one end and opaque at the other (shades behind text, card fades).
        /// Horizontal: transparent on the left. Vertical: transparent at the top. <paramref name="power"/> shapes it.</summary>
        public static Sprite Ramp(int size, bool horizontal, float power = 1.6f)
        {
            int w = horizontal ? size : 4, h = horizontal ? 4 : size;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float t = horizontal ? x / (float)(w - 1) : 1f - y / (float)(h - 1);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Pow(t, power) * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>A white radial vignette: clear in the middle, opaque at the corners (inverted: a soft glow).</summary>
        public static Sprite Vignette(int size, float inner = 0.35f, bool invert = false)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.4142f;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, 1f, d));
                    if (invert) a = 1f - a;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>A white rounded-rectangle outline (9-slice): borders and frames over cards and buttons.</summary>
        public static Sprite RoundedOutline(int size, int radius, float stroke)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                    float dy = Mathf.Max(0, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                    float inside = radius - Mathf.Sqrt(dx * dx + dy * dy);          // distance inside the edge
                    float a = Mathf.Clamp01(inside + 0.5f) * Mathf.Clamp01(stroke - inside + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        /// <summary>A soft round glow: white at the centre fading to nothing at the rim (lamps, halos).</summary>
        public static Sprite SoftDot(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
