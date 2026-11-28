using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.UI
{
    /// <summary>
    /// Procedural pointy-top hexagon sprites for the technology screen (placeholder art, "_PH"): a tinted gradient tile with a bright border,
    /// scanlines and a simple pictogram, plus a soft glow ring. Baked once per category, no imported textures.
    /// </summary>
    internal static class HexArt
    {
        public const int Width = 256, Height = 296;
        private const float Apothem = 128f, Radius = 148f;

        private static readonly Dictionary<int, Sprite> Fills = new Dictionary<int, Sprite>();
        private static Sprite glow;

        /// <summary>Signed distance to the hexagon edge in pixels (negative inside); circumradius scaled by size.</summary>
        private static float Sd(float dx, float dy, float size)
        {
            dx = Mathf.Abs(dx); dy = Mathf.Abs(dy);
            return Mathf.Max(dx - Apothem * size, dx * 0.5f + dy * 0.8660254f - Apothem * size);
        }

        public static Sprite Fill(int glyph, Color accent)
        {
            Color32 key32 = accent;
            int key = glyph * 16777216 + (key32.r << 16 | key32.g << 8 | key32.b); // glyph + tint identify a baked sprite
            if (Fills.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "HexFill_PH_" + glyph };
            var pixels = new Color32[Width * Height];
            float cx = Width * 0.5f - 0.5f, cy = Height * 0.5f - 0.5f;
            Color border = Color.Lerp(accent, Color.white, 0.35f);
            Color glyphColor = Color.Lerp(accent, Color.white, 0.55f);
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float sd = Sd(dx, dy, 1f);
                    float alpha = Mathf.Clamp01(0.5f - sd);
                    if (alpha <= 0f) { pixels[y * Width + x] = new Color32(0, 0, 0, 0); continue; }

                    float v = y / (float)Height;
                    Color c = Color.Lerp(new Color(0.04f, 0.06f, 0.06f), Scale(accent, 0.5f), Mathf.SmoothStep(0.1f, 1f, v));
                    float spot = Mathf.Exp(-(dx * dx + (dy - 40f) * (dy - 40f)) / (2f * 90f * 90f));
                    c += Scale(accent, 0.22f) * spot;
                    if ((y / 3) % 2 == 0) c *= 0.93f;
                    if (sd > -5f) c = Color.Lerp(c, border, 0.95f);
                    else if (sd > -9f && sd < -7f) c = Color.Lerp(c, border, 0.22f);
                    if (Glyph(glyph, dx, dy - 36f)) c = Color.Lerp(c, glyphColor, 0.55f);
                    c.a = 1f;
                    var p = (Color32)c;
                    p.a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * Width + x] = p;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, Width, Height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = tex.name;
            Fills[key] = sprite;
            return sprite;
        }

        /// <summary>Soft ring that is drawn behind a tile 1.12x larger to mark selection or running research.</summary>
        public static Sprite Glow()
        {
            if (glow != null) return glow;
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "HexGlow_PH" };
            var pixels = new Color32[Width * Height];
            float cx = Width * 0.5f - 0.5f, cy = Height * 0.5f - 0.5f;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float sd = Sd(x - cx, y - cy, 1f / 1.12f);
                    float a = sd < 0f ? Mathf.Clamp01(1f + sd / 3f) * 0.0f + Mathf.Clamp01(1f + sd / 6f) * 0.55f : Mathf.Exp(-sd / 5f) * 0.9f;
                    pixels[y * Width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            glow = Sprite.Create(tex, new Rect(0, 0, Width, Height), new Vector2(0.5f, 0.5f), 100f);
            glow.name = tex.name;
            return glow;
        }

        private static Color Scale(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, 1f);

        private static bool Ring(float u, float v, float cx, float cy, float r, float t)
        {
            float d = Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy));
            return Mathf.Abs(d - r) < t * 0.5f;
        }

        /// <summary>One simple pictogram per research category (index = ResearchCategory value).</summary>
        private static bool Glyph(int id, float u, float v)
        {
            float len = Mathf.Sqrt(u * u + v * v);
            switch (id)
            {
                case 0: return Ring(u, v, 0, 0, 24, 7) || len < 8 || (len > 24 && len < 34 && Mathf.Cos(8f * Mathf.Atan2(v, u)) > 0.35f);   // foundations: gear
                case 1: return Ring(u, v, 0, 0, 28, 6) || Ring(u, v, 0, 0, 14, 5);                                                        // economy: coin
                case 2: return (Mathf.Abs(u) < 30 && (Mathf.Abs(v - (12 - Mathf.Abs(u) * 0.8f)) < 5 || Mathf.Abs(v - (-8 - Mathf.Abs(u) * 0.8f)) < 5)); // military: chevrons
                case 3: return (Mathf.Abs(u) < 8 && Mathf.Abs(v) < 28) || (Mathf.Abs(v) < 8 && Mathf.Abs(u) < 28);                         // biological: cross
                case 4: return Ring(u, v, 0, 0, 22, 5) || (Mathf.Abs(u) < 3 && Mathf.Abs(v) > 10 && Mathf.Abs(v) < 36) || (Mathf.Abs(v) < 3 && Mathf.Abs(u) > 10 && Mathf.Abs(u) < 36); // special ops: crosshair
                case 5: return Mathf.Abs(Mathf.Abs(u) + Mathf.Abs(v) - 28) < 5 || len < 6;                                                 // tactical: diamond
                case 6: return (Mathf.Abs(u) < 30 && Mathf.Abs(v + 8) < 10) || (Mathf.Abs(u) < 15 && v > 2 && v < 16) || (u > 14 && u < 36 && Mathf.Abs(v - 9) < 3); // armored: tank
                case 7: return (Mathf.Abs(u + 20) < 7 && v > -26 && v < -4) || (Mathf.Abs(u) < 7 && v > -26 && v < 10) || (Mathf.Abs(u - 20) < 7 && v > -26 && v < 24); // infantry: bars
                case 8: return v > -26 && v < 28 && Mathf.Abs(u) < (28 - v) * 0.42f && Mathf.Abs(u) > (v + 26) * 0.08f - 3f;                // air: arrow
                case 9: return Ring(u, v, -13, 0, 20, 5) || Ring(u, v, 13, 0, 20, 5);                                                      // alliance: linked rings
                default: return false;
            }
        }
    }
}
